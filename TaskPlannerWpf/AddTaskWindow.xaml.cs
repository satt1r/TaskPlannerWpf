using System.Windows;
using System.Windows.Input;

namespace TaskPlannerWpf;

public partial class AddTaskWindow : Window
{
    private readonly TaskBase? original;

    public AddTaskWindow(TaskBase? task = null, bool personal = false)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        original = task;
        if (task is PersonalTask || (task == null && personal))
            PersonalTypeChip.IsChecked = true;
        else
            WorkTypeChip.IsChecked = true;

        DueDatePicker.SelectedDate = task?.DueDate ?? DateTime.Today.AddDays(3);
        if (task == null) return;

        Title = "Изменить задачу";
        Subtitle.Text = "Обновите параметры задачи и сохраните изменения";
        CreateButton.Content = "Сохранить";
        TitleTextBox.Text = task.Title;
        DescriptionTextBox.Text = task.Description;
        PriorityBox.SelectedIndex = (int)task.Priority - 1;
        ExtraFieldTextBox.Text = task.ExtraValue;
    }

    public TaskBase? CreatedTask { get; private set; }

    private void TaskTypeChip_Checked(object sender, RoutedEventArgs e)
    {
        bool isWork = sender == WorkTypeChip;
        ExtraFieldLabel.Text = isWork ? "Проект" : "Категория";
        if (original == null)
            PriorityBox.SelectedIndex = (int)(isWork ? TaskPriority.High : TaskPriority.Medium) - 1;
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        if (DueDatePicker.SelectedDate is not DateTime dueDate)
        {
            ShowError("Укажите срок выполнения.");
            return;
        }

        TaskPriority priority = (TaskPriority)(PriorityBox.SelectedIndex + 1);
        string title = TitleTextBox.Text;
        string description = DescriptionTextBox.Text;
        string extra = ExtraFieldTextBox.Text;

        try
        {
            CreatedTask = WorkTypeChip.IsChecked == true
                ? new WorkTask(title, description, dueDate, priority, extra, original)
                : new PersonalTask(title, description, dueDate, priority, extra, original);
            DialogResult = true;
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        ErrorText.BringIntoView();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
}
