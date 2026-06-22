using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;
using System.Windows.Data;

namespace CondensateDispatcher.Converters
{
    /// <summary>
    /// Конвертер для преобразования процента заполнения в высоту индикатора (в пикселях)
    /// Используется в DashboardView для визуализации уровней РВС
    /// </summary>
    public class PercentageToHeightConverter : IValueConverter
    {
        /// <summary>
        /// Преобразование процента в высоту
        /// </summary>
        /// <param name="value">Процент заполнения (0-100)</param>
        /// <param name="targetType">Целевой тип (должен быть double)</param>
        /// <param name="parameter">Дополнительный параметр (не используется)</param>
        /// <param name="culture">Культура (не используется)</param>
        /// <returns>Высота в пикселях (максимум 120px)</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Проверяем, что значение является числом
            if (value is double percentage)
            {
                // Ограничиваем процент диапазоном 0-100
                percentage = Math.Max(0, Math.Min(100, percentage));

                // Максимальная высота индикатора = 120 пикселей
                double maxHeight = 120.0;

                // Рассчитываем высоту пропорционально проценту
                return (percentage / 100.0) * maxHeight;
            }

            // Если значение некорректное, возвращаем 0
            return 0.0;
        }

        /// <summary>
        /// Обратное преобразование (не требуется для данного сценария)
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Этот метод не используется в нашем приложении
            // (мы только отображаем данные, не редактируем высоту напрямую)
            throw new NotImplementedException();
        }
    }
}
