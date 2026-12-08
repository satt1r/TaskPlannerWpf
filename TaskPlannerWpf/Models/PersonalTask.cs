using System.Text.Json.Serialization;

namespace TaskPlannerWpf.Models;

/// <summary>
/// Личная задача с категорией и мягкой оценкой сроков выполнения.
/// </summary>
public class PersonalTask : TaskBase
{
    public const int MaxCategoryLength = 80;

    private string _category = "Личное";

    public PersonalTask()
    {
    }

    public PersonalTask(
        string title,
        string description,
        DateTime dueDate,
        TaskPriority? priority = null,
        string category = "Личное")
        : base(title, description, dueDate, priority)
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
            {
                throw new ArgumentException(
                    $"Категория не должна превышать {MaxCategoryLength} символов.",
                    nameof(Category));
            }

            if (SetField(ref _category, normalized))
            {
                OnPropertyChanged(nameof(ExtraInfoLabel));
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    [JsonIgnore]
    public override string TaskTypeLabel => "Личная";

    [JsonIgnore]
    public override string ExtraInfoLabel => $"Категория: {Category}";

    [JsonIgnore]
    public override TaskPriority DefaultPriority => TaskPriority.Medium;

    public override string GetDeadlineStatus()
    {
        if (Status == PlannerTaskStatus.Completed)
        {
            return "Выполнено";
        }

        if (Status == PlannerTaskStatus.Postponed)
        {
            return "Отложено";
        }

        int daysLeft = (DueDate.Date - DateTime.Today).Days;
        if (daysLeft < 0)
        {
            return "Срок прошёл";
        }

        if (daysLeft == 0)
        {
            return "На сегодня";
        }

        return "Запланировано";
    }

    public override string GetSummary()
    {
        return $"[Личное | {Category}] {Title} (до {DueDate:dd.MM.yyyy})";
    }
}
