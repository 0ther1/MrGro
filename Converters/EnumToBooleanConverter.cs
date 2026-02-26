using System.Globalization;
using System.Windows.Data;

namespace MrGro.Converters
{
    /// <summary>
    /// Enum to boolean converter
    /// </summary>
    public class EnumToBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return false;

            if (parameter is string parameterString)
            {
                if (Enum.TryParse(value.GetType(), parameterString, out var enumValue))
                {
                    return value.Equals(enumValue);
                }
            }

            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isChecked && isChecked)
            {
                if (parameter is string parameterString)
                {
                    return Enum.Parse(targetType, parameterString);
                }
            }

            return Binding.DoNothing;
        }
    }
}
