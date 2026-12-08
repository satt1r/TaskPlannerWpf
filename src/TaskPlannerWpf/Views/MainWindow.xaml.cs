using System.Windows;
using System.Windows.Controls;
using TaskPlannerWpf.Data;
using TaskPlannerWpf.Events;
using TaskPlannerWpf.Models;
using TaskPlannerWpf.Services;

namespace TaskPlannerWpf.Views;

public partial class MainWindow : Window
{
    private readonly TaskManager _taskManager;
    private bool _isInitializingFilters = true;

    public MainWindow()
        : this(new TaskManager(new JsonTaskRepository(), autoSave: true))
    {
    }

    internal MainWindow(TaskManager taskManager)
    {
        InitializeComponent();
        _taskManager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));

        InitializeFilterAndSortControls();
        SubscribeToManagerEvents();

        _taskManager.Load();
        StoragePathText.Text = $"Хранилище JSON: {_taskManager.StoragePath}";
        RefreshTaskList();
    }

    internal void SetStatusFilter(PlannerTaskStatus? status)
    {
        foreach (StatusFilterOption option in StatusFilterComboBox.Items)
        {
            if (option.Status == status)
            {
                StatusFilterComboBox.SelectedItem = option;
                break;
            }
        }
    }

    internal void SetSortMode(TaskSortMode sortMode)
    {
        foreach (SortModeOption option in SortModeComboBox.Items)
        {
            if (option.Mode == sortMode)
            {
                SortModeComboBox.SelectedItem = option;
                break;
            }
        }
    }

    internal void SelectTaskByTitle(string title)
    {
        foreach (TaskBase item in TasksListBox.Items)
        {
            if (string.Equals(item.Title, title, StringComparison.OrdinalIgnoreCase))
            {
                TasksListBox.SelectedItem = item;
                TasksListBox.ScrollIntoView(item);
                break;
            }
        }
    }

    private void InitializeFilterAndSortControls()
    {
        _isInitializingFilters = true;

        StatusFilterComboBox.ItemsSource = new List<StatusFilterOption>
        {
            new("Все", null),
            new("Запланировано", PlannerTaskStatus.Planned),
            new("В процессе", PlannerTaskStatus.InProgress),
            new("Выполнено", PlannerTaskStatus.Completed),
            new("Отложено", PlannerTaskStatus.Postponed)
        };
        StatusFilterComboBox.SelectedIndex = 0;

        SortModeComboBox.ItemsSource = new List<SortModeOption>
        {
            new("Срок: сначала ближайшие", TaskSortMode.DueDateAsc),
            new("Срок: сначала поздние", TaskSortMode.DueDateDesc),
            new("Приоритет: сначала высокий", TaskSortMode.PriorityDesc),
            new("Приоритет: сначала низкий", TaskSortMode.PriorityAsc)
        };
        SortModeComboBox.SelectedIndex = 0;

        _isInitializingFilters = false;
    }

    private void SubscribeToManagerEvents()
    {
        _taskManager.TaskAdded += OnTaskManagerEvent;
        _taskManager.TaskStatusChanged += OnTaskManagerEvent;
        _taskManager.TaskDeleted += OnTaskManagerEvent;
        _taskManager.TasksChanged += OnTasksChanged;
    }

    private void OnTaskManagerEvent(object? sender, TaskChangedEventArgs e)
    {
        EventStatusText.Text = $"[{e.OccurredAt:HH:mm:ss}] {e.Message}";
    }

    private void OnTasksChanged(object? sender, TaskChangedEventArgs e)
    {
        if (e.Action == TaskChangeAction.Loaded)
        {
            EventStatusText.Text = $"[{e.OccurredAt:HH:mm:ss}] {e.Message}";
        }

        Guid? preferredId = e.Action == TaskChangeAction.Deleted ? null : e.Task?.Id;
        RefreshTaskList(preferredId);
    }

    private void RefreshTaskList(Guid? preferredSelectedId = null)
    {
        Guid? selectedId = preferredSelectedId ?? (TasksListBox.SelectedItem as TaskBase)?.Id;
        PlannerTaskStatus? statusFilter = (StatusFilterComboBox.SelectedItem as StatusFilterOption)?.Status;
        TaskSortMode sortMode = (SortModeComboBox.SelectedItem as SortModeOption)?.Mode ?? TaskSortMode.DueDateAsc;

        IReadOnlyList<TaskBase> filtered = _taskManager.GetFilteredAndSortedTasks(statusFilter, sortMode);
        TasksListBox.ItemsSource = filtered;

        EmptyListHintText.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        VisibleCountText.Text = $"Показано: {filtered.Count} из {_taskManager.TotalCount}";

        TotalCountText.Text = _taskManager.TotalCount.ToString();
        InProgressCountText.Text = _taskManager.InProgressCount.ToString();
        CompletedCountText.Text = _taskManager.CompletedCount.ToString();
        OverdueCountText.Text = _taskManager.OverdueCount.ToString();

        if (filtered.Count > 0)
        {
            TaskBase? toSelect = selectedId.HasValue
                ? filtered.FirstOrDefault(t => t.Id == selectedId.Value)
                : null;
            TasksListBox.SelectedItem = toSelect ?? filtered[0];
        }
        else
        {
            TasksListBox.SelectedItem = null;
        }
    }

    private void FilterOrSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters)
        {
            return;
        }

        RefreshTaskList();
    }

    private void TasksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Привязки правой карточки реагируют на SelectedItem автоматически.
    }

    private void AddTaskButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddTaskWindow
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && dialog.CreatedTask is not null)
        {
            _taskManager.AddTask(dialog.CreatedTask);
        }
    }

    private void MarkInProgressButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase selected)
        {
            _taskManager.StartProgress(selected);
        }
    }

    private void MarkCompletedButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase selected)
        {
            _taskManager.MarkCompleted(selected);
        }
    }

    private void PostponeButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase selected)
        {
            _taskManager.Postpone(selected);
        }
    }

    private void DeleteTaskButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is not TaskBase selected)
        {
            return;
        }

        MessageBoxResult result = MessageBox.Show(
            $"Удалить задачу «{selected.Title}»?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _taskManager.DeleteTask(selected.Id);
        }
    }

    private void ViewJsonButton_Click(object sender, RoutedEventArgs e)
    {
        _taskManager.Save();
        var preview = new JsonPreviewWindow(_taskManager.StoragePath)
        {
            Owner = this
        };
        preview.ShowDialog();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _taskManager.Save();
        EventStatusText.Text = $"[{DateTime.Now:HH:mm:ss}] Список задач сохранён в файл JSON.";
    }

    private sealed record StatusFilterOption(string DisplayName, PlannerTaskStatus? Status);

    private sealed record SortModeOption(string DisplayName, TaskSortMode Mode);
}
