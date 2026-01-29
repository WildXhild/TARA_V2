using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Tara.App.Models;

namespace Tara.App.Converters
{
    public class RoomIdToDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (value == null) return string.Empty;
                if (!long.TryParse(value.ToString(), out var id)) return value?.ToString() ?? string.Empty;
                var mw = Application.Current?.MainWindow as MainWindow;
                var repo = mw?.Repository;
                if (repo == null) return id.ToString();
                var room = repo.GetRoomById(id);
                if (room == null) return id.ToString();
                var cat = repo.GetRoomCategory(room.CategoryId);
                var catLabel = cat != null ? (string.IsNullOrEmpty(cat.Code) ? cat.Description : cat.Code) : string.Empty;
                if (!string.IsNullOrEmpty(catLabel))
                    return $"{catLabel} ({room.Number ?? id.ToString()})";
                return room.Number ?? id.ToString();
            }
            catch { return value?.ToString() ?? string.Empty; }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
