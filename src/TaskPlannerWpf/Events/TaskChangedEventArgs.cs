using TaskPlannerWpf.Models;

namespace TaskPlannerWpf.Events;

/// <summary>
/// Тип события изменения коллекции или состояния задач.
/// </summary>
public enum TaskChangeAction
{
    Added,
    StatusChanged,
    Deleted,
    Loaded
}

/// <summary>
/// Аргументы событий менеджера задач для слабосвязанного уведомления UI и автосохранения.
/// </summary>
public class TaskChangedEventArgs : EventArgs
{
    public TaskChangedEventArgs(
        TaskChangeAction action,
        TaskBase? task = null,
        PlannerTaskStatus? previousStatus = null,
        PlannerTaskStatus? newStatus = null,
        string? message = null)
    {
        Action = action;
        Task = task;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
        OccurredAt = DateTime.Now;
        Message = message ?? string.Empty;
    }

    public TaskChangeAction Action { get; }

    public TaskBase? Task { get; }

    public PlannerTaskStatus? PreviousStatus { get; }

    public PlannerTaskStatus? NewStatus { get; }

    public DateTime OccurredAt { get; }

    public string Message { get; }
}
