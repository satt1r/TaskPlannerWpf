using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TaskPlannerWpf;

public partial class MainWindow : Window
{
    private readonly TaskManager manager;
    private bool isSyncingFilter;

    public MainWindow()
        : this(new TaskManager(new JsonTaskRepository(), autoSave: true))
    {
    }

    internal MainWindow(TaskManager taskManager)
    {
        InitializeComponent();
        manager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));

        manager.TaskAdded += (_, e) => EventStatusText.Text = e.Message;
        manager.TaskStatusChanged += (_, e) => EventStatusText.Text = e.Message;
        manager.TaskDeleted += (_, e) => EventStatusText.Text = e.Message;
        manager.TasksChanged += OnTasksChanged;

        manager.Load();
    }

    private void OnTasksChanged(object? sender, TaskChangedEventArgs e)
    {
        if (e.Action == TaskChangeAction.Loaded)
            EventStatusText.Text = e.Message;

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

        EmptyListHintText.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        VisibleCountText.Text = $"Показано {filtered.Count} из {manager.TotalCount}";

        TotalCountText.Text = manager.TotalCount.ToString();
        InProgressCountText.Text = manager.InProgressCount.ToString();
        CompletedCountText.Text = manager.CompletedCount.ToString();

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

        DetailContentPanel.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        DetailEmptyText.Visibility = hasSelection ? Visibility.Collapsed : Visibility.Visible;

        if (task == null) return;

        DetailTypeBadgeText.Text = task.TypeDetailBadgeText;
        DetailTypeBadge.Background = task is WorkTask
            ? (System.Windows.Media.Brush)FindResource("M3PrimaryContainer")
            : (System.Windows.Media.Brush)FindResource("M3TertiaryContainer");
        DetailTypeBadgeText.Foreground = task is WorkTask
            ? (System.Windows.Media.Brush)FindResource("M3OnPrimaryContainer")
            : (System.Windows.Media.Brush)FindResource("M3OnTertiaryContainer");

        DetailStatusBadgeText.Text = task.StatusText;
        DetailStatusBadge.Background = task.StatusBadgeBg;
        DetailStatusBadgeText.Foreground = task.StatusBadgeFg;

        DetailTitleText.Text = task.Title;
        DetailExtraText.Text = task.ExtraInfoLabel;
        DetailDescriptionText.Text = string.IsNullOrWhiteSpace(task.Description) ? "Описание не указано." : task.Description;

        DetailPriorityText.Text = task.PriorityText;
        DetailPriorityText.Foreground = task.PriorityTextBrush;
        DetailDueDateText.Text = $"{task.DueDate:dd.MM.yyyy}";
        DetailDeadlineText.Text = task.DeadlineText;
        DetailCreatedText.Text = $"{task.CreatedAt:dd.MM.yyyy HH:mm}";

        if (task.CompletedAt.HasValue)
        {
            DetailCompletedRow.Visibility = Visibility.Visible;
            DetailCompletedText.Text = $"{task.CompletedAt:dd.MM.yyyy HH:mm}";
        }
        else
        {
            DetailCompletedRow.Visibility = Visibility.Collapsed;
        }
    }

    private void StatusChip_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || isSyncingFilter || StatusFilterBox == null) return;

        int index = sender == ChipPlanned ? 1
            : sender == ChipInProgress ? 2
            : sender == ChipCompleted ? 3
            : sender == ChipPostponed ? 4
            : 0;

        isSyncingFilter = true;
        StatusFilterBox.SelectedIndex = index;
        isSyncingFilter = false;
        RefreshTasksList();
    }

    private void StatusFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || isSyncingFilter) return;

        isSyncingFilter = true;
        RadioButton target = StatusFilterBox.SelectedIndex switch
        {
            1 => ChipPlanned,
            2 => ChipInProgress,
            3 => ChipCompleted,
            4 => ChipPostponed,
            _ => ChipAll
        };
        target.IsChecked = true;
        isSyncingFilter = false;
        RefreshTasksList();
    }

    private void SortModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized) return;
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

        var dialog = new DeleteTaskWindow(task.Title) { Owner = this };
        if (dialog.ShowDialog() == true)
            manager.DeleteTask(task.Id);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        manager.Save();
        EventStatusText.Text = "Список задач сохранён в файл Data/tasks.json.";
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            MaximizeButton_Click(sender, e);
            return;
        }
        DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
