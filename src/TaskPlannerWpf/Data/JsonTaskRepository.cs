using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskPlannerWpf.Interfaces;
using TaskPlannerWpf.Models;

namespace TaskPlannerWpf.Data;

/// <summary>
/// Реализация репозитория задач в формате JSON с полиморфной сериализацией
/// наследников TaskBase и автоматическим созданием демонстрационных данных при первом запуске.
/// </summary>
public class JsonTaskRepository : ITaskRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonTaskRepository(string? filePath = null)
    {
        StoragePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(AppContext.BaseDirectory, "Data", "tasks.json")
            : Path.GetFullPath(filePath);
    }

    public string StoragePath { get; }

    public IReadOnlyList<TaskBase> LoadTasks()
    {
        if (!File.Exists(StoragePath))
        {
            List<TaskBase> demoTasks = CreateDemoTasks();
            SaveTasks(demoTasks);
            return demoTasks;
        }

        string json = File.ReadAllText(StoragePath, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<TaskBase>();
        }

        List<TaskBase>? tasks = JsonSerializer.Deserialize<List<TaskBase>>(json, SerializerOptions);
        return tasks ?? new List<TaskBase>();
    }

    public void SaveTasks(IEnumerable<TaskBase> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        string? directory = Path.GetDirectoryName(StoragePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(tasks.ToList(), SerializerOptions);
        File.WriteAllText(StoragePath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static List<TaskBase> CreateDemoTasks()
    {
        DateTime today = DateTime.Today;

        var task1 = new WorkTask(
            title: "Спроектировать архитектуру ООП на WPF",
            description: "Определить базовый класс TaskBase, наследников WorkTask и PersonalTask, интерфейс ITaskRepository и события TaskManager.",
            dueDate: today.AddDays(1),
            priority: TaskPriority.Critical,
            projectName: "Курсовая работа");
        task1.StartProgress();

        var task2 = new WorkTask(
            title: "Реализовать полиморфную сериализацию в JSON",
            description: "Настроить сохранение и загрузку задач с дискриминатором типа $type и русскими перечислениями.",
            dueDate: today.AddDays(3),
            priority: TaskPriority.High,
            projectName: "Курсовая работа");

        var task3 = new PersonalTask(
            title: "Подготовить материалы к сессии по алгоритмам",
            description: "Повторить графы, динамическое программирование и асимптотический анализ сложности.",
            dueDate: today.AddDays(5),
            priority: TaskPriority.Medium,
            category: "Учёба");

        var task4 = new WorkTask(
            title: "Проверить оформление отчёта по ГОСТу",
            description: "Убедиться, что шрифт Times New Roman 14 пт, интервал 1.5 и поля 3 / 1.5 / 2 / 2 см соблюдены.",
            dueDate: today.AddDays(-1),
            priority: TaskPriority.High,
            projectName: "Документация");
        task4.MarkCompleted();

        var task5 = new PersonalTask(
            title: "Обновить домашний сервер резервного копирования",
            description: "Проверить свободное место на диске и расписание ночного бэкапа проектов.",
            dueDate: today.AddDays(10),
            priority: TaskPriority.Low,
            category: "Дом и быт");
        task5.Postpone();

        return new List<TaskBase> { task1, task3, task2, task4, task5 };
    }
}
