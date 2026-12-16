using System.Text.Json.Serialization;

namespace TaskPlannerWpf;

public sealed class WorkTask : TaskBase
{
    public const int MaxProjectNameLength = 80;
    private string _projectName = "Общий проект";

    public WorkTask() { }

    public WorkTask(
        string title,
        string description,
        DateTime dueDate,
        TaskPriority? priority = null,
        string projectName = "Общий проект",
        TaskBase? original = null)
        : base(title, description, dueDate, priority, original)
    {
        ProjectName = projectName;
    }

    public string ProjectName
    {
        get => _projectName;
        set
        {
            string normalized = string.IsNullOrWhiteSpace(value) ? "Общий проект" : value.Trim();
            if (normalized.Length > MaxProjectNameLength)
                throw new ArgumentException($"Название проекта не должно превышать {MaxProjectNameLength} символов.");

            _projectName = normalized;
        }
    }

    [JsonIgnore] public override string TaskTypeLabel => "Рабочая";
    [JsonIgnore] public override string ExtraName => "Проект";
    [JsonIgnore] public override string ExtraValue => ProjectName;
    [JsonIgnore] public override TaskPriority DefaultPriority => TaskPriority.High;

    public override string GetDeadlineStatus()
    {
        if (Status == PlannerTaskStatus.Completed) return "Выполнено";
        if (Status == PlannerTaskStatus.Postponed) return "Отложено";

        int daysLeft = (DueDate.Date - DateTime.Today).Days;
        if (daysLeft < 0) return "Просрочено (критично)";
        if (daysLeft <= 2) return "Срочно (≤ 2 дн.)";
        return "В графике";
    }

    public override string GetSummary() =>
        $"[Работа | {ProjectName}] {Title} (до {DueDate:dd.MM.yyyy})";
}
