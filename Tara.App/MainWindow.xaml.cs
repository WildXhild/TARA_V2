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

            // Show splash
            try
            {
                var splash = new SplashWindow();
                splash.Owner = this;
                splash.ShowDialog();
            }
            catch { }

            // Activation flow
            var settings = new SettingsService(dbPath);
            var showPrompt = settings.Get("ShowActivationPrompt");
            var shouldPrompt = !settings.IsActivated() && (string.IsNullOrEmpty(showPrompt) || !string.Equals(showPrompt, "False", StringComparison.OrdinalIgnoreCase));
            if (shouldPrompt)
            {
                var aw = new ActivationWindow(settings) { Owner = this };
                aw.ShowDialog();
            }

            // First-time setup: if no admin user exists, run setup
            bool needsSetup = false;
            try
            {
                using var conn = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = dbPath }.ToString());
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT COUNT(1) FROM users";
                var o = cmd.ExecuteScalar();
                var c = o == null || o == DBNull.Value ? 0L : Convert.ToInt64(o);
                needsSetup = c == 0;
            }
            catch { }

            if (needsSetup)
            {
                var fst = new FirstTimeSetupWindow(dbPath) { Owner = this };
                fst.ShowDialog();
            }

            Repository = new SqliteRepository(dbPath);

            // Show summary popup on startup
            try
            {
                var summary = new Views.SummaryWindow() { Owner = this };
                summary.ShowDialog();
            }
            catch { }

            DataContext = new MainViewModel();

            // If there are arrivals today, open Expectancy tab
            try
            {
                var hasArrivalsToday = Repository.GetReservations().Any(r => r.CheckIn.Date == DateTime.Today && r.Status == Models.ReservationStatus.Booked);
                if (hasArrivalsToday)
                {
                    try { MainTabControl.SelectedItem = TabExpectancy; } catch { }
                }
            }
            catch { }

            // Show login and hide Admin tab for non-admins
            try
            {
                var appSettings = new Data.SettingsService(dbPath);
                var current = appSettings.Get("CurrentUser");
                var role = appSettings.Get("CurrentRole");
                if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(role))
                {
                    var lw = new Views.LoginWindow(Repository) { Owner = this };
                    if (lw.ShowDialog() == true)
                    {
                        appSettings.Set("CurrentUser", lw.AuthenticatedUser ?? string.Empty);
                        appSettings.Set("CurrentRole", lw.AuthenticatedRole ?? string.Empty);
                        role = lw.AuthenticatedRole;
                    }
                }

                if (!string.Equals(role, "Administrator", StringComparison.OrdinalIgnoreCase))
                {
                    try { TabAdmin.Visibility = System.Windows.Visibility.Collapsed; } catch { }
                }
            }
            catch { }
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

        private void BtnReports_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MainTabControl == null) return;
                MainTabControl.SelectedItem = TabReports;
            }
            catch { }
        }
    }
}
