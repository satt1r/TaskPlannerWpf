using System.Text.Json;
using TaskPlannerWpf.Data;
using TaskPlannerWpf.Events;
using TaskPlannerWpf.Interfaces;
using TaskPlannerWpf.Models;
using TaskPlannerWpf.Services;

namespace TaskPlannerWpf.Tests;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("=== Запуск модульных тестов TaskPlannerWpf ===");

        RunTest("1. Инкапсуляция и валидация полей TaskBase", TestEncapsulationAndValidation);
        RunTest("2. Наследование и полиморфизм WorkTask / PersonalTask", TestInheritanceAndPolymorphism);
        RunTest("3. Уведомления INotifyPropertyChanged при смене статуса", TestNotifyPropertyChanged);
        RunTest("4. Слабая связанность ITaskRepository и события TaskManager", TestTaskManagerEventsAndAutoSave);
        RunTest("5. Фильтрация по статусу и сортировка по дате/приоритету", TestFilteringAndSorting);
        RunTest("6. JsonTaskRepository: демо-данные, кириллица и полиморфный round-trip", TestJsonRepositoryRoundTrip);

        Console.WriteLine();
        Console.WriteLine($"Итог: пройдено {_passed}, провалено {_failed}.");
        return _failed == 0 ? 0 : 1;
    }

    private static void TestEncapsulationAndValidation()
    {
        AssertThrows<ArgumentException>(() =>
            new WorkTask("   ", "Описание", DateTime.Today.AddDays(1)));

        string tooLongTitle = new('А', TaskBase.MaxTitleLength + 1);
        AssertThrows<ArgumentException>(() =>
            new PersonalTask(tooLongTitle, "Описание", DateTime.Today.AddDays(1)));

        AssertThrows<ArgumentOutOfRangeException>(() =>
            new WorkTask("Задача", "Описание", default));

        var task = new WorkTask("  Написать отчёт  ", "  Черновик  ", DateTime.Today.AddDays(2));
        AssertEqual("Написать отчёт", task.Title, "Заголовок должен нормализоваться (Trim)");
        AssertEqual("Черновик", task.Description, "Описание должно нормализоваться (Trim)");
        AssertEqual(PlannerTaskStatus.Planned, task.Status, "Начальный статус должен быть Planned");
        AssertTrue(task.CompletedAt is null, "CompletedAt изначально должен быть null");

        AssertTrue(task.StartProgress(), "Первый переход в InProgress должен вернуть true");
        AssertFalse(task.StartProgress(), "Повторный переход в InProgress должен вернуть false");
        AssertEqual(PlannerTaskStatus.InProgress, task.Status, "Статус должен стать InProgress");

        AssertTrue(task.MarkCompleted(), "Переход в Completed должен вернуть true");
        AssertEqual(PlannerTaskStatus.Completed, task.Status, "Статус должен стать Completed");
        AssertTrue(task.CompletedAt.HasValue, "CompletedAt должен заполняться при завершении");

        AssertTrue(task.Postpone(), "Переход в Postponed должен вернуть true");
        AssertEqual(PlannerTaskStatus.Postponed, task.Status, "Статус должен стать Postponed");
        AssertTrue(task.CompletedAt is null, "CompletedAt должен очищаться при переносе статуса");
    }

    private static void TestInheritanceAndPolymorphism()
    {
        TaskBase work = new WorkTask(
            "Провести ревью кода",
            "Проверить соблюдение SOLID",
            DateTime.Today.AddDays(-1),
            projectName: "Диплом");

        TaskBase personal = new PersonalTask(
            "Записаться к врачу",
            "Плановый осмотр",
            DateTime.Today.AddDays(-1),
            category: "Здоровье");

        AssertEqual("Рабочая", work.TaskTypeLabel, "Метка типа для WorkTask");
        AssertEqual("Личная", personal.TaskTypeLabel, "Метка типа для PersonalTask");
        AssertEqual(TaskPriority.High, work.Priority, "Приоритет по умолчанию для WorkTask");
        AssertEqual(TaskPriority.Medium, personal.Priority, "Приоритет по умолчанию для PersonalTask");
        AssertEqual("Проект: Диплом", work.ExtraInfoLabel, "Доп. информация WorkTask");
        AssertEqual("Категория: Здоровье", personal.ExtraInfoLabel, "Доп. информация PersonalTask");
        AssertEqual("Просрочено (критично)", work.GetDeadlineStatus(), "Полиморфная оценка просрочки WorkTask");
        AssertEqual("Срок прошёл", personal.GetDeadlineStatus(), "Полиморфная оценка просрочки PersonalTask");
        AssertTrue(work.GetSummary().Contains("Работа | Диплом"), "Полиморфная сводка WorkTask");
        AssertTrue(personal.GetSummary().Contains("Личное | Здоровье"), "Полиморфная сводка PersonalTask");
    }

    private static void TestNotifyPropertyChanged()
    {
        var task = new PersonalTask("Тренировка", "", DateTime.Today.AddDays(1));
        var changedProperties = new List<string>();
        task.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not null)
            {
                changedProperties.Add(e.PropertyName);
            }
        };

        task.MarkCompleted();

        AssertTrue(changedProperties.Contains(nameof(TaskBase.Status)), "Должно прийти уведомление о Status");
        AssertTrue(changedProperties.Contains(nameof(TaskBase.CompletedAt)), "Должно прийти уведомление о CompletedAt");
        AssertTrue(changedProperties.Contains(nameof(TaskBase.DeadlineStatusText)), "Должно прийти уведомление о DeadlineStatusText");
        AssertTrue(changedProperties.Contains(nameof(TaskBase.IsOverdue)), "Должно прийти уведомление о IsOverdue");
    }

    private static void TestTaskManagerEventsAndAutoSave()
    {
        var fakeRepo = new FakeTaskRepository();
        var manager = new TaskManager(fakeRepo, autoSave: true);

        var receivedEvents = new List<TaskChangeAction>();
        var addedCount = 0;
        var statusChangedCount = 0;
        var deletedCount = 0;

        manager.TaskAdded += (_, args) =>
        {
            addedCount++;
            AssertEqual(TaskChangeAction.Added, args.Action, "Action в TaskAdded");
        };
        manager.TaskStatusChanged += (_, args) =>
        {
            statusChangedCount++;
            AssertEqual(TaskChangeAction.StatusChanged, args.Action, "Action в TaskStatusChanged");
            AssertEqual(PlannerTaskStatus.Planned, args.PreviousStatus, "PreviousStatus");
            AssertEqual(PlannerTaskStatus.Completed, args.NewStatus, "NewStatus");
        };
        manager.TaskDeleted += (_, args) =>
        {
            deletedCount++;
            AssertEqual(TaskChangeAction.Deleted, args.Action, "Action в TaskDeleted");
        };
        manager.TasksChanged += (_, args) => receivedEvents.Add(args.Action);

        manager.Load();
        AssertEqual(0, fakeRepo.SaveCount, "Load не должен вызывать автосохранение");

        var task = new WorkTask("Проверить DI", "Тест через FakeTaskRepository", DateTime.Today.AddDays(2));
        manager.AddTask(task);
        manager.MarkCompleted(task);
        AssertTrue(manager.DeleteTask(task.Id), "Удаление существующей задачи должно вернуть true");
        AssertFalse(manager.DeleteTask(Guid.NewGuid()), "Удаление несуществующей задачи должно вернуть false");

        AssertEqual(1, addedCount, "Событие TaskAdded сработало 1 раз");
        AssertEqual(1, statusChangedCount, "Событие TaskStatusChanged сработало 1 раз");
        AssertEqual(1, deletedCount, "Событие TaskDeleted сработало 1 раз");
        AssertEqual(3, fakeRepo.SaveCount, "Автосохранение сработало 3 раза (Add/Status/Delete)");
        AssertEqual(4, receivedEvents.Count, "TasksChanged получил Loaded + Added + StatusChanged + Deleted");
    }

    private static void TestFilteringAndSorting()
    {
        var repo = new FakeTaskRepository();
        var manager = new TaskManager(repo, autoSave: false);

        var t1 = new WorkTask("Поздняя низкая", "", DateTime.Today.AddDays(10), TaskPriority.Low);
        var t2 = new WorkTask("Ранняя критическая", "", DateTime.Today.AddDays(1), TaskPriority.Critical);
        var t3 = new PersonalTask("Средняя", "", DateTime.Today.AddDays(5), TaskPriority.Medium);
        t3.MarkCompleted();

        manager.AddTask(t1);
        manager.AddTask(t2);
        manager.AddTask(t3);

        IReadOnlyList<TaskBase> allByDateAsc = manager.GetFilteredAndSortedTasks(null, TaskSortMode.DueDateAsc);
        AssertEqual(3, allByDateAsc.Count, "Фильтр 'Все' возвращает 3 задачи");
        AssertEqual(t2.Id, allByDateAsc[0].Id, "Сортировка DueDateAsc ставит самую раннюю первой");

        IReadOnlyList<TaskBase> allByDateDesc = manager.GetFilteredAndSortedTasks(null, TaskSortMode.DueDateDesc);
        AssertEqual(t1.Id, allByDateDesc[0].Id, "Сортировка DueDateDesc ставит самую позднюю первой");

        IReadOnlyList<TaskBase> byPriorityDesc = manager.GetFilteredAndSortedTasks(null, TaskSortMode.PriorityDesc);
        AssertEqual(t2.Id, byPriorityDesc[0].Id, "Сортировка PriorityDesc ставит Critical первой");

        IReadOnlyList<TaskBase> byPriorityAsc = manager.GetFilteredAndSortedTasks(null, TaskSortMode.PriorityAsc);
        AssertEqual(t1.Id, byPriorityAsc[0].Id, "Сортировка PriorityAsc ставит Low первой");

        IReadOnlyList<TaskBase> completedOnly = manager.GetFilteredAndSortedTasks(PlannerTaskStatus.Completed, TaskSortMode.DueDateAsc);
        AssertEqual(1, completedOnly.Count, "Фильтр Completed возвращает 1 задачу");
        AssertEqual(t3.Id, completedOnly[0].Id, "Фильтр Completed возвращает правильную задачу");
    }

    private static void TestJsonRepositoryRoundTrip()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "TaskPlannerWpfTests_" + Guid.NewGuid().ToString("N"));
        string jsonPath = Path.Combine(tempDir, "tasks.json");

        try
        {
            var repo = new JsonTaskRepository(jsonPath);
            var manager1 = new TaskManager(repo, autoSave: true);
            manager1.Load();

            AssertTrue(File.Exists(jsonPath), "При первом запуске должен создаться JSON-файл");
            AssertEqual(5, manager1.TotalCount, "При отсутствии файла должно загружаться 5 демо-задач");

            string rawJson = File.ReadAllText(jsonPath);
            AssertTrue(rawJson.Contains("\"$type\": \"work\""), "В JSON должен присутствовать дискриминатор work");
            AssertTrue(rawJson.Contains("\"$type\": \"personal\""), "В JSON должен присутствовать дискриминатор personal");
            AssertTrue(rawJson.Contains("Спроектировать архитектуру ООП на WPF"), "Кириллица в JSON должна сохраняться читаемо");

            var customWork = new WorkTask(
                "Тестовая рабочая задача",
                "Проверка сериализации",
                DateTime.Today.AddDays(4),
                TaskPriority.Critical,
                "Модуль А");
            manager1.AddTask(customWork);
            manager1.MarkCompleted(customWork);

            // Имитируем перезапуск приложения с новым экземпляром репозитория и менеджера
            var repoAfterRestart = new JsonTaskRepository(jsonPath);
            var manager2 = new TaskManager(repoAfterRestart, autoSave: true);
            manager2.Load();

            AssertEqual(6, manager2.TotalCount, "После перезапуска должно загрузиться 6 задач");
            TaskBase? reloaded = manager2.Tasks.FirstOrDefault(t => t.Id == customWork.Id);
            AssertTrue(reloaded is WorkTask, "После десериализации должен восстановиться конкретный тип WorkTask");

            var reloadedWork = (WorkTask)reloaded!;
            AssertEqual("Модуль А", reloadedWork.ProjectName, "Поле наследника ProjectName сохранено");
            AssertEqual(PlannerTaskStatus.Completed, reloadedWork.Status, "Статус Completed сохранён");
            AssertTrue(reloadedWork.CompletedAt.HasValue, "CompletedAt сохранён");

            // Проверка валидности JSON-структуры
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
            AssertEqual(JsonValueKind.Array, doc.RootElement.ValueKind, "Корень JSON должен быть массивом");
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static void RunTest(string name, Action testAction)
    {
        try
        {
            testAction();
            _passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertFalse(bool condition, string message)
    {
        if (condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{message}. Ожидалось: '{expected}', получено: '{actual}'.");
        }
    }

    private static void AssertThrows<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"Ожидалось исключение {typeof(TException).Name}, но оно не было выброшено.");
    }

    private sealed class FakeTaskRepository : ITaskRepository
    {
        private List<TaskBase> _storage = new();

        public string StoragePath => "memory://fake-tasks.json";

        public int SaveCount { get; private set; }

        public IReadOnlyList<TaskBase> LoadTasks() => _storage.ToList();

        public void SaveTasks(IEnumerable<TaskBase> tasks)
        {
            SaveCount++;
            _storage = tasks.ToList();
        }
    }
}
