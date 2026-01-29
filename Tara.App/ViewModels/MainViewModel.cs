using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Tara.App.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged, System.IDisposable
    {
        private string _title = "TARA — Reservation System";
        public string Title { get => _title; set { _title = value; OnPropertyChanged(); } }

        private readonly System.EventHandler<Tara.App.Services.ThemeService.ThemeChangedEventArgs> _themeHandler;

        public MainViewModel()
        {
            _themeHandler = new System.EventHandler<Tara.App.Services.ThemeService.ThemeChangedEventArgs>(ThemeService_ThemeChanged);
            try
            {
                Tara.App.Services.ThemeService.ThemeChanged += _themeHandler;
            }
            catch { }
        }

        private void ThemeService_ThemeChanged(object? sender, Tara.App.Services.ThemeService.ThemeChangedEventArgs e)
        {
            Title = "TARA — Reservation System (theme updated)";
        }

        public void Dispose()
        {
            try
            {
                Tara.App.Services.ThemeService.ThemeChanged -= _themeHandler;
            }
            catch { }
            System.GC.SuppressFinalize(this);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
