using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace UPsystP
{
    public class DiscountBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Пытаемся безопасно преобразовать значение в число
            if (value != null && decimal.TryParse(value.ToString(), out decimal discount))
            {
                if (discount > 15)
                {
                    // Если скидка > 15%, зеленый цвет
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8B57"));
                }
            }

            // Иначе возвращаем основной белый фон 
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFFF"));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}