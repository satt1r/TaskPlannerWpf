using TaskPlannerWpf.Models;

namespace TaskPlannerWpf;

/// <summary>
/// Контракт хранилища задач. Позволяет подменять формат хранения (JSON, XML, БД)
/// без изменения бизнес-логики и графического интерфейса WPF.
/// </summary>
public interface ITaskRepository
{
    string StoragePath { get; }

    IReadOnlyList<TaskBase> LoadTasks();

    void SaveTasks(IEnumerable<TaskBase> tasks);
}
