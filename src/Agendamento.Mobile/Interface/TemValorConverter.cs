using System.Globalization;

namespace AgendamentoLocal.Mobile.Interface;

public sealed class TemValorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string texto ? !string.IsNullOrWhiteSpace(texto) : value is not null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
