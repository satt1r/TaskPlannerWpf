using System.Windows;
using System.Windows.Controls;

namespace TaskPlannerWpf;

public partial class MainWindow : Window
{
    private readonly TaskManager manager;
    private readonly RadioButton[] statusButtons;

    public MainWindow() : this(new TaskManager(new JsonTaskRepository()))
    {
    }

    internal MainWindow(TaskManager taskManager)
    {
        InitializeComponent();
        manager = taskManager ?? throw new ArgumentNullException(nameof(taskManager));
        statusButtons = [AllTasks, Planned, InProgress, Completed, Postponed];

        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        SizeChanged += (_, _) =>
        {
            NavigationPanel.Width = ActualWidth < 1160 ? 191 : 225;
            DetailsPanel.Width = ActualWidth < 1160 ? 293 : 333;
        };

        manager.TasksChanged += OnTasksChanged;
        manager.Load();
    }

    private void OnTasksChanged(object? sender, TaskChangedEventArgs e)
    {
        EventStatusText.Text = e.Action == TaskChangeAction.Loaded && manager.AutoSave
            ? $"{e.Message} · Автосохранение включено" : e.Message;

        AllTasks.DataContext = AllTypes.DataContext = manager.TotalCount;
        Planned.DataContext = manager.Tasks.Count(t => t.Status == PlannerTaskStatus.Planned);
        InProgress.DataContext = manager.InProgressCount;
        Completed.DataContext = manager.CompletedCount;
        Postponed.DataContext = manager.Tasks.Count(t => t.Status == PlannerTaskStatus.Postponed);
        Work.DataContext = manager.Tasks.Count(t => t is WorkTask);
        Personal.DataContext = manager.Tasks.Count(t => t is PersonalTask);
        ProgressText.Text = $"{manager.CompletedCount} из {manager.TotalCount}";
        Progress.Value = manager.TotalCount == 0 ? 0 : (double)manager.CompletedCount / manager.TotalCount;
        RefreshTasksList(e.Task?.Id);
    }

    private void RefreshTasksList(Guid? preferredId = null)
    {
        Guid? selectedId = preferredId ?? (TasksListBox.SelectedItem as TaskBase)?.Id;
        PlannerTaskStatus? filter = StatusFilterBox.SelectedIndex switch
        {
            1 => PlannerTaskStatus.Planned,
            2 => PlannerTaskStatus.InProgress,
            3 => PlannerTaskStatus.Completed,
            4 => PlannerTaskStatus.Postponed,
            _ => null
        };
        bool? workOnly = Work.IsChecked == true ? true : Personal.IsChecked == true ? false : null;
        var sortMode = (TaskSortMode)SortModeBox.SelectedIndex;
        var filtered = manager.GetFilteredAndSortedTasks(filter, sortMode, SearchBox.Text, workOnly);

        PageTitle.Text = filter.HasValue ? statusButtons[StatusFilterBox.SelectedIndex].Content.ToString()
            : workOnly switch { true => "Рабочие задачи", false => "Личные задачи", null => "Все задачи" };
        VisibleCountText.Text = $"Показано {filtered.Count} из {manager.TotalCount} задач · " +
                                $"в работе {manager.InProgressCount}, выполнено {manager.CompletedCount}";

        EmptyState.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyListHintText.Text = manager.TotalCount == 0 ? "Задач пока нет" : "Задачи не найдены";
        EmptyHelp.Text = manager.TotalCount == 0 ? "Нажмите «Новая задача», чтобы начать."
                                                 : "Измените запрос или выберите другие фильтры.";

        TasksListBox.ItemsSource = null;
        TasksListBox.ItemsSource = filtered;
        TasksListBox.SelectedItem = filtered.FirstOrDefault(t => t.Id == selectedId) ?? filtered.FirstOrDefault();
        if (TasksListBox.SelectedItem == null)
            ShowSelectedTaskInfo(null);
        else if (preferredId.HasValue)
            TasksListBox.ScrollIntoView(TasksListBox.SelectedItem);
    }

    private void TaskScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource is ScrollViewer viewer)
        {
            double scrollbar = viewer.ComputedVerticalScrollBarVisibility == Visibility.Visible
                ? SystemParameters.VerticalScrollBarWidth : 0;
            ColumnHeaders.Margin = new Thickness(0, 0, scrollbar, 0);
        }
    }

    private void TasksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        ShowSelectedTaskInfo(TasksListBox.SelectedItem as TaskBase);

    private void ShowSelectedTaskInfo(TaskBase? task)
    {
        EditActions.IsEnabled = StatusActions.IsEnabled = task != null;
        CompleteButton.Content = task?.IsCompleted == true ? "Вернуть в запланированные" : "Отметить выполненной";
        DetailContent.Visibility = task == null ? Visibility.Collapsed : Visibility.Visible;
        DetailEmptyText.Visibility = task == null ? Visibility.Visible : Visibility.Collapsed;
        DetailContent.DataContext = task;
        DetailContent.ScrollToTop();
    }

    private void Status_Checked(object sender, RoutedEventArgs e)
    {
        if (manager == null) return;
        StatusFilterBox.SelectedIndex = Array.IndexOf(statusButtons, (RadioButton)sender);
    }

    private void StatusFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (manager == null || StatusFilterBox.SelectedIndex < 0) return;
        statusButtons[StatusFilterBox.SelectedIndex].IsChecked = true;
        RefreshTasksList();
    }

    private void Section_Checked(object sender, RoutedEventArgs e)
    {
        if (manager != null) RefreshTasksList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (manager != null) RefreshTasksList();
    }

    private void SortModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (manager != null) RefreshTasksList();
    }

    private void AddTaskButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddTaskWindow(personal: Personal.IsChecked == true) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.CreatedTask == null) return;

        SearchBox.Clear();
        AllTasks.IsChecked = true;
        if ((Work.IsChecked == true && dialog.CreatedTask is PersonalTask) ||
            (Personal.IsChecked == true && dialog.CreatedTask is WorkTask))
            AllTypes.IsChecked = true;
        manager.AddTask(dialog.CreatedTask);
    }

    private void EditTask_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is not TaskBase task) return;
        var dialog = new AddTaskWindow(task) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.CreatedTask != null)
            manager.UpdateTask(dialog.CreatedTask);
    }

    private void InProgressButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase task)
            manager.StartProgress(task);
    }

    private void CompleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (TasksListBox.SelectedItem is TaskBase task)
            ToggleCompletion(task);
    }

    private void TaskCheck_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: TaskBase task })
            ToggleCompletion(task);
    }

    private void ToggleCompletion(TaskBase task)
    {
        if (task.IsCompleted) manager.ResetToPlanned(task);
        else manager.MarkCompleted(task);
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
        EventStatusText.Text = "Список задач сохранён в Data/tasks.json.";
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
