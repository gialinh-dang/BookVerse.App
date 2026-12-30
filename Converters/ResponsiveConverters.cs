using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;

namespace BookVerse.App.Converters;

/// <summary>
/// Responsiv layout (punkt 10). Värdet är en bredd (t.ex. fönstrets ActualWidth).
/// Parameter: "brytpunkt|bredvärde|smalvärde", t.ex. "1000|Visible|Collapsed" eller "1100|420|NaN".
/// Om bredden är minst brytpunkten används bredvärdet, annars smalvärdet.
/// Texten konverteras automatiskt till rätt typ (Visibility, int, double, Thickness …).
/// </summary>
public class BreakpointConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parts = (parameter as string ?? string.Empty).Split('|');
        if (parts.Length != 3 || value is not double width) return Binding.DoNothing;

        var breakpoint = double.Parse(parts[0], CultureInfo.InvariantCulture);
        var text = width >= breakpoint ? parts[1] : parts[2];

        if (targetType == typeof(object) || targetType == typeof(string)) return text;
        return TypeDescriptor.GetConverter(targetType).ConvertFromInvariantString(text);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Antal kolumner i bokrutnätet utifrån tillgänglig bredd.
/// Parameter: "minstaKortbredd|maxKolumner", t.ex. "240|5" → 1–5 kolumner.
/// </summary>
public class ColumnsForWidthConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parts = (parameter as string ?? "240|5").Split('|');
        var minWidth = double.Parse(parts[0], CultureInfo.InvariantCulture);
        var max = int.Parse(parts[1], CultureInfo.InvariantCulture);
        var width = value is double w ? w : 0;
        return Math.Clamp((int)(width / minWidth), 1, max);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Markerar aktiv sida i menyn (punkt 03). Returnerar "Active" när värdet är lika med parametern,
/// annars null. Används som Tag på menyknappar: en Trigger i stilen reagerar på Tag = "Active".
/// </summary>
public class ActiveTagConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.Ordinal) ? "Active" : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Som ActiveTagConverter men för knappar i en lista (t.ex. städerna).
/// values[0] = aktiv sida, values[1] = knappens värde. Parametern läggs före värdet: "City:" + "Malmö".
/// </summary>
public class ActiveTagMultiConverter : IMultiValueConverter
{
    public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length < 2) return null;
        var key = $"{parameter}{values[1]}";
        return string.Equals(values[0]?.ToString(), key, StringComparison.Ordinal) ? "Active" : null;
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
