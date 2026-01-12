using System;
using System.IO;
using System.Windows;
using Tara.App.Data;
using Tara.App.Repositories;
using Tara.App.ViewModels;

namespace Tara.App
{
    public partial class MainWindow : Window
    {
        public ISqliteRepository Repository { get; }

        public MainWindow()
        {
            InitializeComponent();

            // Basic bootstrap: create DB in local app data folder
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tara");
            Directory.CreateDirectory(folder);
            var dbPath = Path.Combine(folder, "tara.db");

            MigrationService.EnsureDatabase(dbPath);
            Repository = new SqliteRepository(dbPath);

            DataContext = new MainViewModel();
        }

        private void BtnExportGuestList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var svc = new Reports.ReportService(Repository);
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "CurrentGuestList.pdf");
                svc.ExportCurrentGuestList(path);
                MessageBox.Show($"Exported to {path}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}");
            }
        }

        private void BtnExportDailyOccupancy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var svc = new Reports.ReportService(Repository);
                var date = DateTime.Today;
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"DailyOccupancy_{date:yyyyMMdd}.pdf");
                svc.ExportDailyExpectedOccupancy(date, path);
                MessageBox.Show($"Exported to {path}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}");
            }
        }
    }
}
