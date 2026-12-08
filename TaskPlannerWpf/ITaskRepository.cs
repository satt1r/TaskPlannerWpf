namespace TaskPlannerWpf;

public interface ITaskRepository
{
    string StoragePath { get; }
    List<TaskBase> LoadTasks();
    void SaveTasks(IEnumerable<TaskBase> tasks);
}
