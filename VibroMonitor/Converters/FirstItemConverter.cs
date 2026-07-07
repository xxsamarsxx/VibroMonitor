using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace VibroMonitor.Converters
{
    public class FirstItemConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IEnumerable collection)
            {
                foreach (var item in collection)
                {
                    return item;
                }
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
