using System.Text.Json.Serialization;

namespace TaskPlannerWpf;

public enum PlannerTaskStatus
{
    Planned,
    InProgress,
    Completed,
    Postponed
}

public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(WorkTask), "work")]
[JsonDerivedType(typeof(PersonalTask), "personal")]
public abstract class TaskBase
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 1000;

    private string _title = "";
    private string _description = "";
    private DateTime _dueDate = DateTime.Today.AddDays(1);

    protected TaskBase()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.Now;
        Priority = DefaultPriority;
    }

    protected TaskBase(string title, string description, DateTime dueDate, TaskPriority? priority = null, TaskBase? original = null)
        : this()
    {
        if (original != null)
        {
            Id = original.Id;
            CreatedAt = original.CreatedAt;
            Status = original.Status;
            CompletedAt = original.CompletedAt;
        }

        Title = title;
        Description = description;
        DueDate = dueDate;
        Priority = priority ?? DefaultPriority;
    }

    public Guid Id { get; init; }
    public DateTime CreatedAt { get; init; }

    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Заголовок задачи не может быть пустым.");

            string normalized = value.Trim();
            if (normalized.Length > MaxTitleLength)
                throw new ArgumentException($"Заголовок не должен превышать {MaxTitleLength} символов.");

            _title = normalized;
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            string normalized = string.IsNullOrWhiteSpace(value) ? "" : value.Trim();
            if (normalized.Length > MaxDescriptionLength)
                throw new ArgumentException($"Описание не должно превышать {MaxDescriptionLength} символов.");

            _description = normalized;
        }
    }

    public DateTime DueDate
    {
        get => _dueDate;
        set
        {
            if (value == default)
                throw new ArgumentOutOfRangeException(nameof(DueDate), "Укажите корректный срок выполнения.");

            _dueDate = value.Date;
        }
    }

    public TaskPriority Priority { get; set; }

    [JsonInclude]
    public PlannerTaskStatus Status { get; protected set; } = PlannerTaskStatus.Planned;

    [JsonInclude]
    public DateTime? CompletedAt { get; protected set; }

    [JsonIgnore] public abstract string TaskTypeLabel { get; }
    [JsonIgnore] public abstract string ExtraName { get; }
    [JsonIgnore] public abstract string ExtraValue { get; }
    [JsonIgnore] public string ExtraInfoLabel => $"{ExtraName}: {ExtraValue}";
    [JsonIgnore] public bool IsCompleted => Status == PlannerTaskStatus.Completed;
    [JsonIgnore] public virtual TaskPriority DefaultPriority => TaskPriority.Medium;

    [JsonIgnore]
    public virtual bool IsOverdue =>
        Status != PlannerTaskStatus.Completed && DueDate.Date < DateTime.Today;

    [JsonIgnore]
    public string StatusText => Status switch
    {
        PlannerTaskStatus.Planned => "Запланировано",
        PlannerTaskStatus.InProgress => "В процессе",
        PlannerTaskStatus.Completed => "Выполнено",
        PlannerTaskStatus.Postponed => "Отложено",
        _ => Status.ToString()
    };

    [JsonIgnore]
    public string PriorityText => Priority switch
    {
        TaskPriority.Low => "Низкий",
        TaskPriority.Medium => "Средний",
        TaskPriority.High => "Высокий",
        TaskPriority.Critical => "Критический",
        _ => Priority.ToString()
    };

    public virtual bool StartProgress()
    {
        if (Status == PlannerTaskStatus.InProgress) return false;
        CompletedAt = null;
        Status = PlannerTaskStatus.InProgress;
        return true;
    }

    public virtual bool MarkCompleted()
    {
        if (Status == PlannerTaskStatus.Completed) return false;
        CompletedAt = DateTime.Now;
        Status = PlannerTaskStatus.Completed;
        return true;
    }

    public virtual bool Postpone()
    {
        if (Status == PlannerTaskStatus.Postponed) return false;
        CompletedAt = null;
        Status = PlannerTaskStatus.Postponed;
        return true;
    }

    public virtual bool ResetToPlanned()
    {
        if (Status == PlannerTaskStatus.Planned) return false;
        CompletedAt = null;
        Status = PlannerTaskStatus.Planned;
        return true;
    }

    public virtual string GetDeadlineStatus()
    {
        if (Status == PlannerTaskStatus.Completed) return "Выполнено";
        if (Status == PlannerTaskStatus.Postponed) return "Отложено";

        int daysLeft = (DueDate.Date - DateTime.Today).Days;
        if (daysLeft < 0) return $"Просрочено ({Math.Abs(daysLeft)} дн.)";
        return daysLeft == 0 ? "Срок сегодня" : $"Осталось {daysLeft} дн.";
    }

    public virtual string GetSummary() =>
        $"[{TaskTypeLabel}] {Title} (до {DueDate:dd.MM.yyyy})";

    [JsonIgnore]
    public string DeadlineText => GetDeadlineStatus();

    public override string ToString() =>
        $"[{TaskTypeLabel}] {Title} — {StatusText} | Приоритет: {PriorityText} | до {DueDate:dd.MM.yyyy}";
}
