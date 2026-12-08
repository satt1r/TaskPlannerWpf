using System.Windows;
using System.Windows.Input;

namespace TaskPlannerWpf;

public partial class DeleteTaskWindow : Window
{
    public DeleteTaskWindow(string taskTitle)
    {
        InitializeComponent();
        MessageText.Text = $"Задача «{taskTitle}» будет удалена из списка и файла Data/tasks.json.";
    }

    private void ConfirmDelete_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Surface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
}
