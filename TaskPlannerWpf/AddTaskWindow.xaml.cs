using System.Windows;
using System.Windows.Input;

namespace TaskPlannerWpf;

public partial class AddTaskWindow : Window
{
    public AddTaskWindow()
    {
        InitializeComponent();
        DueDatePicker.SelectedDate = DateTime.Today.AddDays(3);
        ApplyTaskTypeDefaults();
    }

    public TaskBase? CreatedTask { get; private set; }

    private void TaskTypeChip_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized || ExtraFieldLabel == null || PriorityBox == null || ExtraFieldTextBox == null)
            return;

        ApplyTaskTypeDefaults();
    }

    private void ApplyTaskTypeDefaults()
    {
        bool isWork = WorkTypeChip.IsChecked == true;
        TaskBase template = isWork
            ? new WorkTask("Шаблон", "", DateTime.Today.AddDays(1))
            : new PersonalTask("Шаблон", "", DateTime.Today.AddDays(1));

        ExtraFieldLabel.Text = isWork ? "Проект (WorkTask)" : "Категория (PersonalTask)";
        PriorityBox.SelectedIndex = (int)template.DefaultPriority - 1;

        if (string.IsNullOrWhiteSpace(ExtraFieldTextBox.Text) ||
            ExtraFieldTextBox.Text == "Курсовая работа" ||
            ExtraFieldTextBox.Text == "Личное")
        {
            ExtraFieldTextBox.Text = isWork ? "Курсовая работа" : "Личное";
        }
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorBanner.Visibility = Visibility.Collapsed;

        DateTime dueDate = DueDatePicker.SelectedDate ?? default;
        TaskPriority priority = (TaskPriority)(PriorityBox.SelectedIndex + 1);
        string title = TitleTextBox.Text;
        string description = DescriptionTextBox.Text;
        string extra = ExtraFieldTextBox.Text;

        try
        {
            CreatedTask = WorkTypeChip.IsChecked == true
                ? new WorkTask(title, description, dueDate, priority, extra)
                : new PersonalTask(title, description, dueDate, priority, extra);

            DialogResult = true;
            Close();
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            ErrorText.Text = ex.Message;
            ErrorBanner.Visibility = Visibility.Visible;
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
}
