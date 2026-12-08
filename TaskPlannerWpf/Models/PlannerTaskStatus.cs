namespace TaskPlannerWpf.Models;

/// <summary>
/// Жизненный статус задачи в планировщике.
/// </summary>
public enum PlannerTaskStatus
{
    Planned = 0,
    InProgress = 1,
    Completed = 2,
    Postponed = 3
}
