using TaskPlannerWpf.Events;
using TaskPlannerWpf.Interfaces;
using TaskPlannerWpf.Models;

namespace TaskPlannerWpf.Services;

/// <summary>
/// Режимы сортировки списка задач.
/// </summary>
public enum TaskSortMode
{
    DueDateAsc = 0,
    DueDateDesc = 1,
    PriorityDesc = 2,
    PriorityAsc = 3
}

/// <summary>
/// Менеджер задач: управляет коллекцией, фильтрацией, сортировкой,
/// генерирует события изменений и делегирует сохранение интерфейсу ITaskRepository.
/// </summary>
public class TaskManager
{
    private readonly ITaskRepository _repository;
    private readonly List<TaskBase> _tasks = new();

    public TaskManager(ITaskRepository repository, bool autoSave = true)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        AutoSave = autoSave;

        if (AutoSave)
        {
            TasksChanged += OnAutoSaveTasksChanged;
        }
    }

    public bool AutoSave { get; }

    public string StoragePath => _repository.StoragePath;

    public IReadOnlyList<TaskBase> Tasks => _tasks.AsReadOnly();

    public int TotalCount => _tasks.Count;

    public int PlannedCount => _tasks.Count(t => t.Status == PlannerTaskStatus.Planned);

    public int InProgressCount => _tasks.Count(t => t.Status == PlannerTaskStatus.InProgress);

    public int CompletedCount => _tasks.Count(t => t.Status == PlannerTaskStatus.Completed);

    public int PostponedCount => _tasks.Count(t => t.Status == PlannerTaskStatus.Postponed);

    public int OverdueCount => _tasks.Count(t => t.IsOverdue);

    public event EventHandler<TaskChangedEventArgs>? TaskAdded;

    public event EventHandler<TaskChangedEventArgs>? TaskStatusChanged;

    public event EventHandler<TaskChangedEventArgs>? TaskDeleted;

    public event EventHandler<TaskChangedEventArgs>? TasksChanged;

    public void Load()
    {
        IReadOnlyList<TaskBase> loaded = _repository.LoadTasks();
        _tasks.Clear();
        _tasks.AddRange(loaded);

        var args = new TaskChangedEventArgs(
            TaskChangeAction.Loaded,
            message: $"Загружено задач: {_tasks.Count} (источник: {System.IO.Path.GetFileName(StoragePath)})");
        TasksChanged?.Invoke(this, args);
    }

    public void Save()
    {
        _repository.SaveTasks(_tasks);
    }

    public void AddTask(TaskBase task)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (_tasks.Any(t => t.Id == task.Id))
        {
            throw new InvalidOperationException($"Задача с идентификатором {task.Id} уже существует.");
        }

        _tasks.Add(task);

        var args = new TaskChangedEventArgs(
            TaskChangeAction.Added,
            task: task,
            newStatus: task.Status,
            message: $"Добавлена {task.TaskTypeLabel.ToLowerInvariant()} задача «{task.Title}».");

        TaskAdded?.Invoke(this, args);
        TasksChanged?.Invoke(this, args);
    }

    public bool DeleteTask(Guid id)
    {
        TaskBase? existing = _tasks.FirstOrDefault(t => t.Id == id);
        if (existing is null)
        {
            return false;
        }

        _tasks.Remove(existing);

        var args = new TaskChangedEventArgs(
            TaskChangeAction.Deleted,
            task: existing,
            previousStatus: existing.Status,
            message: $"Задача «{existing.Title}» удалена.");

        TaskDeleted?.Invoke(this, args);
        TasksChanged?.Invoke(this, args);
        return true;
    }

    public bool StartProgress(TaskBase task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return ChangeStatus(task, t => t.StartProgress(), "переведена в работу");
    }

    public bool MarkCompleted(TaskBase task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return ChangeStatus(task, t => t.MarkCompleted(), "отмечена как выполненная");
    }

    public bool Postpone(TaskBase task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return ChangeStatus(task, t => t.Postpone(), "отложена");
    }

    public bool ResetToPlanned(TaskBase task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return ChangeStatus(task, t => t.ResetToPlanned(), "возвращена в запланированные");
    }

    public IReadOnlyList<TaskBase> GetFilteredAndSortedTasks(
        PlannerTaskStatus? statusFilter,
        TaskSortMode sortMode)
    {
        IEnumerable<TaskBase> query = statusFilter.HasValue
            ? _tasks.Where(t => t.Status == statusFilter.Value)
            : _tasks;

        query = sortMode switch
        {
            TaskSortMode.DueDateAsc => query
                .OrderBy(t => t.DueDate)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => t.Title),
            TaskSortMode.DueDateDesc => query
                .OrderByDescending(t => t.DueDate)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => t.Title),
            TaskSortMode.PriorityDesc => query
                .OrderByDescending(t => t.Priority)
                .ThenBy(t => t.DueDate)
                .ThenBy(t => t.Title),
            TaskSortMode.PriorityAsc => query
                .OrderBy(t => t.Priority)
                .ThenBy(t => t.DueDate)
                .ThenBy(t => t.Title),
            _ => query.OrderBy(t => t.DueDate)
        };

        return query.ToList();
    }

    private bool ChangeStatus(TaskBase task, Func<TaskBase, bool> transition, string actionText)
    {
        if (!_tasks.Contains(task))
        {
            throw new InvalidOperationException("Задача не найдена в менеджере задач.");
        }

        PlannerTaskStatus previous = task.Status;
        if (!transition(task))
        {
            return false;
        }

        var args = new TaskChangedEventArgs(
            TaskChangeAction.StatusChanged,
            task: task,
            previousStatus: previous,
            newStatus: task.Status,
            message: $"Задача «{task.Title}» {actionText}.");

        TaskStatusChanged?.Invoke(this, args);
        TasksChanged?.Invoke(this, args);
        return true;
    }

    private void OnAutoSaveTasksChanged(object? sender, TaskChangedEventArgs e)
    {
        if (e.Action != TaskChangeAction.Loaded)
        {
            Save();
        }
    }
}
