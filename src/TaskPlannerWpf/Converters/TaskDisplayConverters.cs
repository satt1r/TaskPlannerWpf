using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using TaskPlannerWpf.Models;

namespace TaskPlannerWpf.Converters;

public sealed class TaskStatusToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is PlannerTaskStatus status
            ? status switch
            {
                PlannerTaskStatus.Planned => "Запланировано",
                PlannerTaskStatus.InProgress => "В процессе",
                PlannerTaskStatus.Completed => "Выполнено",
                PlannerTaskStatus.Postponed => "Отложено",
                _ => status.ToString()
            }
            : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class TaskStatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush PlannedBrush = CreateFrozen("#1D4ED8");
    private static readonly SolidColorBrush InProgressBrush = CreateFrozen("#B45309");
    private static readonly SolidColorBrush CompletedBrush = CreateFrozen("#15803D");
    private static readonly SolidColorBrush PostponedBrush = CreateFrozen("#6D28D9");
    private static readonly SolidColorBrush FallbackBrush = CreateFrozen("#475569");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is PlannerTaskStatus status
            ? status switch
            {
                PlannerTaskStatus.Planned => PlannedBrush,
                PlannerTaskStatus.InProgress => InProgressBrush,
                PlannerTaskStatus.Completed => CompletedBrush,
                PlannerTaskStatus.Postponed => PostponedBrush,
                _ => FallbackBrush
            }
            : FallbackBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class TaskStatusToBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush PlannedBg = CreateFrozen("#DBEAFE");
    private static readonly SolidColorBrush InProgressBg = CreateFrozen("#FEF3C7");
    private static readonly SolidColorBrush CompletedBg = CreateFrozen("#DCFCE7");
    private static readonly SolidColorBrush PostponedBg = CreateFrozen("#EDE9FE");
    private static readonly SolidColorBrush FallbackBg = CreateFrozen("#E2E8F0");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is PlannerTaskStatus status
            ? status switch
            {
                PlannerTaskStatus.Planned => PlannedBg,
                PlannerTaskStatus.InProgress => InProgressBg,
                PlannerTaskStatus.Completed => CompletedBg,
                PlannerTaskStatus.Postponed => PostponedBg,
                _ => FallbackBg
            }
            : FallbackBg;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class TaskPriorityToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is TaskPriority priority
            ? priority switch
            {
                TaskPriority.Low => "Низкий",
                TaskPriority.Medium => "Средний",
                TaskPriority.High => "Высокий",
                TaskPriority.Critical => "Критический",
                _ => priority.ToString()
            }
            : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class TaskPriorityToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush LowBrush = CreateFrozen("#475569");
    private static readonly SolidColorBrush MediumBrush = CreateFrozen("#0369A1");
    private static readonly SolidColorBrush HighBrush = CreateFrozen("#C2410C");
    private static readonly SolidColorBrush CriticalBrush = CreateFrozen("#B91C1C");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is TaskPriority priority
            ? priority switch
            {
                TaskPriority.Low => LowBrush,
                TaskPriority.Medium => MediumBrush,
                TaskPriority.High => HighBrush,
                TaskPriority.Critical => CriticalBrush,
                _ => LowBrush
            }
            : LowBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class TaskPriorityToBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush LowBg = CreateFrozen("#F1F5F9");
    private static readonly SolidColorBrush MediumBg = CreateFrozen("#E0F2FE");
    private static readonly SolidColorBrush HighBg = CreateFrozen("#FFEDD5");
    private static readonly SolidColorBrush CriticalBg = CreateFrozen("#FEE2E2");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is TaskPriority priority
            ? priority switch
            {
                TaskPriority.Low => LowBg,
                TaskPriority.Medium => MediumBg,
                TaskPriority.High => HighBg,
                TaskPriority.Critical => CriticalBg,
                _ => LowBg
            }
            : LowBg;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class TaskTypeToBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush WorkBg = CreateFrozen("#E0E7FF");
    private static readonly SolidColorBrush PersonalBg = CreateFrozen("#CCFBF1");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string label && label == "Рабочая" ? WorkBg : PersonalBg;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class TaskTypeToForegroundConverter : IValueConverter
{
    private static readonly SolidColorBrush WorkFg = CreateFrozen("#3730A3");
    private static readonly SolidColorBrush PersonalFg = CreateFrozen("#0F766E");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string label && label == "Рабочая" ? WorkFg : PersonalFg;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class OverdueToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush OverdueBrush = CreateFrozen("#DC2626");
    private static readonly SolidColorBrush NormalBrush = CreateFrozen("#475569");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool isOverdue && isOverdue ? OverdueBrush : NormalBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class NullToBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is not null;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool invert = string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase);
        bool hasValue = value is not null && (!(value is string s) || !string.IsNullOrWhiteSpace(s));
        if (invert)
        {
            hasValue = !hasValue;
        }

        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
