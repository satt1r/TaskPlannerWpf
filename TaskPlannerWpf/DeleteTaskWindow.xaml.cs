using System.Windows;
using System.Windows.Input;

namespace TaskPlannerWpf;

public partial class DeleteTaskWindow : Window
{
    public DeleteTaskWindow(string taskTitle)
    {
        InitializeComponent();
        MessageText.Text = $"Задача «{taskTitle}» будет безвозвратно удалена из списка и локального хранилища.";
    }

    private void ConfirmDelete_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Surface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
}
