using System.Windows;
using TaskPlannerWpf.Models;

namespace TaskPlannerWpf.Views;

public partial class AddTaskWindow : Window
{
    public AddTaskWindow()
    {
        InitializeComponent();

        PriorityComboBox.ItemsSource = new List<PriorityOption>
        {
            new("Низкий", TaskPriority.Low),
            new("Средний", TaskPriority.Medium),
            new("Высокий", TaskPriority.High),
            new("Критический", TaskPriority.Critical)
        };

        DueDatePicker.SelectedDate = DateTime.Today.AddDays(3);
        ApplyTaskTypeDefaults();
    }

    public TaskBase? CreatedTask { get; private set; }

    internal void PopulateFields(
        bool isWorkTask,
        string title,
        string description,
        DateTime dueDate,
        TaskPriority priority,
        string extraInfo)
    {
        if (isWorkTask)
        {
            WorkTaskRadio.IsChecked = true;
        }
        else
        {
            PersonalTaskRadio.IsChecked = true;
        }

        TitleTextBox.Text = title;
        DescriptionTextBox.Text = description;
        DueDatePicker.SelectedDate = dueDate;
        SelectPriority(priority);
        ExtraFieldTextBox.Text = extraInfo;
    }

    private void TaskTypeRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || PriorityComboBox is null || ExtraFieldLabel is null || ExtraFieldTextBox is null)
        {
            return;
        }

        ApplyTaskTypeDefaults();
    }

    private void ApplyTaskTypeDefaults()
    {
        bool isWork = WorkTaskRadio.IsChecked == true;
        TaskBase prototype = isWork
            ? new WorkTask("Шаблон", string.Empty, DateTime.Today.AddDays(1))
            : new PersonalTask("Шаблон", string.Empty, DateTime.Today.AddDays(1));

        ExtraFieldLabel.Text = isWork
            ? "Проект (для рабочей задачи)"
            : "Категория (для личной задачи)";

        if (string.IsNullOrWhiteSpace(ExtraFieldTextBox.Text) ||
            ExtraFieldTextBox.Text == "Курсовая работа" ||
            ExtraFieldTextBox.Text == "Личное")
        {
            ExtraFieldTextBox.Text = isWork ? "Курсовая работа" : "Личное";
        }

        SelectPriority(prototype.DefaultPriority);
    }

    private void SelectPriority(TaskPriority priority)
    {
        if (PriorityComboBox.ItemsSource is not IEnumerable<PriorityOption> options)
        {
            return;
        }

        foreach (PriorityOption option in options)
        {
            if (option.Priority == priority)
            {
                PriorityComboBox.SelectedItem = option;
                break;
            }
        }
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        ValidationBanner.Visibility = Visibility.Collapsed;

        DateTime dueDate = DueDatePicker.SelectedDate ?? default;
        TaskPriority priority = (PriorityComboBox.SelectedItem as PriorityOption)?.Priority ?? TaskPriority.Medium;
        string title = TitleTextBox.Text;
        string description = DescriptionTextBox.Text;
        string extra = ExtraFieldTextBox.Text;

        try
        {
            CreatedTask = WorkTaskRadio.IsChecked == true
                ? new WorkTask(title, description, dueDate, priority, extra)
                : new PersonalTask(title, description, dueDate, priority, extra);

            DialogResult = true;
            Close();
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            ValidationErrorText.Text = ex.Message;
            ValidationBanner.Visibility = Visibility.Visible;
        }
    }

    private sealed record PriorityOption(string DisplayName, TaskPriority Priority);
}
