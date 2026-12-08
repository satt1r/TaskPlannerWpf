using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace TaskPlannerWpf.Models;

/// <summary>
/// Базовый абстрактный класс задачи с инкапсулированным состоянием,
/// валидацией полей, доменными методами смены статуса и поддержкой INotifyPropertyChanged.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(WorkTask), "work")]
[JsonDerivedType(typeof(PersonalTask), "personal")]
public abstract class TaskBase : INotifyPropertyChanged
{
    public const int MaxTitleLength = 120;
    public const int MaxDescriptionLength = 1000;

    private string _title = string.Empty;
    private string _description = string.Empty;
    private DateTime _dueDate = DateTime.Today.AddDays(1);
    private TaskPriority _priority = TaskPriority.Medium;
    private PlannerTaskStatus _status = PlannerTaskStatus.Planned;
    private DateTime? _completedAt;

    protected TaskBase()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.Now;
        _priority = DefaultPriority;
    }

    protected TaskBase(string title, string description, DateTime dueDate, TaskPriority? priority = null)
        : this()
    {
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
            {
                throw new ArgumentException("Заголовок задачи не может быть пустым.", nameof(Title));
            }

            string normalized = value.Trim();
            if (normalized.Length > MaxTitleLength)
            {
                throw new ArgumentException(
                    $"Заголовок задачи не должен превышать {MaxTitleLength} символов.",
                    nameof(Title));
            }

            if (SetField(ref _title, normalized))
            {
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            string normalized = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
            if (normalized.Length > MaxDescriptionLength)
            {
                throw new ArgumentException(
                    $"Описание задачи не должно превышать {MaxDescriptionLength} символов.",
                    nameof(Description));
            }

            SetField(ref _description, normalized);
        }
    }

    public DateTime DueDate
    {
        get => _dueDate;
        set
        {
            if (value == default)
            {
                throw new ArgumentOutOfRangeException(nameof(DueDate), "Необходимо указать корректный срок выполнения.");
            }

            if (SetField(ref _dueDate, value.Date))
            {
                NotifyComputedStateChanged();
            }
        }
    }

    public TaskPriority Priority
    {
        get => _priority;
        set => SetField(ref _priority, value);
    }

    [JsonInclude]
    public PlannerTaskStatus Status
    {
        get => _status;
        protected set
        {
            if (SetField(ref _status, value))
            {
                NotifyComputedStateChanged();
            }
        }
    }

    [JsonInclude]
    public DateTime? CompletedAt
    {
        get => _completedAt;
        protected set => SetField(ref _completedAt, value);
    }

    [JsonIgnore]
    public abstract string TaskTypeLabel { get; }

    [JsonIgnore]
    public abstract string ExtraInfoLabel { get; }

    [JsonIgnore]
    public virtual TaskPriority DefaultPriority => TaskPriority.Medium;

    [JsonIgnore]
    public virtual bool IsOverdue =>
        Status != PlannerTaskStatus.Completed && DueDate.Date < DateTime.Today;

    [JsonIgnore]
    public string Summary => GetSummary();

    [JsonIgnore]
    public string DeadlineStatusText => GetDeadlineStatus();

    public event PropertyChangedEventHandler? PropertyChanged;

    public virtual bool StartProgress()
    {
        if (Status == PlannerTaskStatus.InProgress)
        {
            return false;
        }

        CompletedAt = null;
        Status = PlannerTaskStatus.InProgress;
        return true;
    }

    public virtual bool MarkCompleted()
    {
        if (Status == PlannerTaskStatus.Completed)
        {
            return false;
        }

        CompletedAt = DateTime.Now;
        Status = PlannerTaskStatus.Completed;
        return true;
    }

    public virtual bool Postpone()
    {
        if (Status == PlannerTaskStatus.Postponed)
        {
            return false;
        }

        CompletedAt = null;
        Status = PlannerTaskStatus.Postponed;
        return true;
    }

    public virtual bool ResetToPlanned()
    {
        if (Status == PlannerTaskStatus.Planned)
        {
            return false;
        }

        CompletedAt = null;
        Status = PlannerTaskStatus.Planned;
        return true;
    }

    public virtual string GetDeadlineStatus()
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
            return $"Просрочено ({Math.Abs(daysLeft)} дн.)";
        }

        return daysLeft == 0 ? "Срок сегодня" : $"Осталось {daysLeft} дн.";
    }

    public virtual string GetSummary()
    {
        return $"[{TaskTypeLabel}] {Title} (до {DueDate:dd.MM.yyyy})";
    }

    protected void NotifyComputedStateChanged()
    {
        OnPropertyChanged(nameof(IsOverdue));
        OnPropertyChanged(nameof(DeadlineStatusText));
        OnPropertyChanged(nameof(Summary));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
