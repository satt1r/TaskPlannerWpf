using System.Windows;
using System.Windows.Controls;

namespace TaskPlannerWpf;

public partial class MainWindow : Window
{
    private readonly TaskManager manager;

    public MainWindow()
    {
        InitializeComponent();

        manager = new TaskManager(new JsonTaskRepository(), autoSave: true);
        manager.TaskAdded += (_, e) => EventStatusText.Text = $"[{e.OccurredAt:HH:mm:ss}] {e.Message}";
        manager.TaskStatusChanged += (_, e) => EventStatusText.Text = $"[{e.OccurredAt:HH:mm:ss}] {e.Message}";
        manager.TaskDeleted += (_, e) => EventStatusText.Text = $"[{e.OccurredAt:HH:mm:ss}] {e.Message}";
        manager.TasksChanged += OnTasksChanged;

        manager.Load();
    }

    private void OnTasksChanged(object? sender, TaskChangedEventArgs e)
    {
        if (e.Action == TaskChangeAction.Loaded)
            EventStatusText.Text = $"[{e.OccurredAt:HH:mm:ss}] {e.Message}";

        Guid? preferredId = e.Action == TaskChangeAction.Deleted ? null : e.Task?.Id;
        RefreshTasksList(preferredId);
    }

    private void RefreshTasksList(Guid? preferredId = null)
    {
        if (TasksListBox == null) return;

        Guid? selectedId = preferredId ?? (TasksListBox.SelectedItem as TaskBase)?.Id;
        PlannerTaskStatus? filter = GetSelectedStatusFilter();
        TaskSortMode sortMode = GetSelectedSortMode();

        List<TaskBase> filtered = manager.GetFilteredAndSortedTasks(filter, sortMode);

        TasksListBox.ItemsSource = null;
        TasksListBox.ItemsSource = filtered;

        StatsText.Text = $"Всего: {manager.TotalCount} | В процессе: {manager.InProgressCount} | Выполнено: {manager.CompletedCount}";

        if (filtered.Count > 0)
        {
            TaskBase? match = selectedId.HasValue ? filtered.FirstOrDefault(t => t.Id == selectedId.Value) : null;
            TasksListBox.SelectedItem = match ?? filtered[0];
        }
        else
        {
            ShowSelectedTaskInfo(null);
        }
    }

    private PlannerTaskStatus? GetSelectedStatusFilter() => StatusFilterBox.SelectedIndex switch
    {
        1 => PlannerTaskStatus.Planned,
        2 => PlannerTaskStatus.InProgress,
        3 => PlannerTaskStatus.Completed,
        4 => PlannerTaskStatus.Postponed,
        _ => null
    };

    private TaskSortMode GetSelectedSortMode() => SortModeBox.SelectedIndex switch
    {
        1 => TaskSortMode.DueDateDesc,
        2 => TaskSortMode.PriorityDesc,
        3 => TaskSortMode.PriorityAsc,
        _ => TaskSortMode.DueDateAsc
    };

    private void TasksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowSelectedTaskInfo(TasksListBox.SelectedItem as TaskBase);
    }

    private void ShowSelectedTaskInfo(TaskBase? task)
    {
        bool hasSelection = task != null;
        InProgressButton.IsEnabled = hasSelection;
        CompleteButton.IsEnabled = hasSelection;
        PostponeButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;

        if (task == null)
        {
            TaskInfoTextBlock.Text = "Нет выбранной задачи.";
            return;
        }

        string completedLine = task.CompletedAt.HasValue
            ? $"\nЗавершена: {task.CompletedAt:dd.MM.yyyy HH:mm}"
            : "";

        TaskInfoTextBlock.Text =
            $"Тип: {task.TaskTypeLabel}\n" +
            $"Заголовок: {task.Title}\n" +
            $"{task.ExtraInfoLabel}\n" +
            $"Статус: {task.StatusText}\n" +
            $"Приоритет: {task.PriorityText}\n" +
            $"Срок: {task.DueDate:dd.MM.yyyy} ({task.GetDeadlineStatus()})\n" +
            $"Создана: {task.CreatedAt:dd.MM.yyyy HH:mm}" +
            completedLine +
            $"\n\nСводка: {task.GetSummary()}" +
            $"\n\nОписание:\n{(string.IsNullOrWhiteSpace(task.Description) ? "—" : task.Description)}";
    }

    private void FilterOrSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        RefreshTasksList();
    }

    private void AddTaskButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddTaskWindow { Owner = this };
        if (dialog.ShowDialog() == true && dialog.CreatedTask != null)
        {
            manager.AddTask(dialog.CreatedTask);
        }
    }

    private void InProgressButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase task)
            manager.StartProgress(task);
    }

    private void CompleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase task)
            manager.MarkCompleted(task);
    }

    private void PostponeButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase task)
            manager.Postpone(task);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is not TaskBase task) return;

        MessageBoxResult answer = MessageBox.Show(
            $"Удалить задачу «{task.Title}»?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (answer == MessageBoxResult.Yes)
            manager.DeleteTask(task.Id);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        manager.Save();
        EventStatusText.Text = $"[{DateTime.Now:HH:mm:ss}] Данные сохранены в файл JSON.";
    }
}
