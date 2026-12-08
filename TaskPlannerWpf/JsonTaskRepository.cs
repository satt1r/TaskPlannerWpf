using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskPlannerWpf;

public class JsonTaskRepository : ITaskRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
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

    public List<TaskBase> LoadTasks()
    {
        if (!File.Exists(StoragePath))
        {
            List<TaskBase> demoTasks = CreateDemoTasks();
            SaveTasks(demoTasks);
            return demoTasks;
        }

        string json = File.ReadAllText(StoragePath, Encoding.UTF8);
        if (string.IsNullOrWhiteSpace(json))
            return new List<TaskBase>();

        return JsonSerializer.Deserialize<List<TaskBase>>(json, JsonOptions) ?? new List<TaskBase>();
    }

    public void SaveTasks(IEnumerable<TaskBase> tasks)
    {
        string? directory = Path.GetDirectoryName(StoragePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        string json = JsonSerializer.Serialize(tasks.ToList(), JsonOptions);
        File.WriteAllText(StoragePath, json, Encoding.UTF8);
    }

    private static List<TaskBase> CreateDemoTasks()
    {
        DateTime today = DateTime.Today;

        var task1 = new WorkTask(
            "Спроектировать архитектуру ООП на WPF",
            "Определить базовый класс TaskBase, наследников WorkTask и PersonalTask, интерфейс ITaskRepository и события TaskManager.",
            today.AddDays(1),
            TaskPriority.Critical,
            "Курсовая работа");
        task1.StartProgress();

        var task2 = new PersonalTask(
            "Подготовить материалы к сессии по алгоритмам",
            "Повторить графы, динамическое программирование и асимптотический анализ сложности.",
            today.AddDays(5),
            TaskPriority.Medium,
            "Учёба");

        var task3 = new WorkTask(
            "Реализовать сохранение задач в JSON",
            "Настроить сохранение и загрузку задач с дискриминатором $type и русскими статусами.",
            today.AddDays(3),
            TaskPriority.High,
            "Курсовая работа");

        var task4 = new WorkTask(
            "Проверить оформление отчёта по ГОСТу",
            "Проверить шрифт Times New Roman 14 пт, интервал 1.5 и поля 3 / 1.5 / 2 / 2 см.",
            today.AddDays(-1),
            TaskPriority.High,
            "Документация");
        task4.MarkCompleted();

        var task5 = new PersonalTask(
            "Обновить резервную копию проектов",
            "Проверить свободное место на диске и скопировать учебные материалы.",
            today.AddDays(10),
            TaskPriority.Low,
            "Дом и быт");
        task5.Postpone();

        return new List<TaskBase> { task1, task2, task3, task4, task5 };
    }
}
