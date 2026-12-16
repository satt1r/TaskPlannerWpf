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
            var empty = new List<TaskBase>();
            SaveTasks(empty);
            return empty;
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
}
