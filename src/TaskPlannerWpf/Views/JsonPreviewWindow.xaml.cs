using System.IO;
using System.Text;
using System.Windows;

namespace TaskPlannerWpf.Views;

public partial class JsonPreviewWindow : Window
{
    public JsonPreviewWindow(string filePath)
    {
        InitializeComponent();

        FilePathText.Text = $"Файл: {filePath}";
        JsonContentTextBox.Text = File.Exists(filePath)
            ? File.ReadAllText(filePath, Encoding.UTF8)
            : "Файл JSON ещё не создан.";
    }
}
