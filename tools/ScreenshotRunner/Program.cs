using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TaskPlannerWpf;
using TaskPlannerWpf.Data;
using TaskPlannerWpf.Models;
using TaskPlannerWpf.Services;
using TaskPlannerWpf.Views;

namespace ScreenshotRunner;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        string outputDir = args.Length > 0
            ? Path.GetFullPath(args[0])
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "screenshots"));

        Directory.CreateDirectory(outputDir);

        string tempDir = Path.Combine(Path.GetTempPath(), "TaskPlannerDemo");
        if (Directory.Exists(tempDir))
        {
            Directory.Delete(tempDir, recursive: true);
        }

        string tempJsonPath = Path.Combine(tempDir, "Data", "tasks.json");
        Directory.CreateDirectory(Path.GetDirectoryName(tempJsonPath)!);

        try
        {
            var app = new App();
            app.InitializeComponent();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Сценарий 1: Первый запуск с автоматическим созданием 5 демо-задач
            var repo = new JsonTaskRepository(tempJsonPath);
            var manager = new TaskManager(repo, autoSave: true);
            var mainWindow = new MainWindow(manager);
            ShowOffscreen(mainWindow);
            SaveWindowScreenshot(mainWindow, Path.Combine(outputDir, "01_main_window.png"));

            // Сценарий 2: Диалог добавления новой задачи (WorkTask)
            var addDialog = new AddTaskWindow();
            addDialog.PopulateFields(
                isWorkTask: true,
                title: "Подготовить презентацию к защите",
                description: "Собрать слайды с архитектурой ООП, диаграммой классов, интерфейсами и скриншотами WPF-приложения.",
                dueDate: DateTime.Today.AddDays(2),
                priority: TaskPriority.Critical,
                extraInfo: "Курсовая WPF");
            ShowOffscreen(addDialog);
            SaveWindowScreenshot(addDialog, Path.Combine(outputDir, "02_add_task_dialog.png"));
            addDialog.Close();

            // Добавляем новую задачу в TaskManager и проверяем фильтр + сортировку
            var newWorkTask = new WorkTask(
                title: "Подготовить презентацию к защите",
                description: "Собрать слайды с архитектурой ООП, диаграммой классов, интерфейсами и скриншотами WPF-приложения.",
                dueDate: DateTime.Today.AddDays(2),
                priority: TaskPriority.Critical,
                projectName: "Курсовая WPF");
            manager.AddTask(newWorkTask);

            // Сценарий 3: Фильтрация по статусу ("Запланировано") и сортировка по приоритету
            mainWindow.SetStatusFilter(PlannerTaskStatus.Planned);
            mainWindow.SetSortMode(TaskSortMode.PriorityDesc);
            mainWindow.SelectTaskByTitle("Подготовить презентацию к защите");
            PumpDispatcher();
            SaveWindowScreenshot(mainWindow, Path.Combine(outputDir, "03_filter_and_sort.png"));

            // Сценарий 4: Изменение статусов ("Выполнено" и "Отложено") в общем списке
            mainWindow.SetStatusFilter(null);
            mainWindow.SetSortMode(TaskSortMode.DueDateAsc);
            TaskBase jsonTask = manager.Tasks.First(t => t.Title.Contains("полиморфную сериализацию", StringComparison.OrdinalIgnoreCase));
            TaskBase algoTask = manager.Tasks.First(t => t.Title.Contains("алгоритмам", StringComparison.OrdinalIgnoreCase));
            manager.Postpone(algoTask);
            manager.MarkCompleted(jsonTask);
            mainWindow.SelectTaskByTitle(jsonTask.Title);
            PumpDispatcher();
            SaveWindowScreenshot(mainWindow, Path.Combine(outputDir, "04_status_changed.png"));

            // Сценарий 5: Удаление задачи, перезапуск менеджера из JSON и просмотр файла JSON
            TaskBase backupTask = manager.Tasks.First(t => t.Title.Contains("резервного копирования", StringComparison.OrdinalIgnoreCase));
            manager.DeleteTask(backupTask.Id);
            mainWindow.Close();

            var reloadedRepo = new JsonTaskRepository(tempJsonPath);
            var reloadedManager = new TaskManager(reloadedRepo, autoSave: true);
            var reloadedWindow = new MainWindow(reloadedManager);
            reloadedWindow.SelectTaskByTitle("Подготовить презентацию к защите");
            ShowOffscreen(reloadedWindow);
            BitmapSource mainAfterDelete = RenderWindowBitmap(reloadedWindow);
            reloadedWindow.Close();

            var jsonPreview = new JsonPreviewWindow(tempJsonPath)
            {
                Width = 1180,
                Height = 520
            };
            ShowOffscreen(jsonPreview);
            BitmapSource jsonBitmap = RenderWindowBitmap(jsonPreview);
            jsonPreview.Close();

            BitmapSource composite = StackVertically(mainAfterDelete, jsonBitmap);
            SavePng(composite, Path.Combine(outputDir, "05_delete_and_json.png"));

            Console.WriteLine($"Скриншоты успешно сохранены в: {outputDir}");
            return 0;
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static void ShowOffscreen(Window window)
    {
        window.ShowActivated = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -12000;
        window.Top = -12000;
        window.Show();
        PumpDispatcher();
    }

    private static void PumpDispatcher()
    {
        Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        dispatcher.Invoke(() => { }, DispatcherPriority.Render);
    }

    private static void SaveWindowScreenshot(Window window, string outputPath)
    {
        BitmapSource bitmap = RenderWindowBitmap(window);
        SavePng(bitmap, outputPath);
    }

    private static BitmapSource RenderWindowBitmap(Window window)
    {
        PumpDispatcher();

        if (window.Content is not FrameworkElement content)
        {
            throw new InvalidOperationException("Окно не содержит корневого элемента Content.");
        }

        content.UpdateLayout();

        const int titleBarHeight = 32;
        double contentWidth = Math.Ceiling(content.ActualWidth + content.Margin.Left + content.Margin.Right);
        double contentHeight = Math.Ceiling(content.ActualHeight + content.Margin.Top + content.Margin.Bottom);

        int totalWidth = Math.Max(1, (int)contentWidth);
        int totalHeight = Math.Max(1, (int)contentHeight + titleBarHeight);

        var drawingVisual = new DrawingVisual();
        using (DrawingContext dc = drawingVisual.RenderOpen())
        {
            Brush bgBrush = window.Background ?? new SolidColorBrush(Color.FromRgb(0xF4, 0xF6, 0xFA));
            dc.DrawRectangle(bgBrush, null, new Rect(0, 0, totalWidth, totalHeight));

            // Рисуем аккуратную строку заголовка окна WPF
            var titleBarBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF));
            var borderPen = new Pen(new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)), 1);
            dc.DrawRectangle(titleBarBrush, null, new Rect(0, 0, totalWidth, titleBarHeight));
            dc.DrawLine(borderPen, new Point(0, titleBarHeight), new Point(totalWidth, titleBarHeight));

            var titleText = new FormattedText(
                window.Title ?? string.Empty,
                System.Globalization.CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                12.5,
                new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
                1.0);
            dc.DrawText(titleText, new Point(14, (titleBarHeight - titleText.Height) / 2.0));

            var captionText = new FormattedText(
                "—    □    ×",
                System.Globalization.CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                12,
                new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B)),
                1.0);
            dc.DrawText(captionText, new Point(totalWidth - captionText.Width - 14, (titleBarHeight - captionText.Height) / 2.0));

            // Рендерим живое содержимое WPF-окна
            var contentBrush = new VisualBrush(content)
            {
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top
            };
            dc.DrawRectangle(
                contentBrush,
                null,
                new Rect(content.Margin.Left, titleBarHeight + content.Margin.Top, content.ActualWidth, content.ActualHeight));

            // Внешняя рамка окна 1 px
            dc.DrawRectangle(null, borderPen, new Rect(0.5, 0.5, totalWidth - 1, totalHeight - 1));
        }

        var rtb = new RenderTargetBitmap(totalWidth, totalHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(drawingVisual);
        rtb.Freeze();
        return rtb;
    }

    private static BitmapSource StackVertically(BitmapSource top, BitmapSource bottom)
    {
        const int gap = 14;
        int width = Math.Max(top.PixelWidth, bottom.PixelWidth);
        int height = top.PixelHeight + gap + bottom.PixelHeight;

        var drawingVisual = new DrawingVisual();
        using (DrawingContext dc = drawingVisual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)), null, new Rect(0, 0, width, height));
            dc.DrawImage(top, new Rect((width - top.PixelWidth) / 2.0, 0, top.PixelWidth, top.PixelHeight));
            dc.DrawImage(bottom, new Rect((width - bottom.PixelWidth) / 2.0, top.PixelHeight + gap, bottom.PixelWidth, bottom.PixelHeight));
        }

        var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(drawingVisual);
        rtb.Freeze();
        return rtb;
    }

    private static void SavePng(BitmapSource bitmap, string outputPath)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using FileStream fs = File.Create(outputPath);
        encoder.Save(fs);
    }
}
