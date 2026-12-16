using System.Text.Json.Serialization;

namespace TaskPlannerWpf;

public sealed class PersonalTask : TaskBase
{
    public const int MaxCategoryLength = 80;
    private string _category = "Личное";

    public PersonalTask() { }

    public PersonalTask(
        string title,
        string description,
        DateTime dueDate,
        TaskPriority? priority = null,
        string category = "Личное",
        TaskBase? original = null)
        : base(title, description, dueDate, priority, original)
    {
        Category = category;
    }

    public string Category
    {
        get => _category;
        set
        {
            string normalized = string.IsNullOrWhiteSpace(value) ? "Личное" : value.Trim();
            if (normalized.Length > MaxCategoryLength)
                throw new ArgumentException($"Категория не должна превышать {MaxCategoryLength} символов.");

            _category = normalized;
        }
    }

    [JsonIgnore] public override string TaskTypeLabel => "Личная";
    [JsonIgnore] public override string ExtraName => "Категория";
    [JsonIgnore] public override string ExtraValue => Category;
    [JsonIgnore] public override TaskPriority DefaultPriority => TaskPriority.Medium;

    public override string GetDeadlineStatus()
    {
        if (Status == PlannerTaskStatus.Completed) return "Выполнено";
        if (Status == PlannerTaskStatus.Postponed) return "Отложено";

        int daysLeft = (DueDate.Date - DateTime.Today).Days;
        if (daysLeft < 0) return "Срок прошёл";
        if (daysLeft == 0) return "На сегодня";
        return "Запланировано";
    }

    public override string GetSummary() =>
        $"[Личное | {Category}] {Title} (до {DueDate:dd.MM.yyyy})";
}
