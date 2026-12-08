using System.Windows;
using System.Windows.Controls;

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

    private void TaskTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized || ExtraFieldLabel == null || PriorityBox == null || ExtraFieldTextBox == null)
            return;

        ApplyTaskTypeDefaults();
    }

    private void ApplyTaskTypeDefaults()
    {
        bool isWork = TaskTypeBox.SelectedIndex == 0;
        TaskBase template = isWork
            ? new WorkTask("Шаблон", "", DateTime.Today.AddDays(1))
            : new PersonalTask("Шаблон", "", DateTime.Today.AddDays(1));

        ExtraFieldLabel.Text = isWork ? "Проект" : "Категория";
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
        DateTime dueDate = DueDatePicker.SelectedDate ?? default;
        TaskPriority priority = (TaskPriority)(PriorityBox.SelectedIndex + 1);
        string title = TitleTextBox.Text;
        string description = DescriptionTextBox.Text;
        string extra = ExtraFieldTextBox.Text;

        try
        {
            CreatedTask = TaskTypeBox.SelectedIndex == 0
                ? new WorkTask(title, description, dueDate, priority, extra)
                : new PersonalTask(title, description, dueDate, priority, extra);

            DialogResult = true;
            Close();
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
