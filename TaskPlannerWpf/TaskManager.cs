namespace TaskPlannerWpf;

public enum TaskSortMode
{
    DueDateAsc,
    DueDateDesc,
    PriorityDesc,
    PriorityAsc
}

public enum TaskChangeAction
{
    Added,
    Updated,
    StatusChanged,
    Deleted,
    Loaded
}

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
        Message = message ?? "";
    }

    public TaskChangeAction Action { get; }
    public TaskBase? Task { get; }
    public PlannerTaskStatus? PreviousStatus { get; }
    public PlannerTaskStatus? NewStatus { get; }
    public DateTime OccurredAt { get; }
    public string Message { get; }
}

public class TaskManager
{
    private readonly ITaskRepository _repository;
    private readonly List<TaskBase> _tasks = new();

    public TaskManager(ITaskRepository repository, bool autoSave = true)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        AutoSave = autoSave;

        if (AutoSave)
            TasksChanged += (_, e) => { if (e.Action != TaskChangeAction.Loaded) Save(); };
    }

    public bool AutoSave { get; }
    public string StoragePath => _repository.StoragePath;
    public IReadOnlyList<TaskBase> Tasks => _tasks;

    public int TotalCount => _tasks.Count;
    public int InProgressCount => _tasks.Count(t => t.Status == PlannerTaskStatus.InProgress);
    public int CompletedCount => _tasks.Count(t => t.Status == PlannerTaskStatus.Completed);
    public int OverdueCount => _tasks.Count(t => t.IsOverdue);

    public event EventHandler<TaskChangedEventArgs>? TaskAdded;
    public event EventHandler<TaskChangedEventArgs>? TaskStatusChanged;
    public event EventHandler<TaskChangedEventArgs>? TaskDeleted;
    public event EventHandler<TaskChangedEventArgs>? TasksChanged;

    public void Load()
    {
        _tasks.Clear();
        _tasks.AddRange(_repository.LoadTasks());

        var args = new TaskChangedEventArgs(
            TaskChangeAction.Loaded,
            message: $"Загружено задач: {_tasks.Count}");
        TasksChanged?.Invoke(this, args);
    }

    public void Save() => _repository.SaveTasks(_tasks);

    public void AddTask(TaskBase task)
    {
        ArgumentNullException.ThrowIfNull(task);
        _tasks.Add(task);

        var args = new TaskChangedEventArgs(
            TaskChangeAction.Added,
            task,
            newStatus: task.Status,
            message: $"Добавлена задача «{task.Title}».");

        TaskAdded?.Invoke(this, args);
        TasksChanged?.Invoke(this, args);
    }

    public void UpdateTask(TaskBase updated)
    {
        int index = _tasks.FindIndex(t => t.Id == updated.Id);
        if (index < 0) throw new ArgumentException("Задача не найдена.", nameof(updated));

        _tasks[index] = updated;
        TasksChanged?.Invoke(this, new TaskChangedEventArgs(
            TaskChangeAction.Updated, updated, message: $"Изменена задача «{updated.Title}»."));
    }

    public bool DeleteTask(Guid id)
    {
        TaskBase? existing = _tasks.FirstOrDefault(t => t.Id == id);
        if (existing == null) return false;

        _tasks.Remove(existing);

        var args = new TaskChangedEventArgs(
            TaskChangeAction.Deleted,
            existing,
            previousStatus: existing.Status,
            message: $"Задача «{existing.Title}» удалена.");

        TaskDeleted?.Invoke(this, args);
        TasksChanged?.Invoke(this, args);
        return true;
    }

    public bool StartProgress(TaskBase task) => ChangeStatus(task, t => t.StartProgress(), "переведена в работу");
    public bool MarkCompleted(TaskBase task) => ChangeStatus(task, t => t.MarkCompleted(), "отмечена как выполненная");
    public bool Postpone(TaskBase task) => ChangeStatus(task, t => t.Postpone(), "отложена");
    public bool ResetToPlanned(TaskBase task) => ChangeStatus(task, t => t.ResetToPlanned(), "возвращена в запланированные");

    public List<TaskBase> GetFilteredAndSortedTasks(PlannerTaskStatus? statusFilter, TaskSortMode sortMode,
        string? search = null, bool? workOnly = null)
    {
        IEnumerable<TaskBase> query = statusFilter.HasValue
            ? _tasks.Where(t => t.Status == statusFilter.Value)
            : _tasks;

        if (workOnly.HasValue)
            query = query.Where(t => (t is WorkTask) == workOnly.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(t => t.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.Description.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.ExtraValue.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        query = sortMode switch
        {
            TaskSortMode.DueDateAsc => query.OrderBy(t => t.DueDate).ThenByDescending(t => t.Priority),
            TaskSortMode.DueDateDesc => query.OrderByDescending(t => t.DueDate).ThenByDescending(t => t.Priority),
            TaskSortMode.PriorityDesc => query.OrderByDescending(t => t.Priority).ThenBy(t => t.DueDate),
            TaskSortMode.PriorityAsc => query.OrderBy(t => t.Priority).ThenBy(t => t.DueDate),
            _ => query.OrderBy(t => t.DueDate)
        };

        return query.ToList();
    }

    private bool ChangeStatus(TaskBase task, Func<TaskBase, bool> transition, string actionText)
    {
        PlannerTaskStatus previous = task.Status;
        if (!transition(task)) return false;

        var args = new TaskChangedEventArgs(
            TaskChangeAction.StatusChanged,
            task,
            previousStatus: previous,
            newStatus: task.Status,
            message: $"Задача «{task.Title}» {actionText}.");

        TaskStatusChanged?.Invoke(this, args);
        TasksChanged?.Invoke(this, args);
        return true;
    }
}
