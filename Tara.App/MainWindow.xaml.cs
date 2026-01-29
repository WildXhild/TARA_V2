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

            // Show splash (don't assign Owner before window is shown)
            try
            {
                var splash = new SplashWindow();
                splash.ShowDialog();
            }
            catch { }

            // Activation flow
            var settings = new SettingsService(dbPath);
            var showPrompt = settings.Get("ShowActivationPrompt");
            var shouldPrompt = !settings.IsActivated() && (string.IsNullOrEmpty(showPrompt) || !string.Equals(showPrompt, "False", StringComparison.OrdinalIgnoreCase));
            if (shouldPrompt)
            {
                var aw = new ActivationWindow(settings);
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
                var fst = new FirstTimeSetupWindow(dbPath);
                fst.ShowDialog();
            }

            Repository = new SqliteRepository(dbPath);

            // Apply theme (creator palette or admin-provided BrandColors)
            try { Services.ThemeService.ApplyTheme(dbPath); } catch { }

            // Apply background image from property settings if provided
            try
            {
                var bgPath = Repository.GetAppSetting("BackgroundPath");
                if (!string.IsNullOrEmpty(bgPath) && System.IO.File.Exists(bgPath))
                {
                    var bi = new System.Windows.Media.Imaging.BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(bgPath);
                    bi.EndInit();
                    this.Background = new System.Windows.Media.ImageBrush(bi) { Stretch = System.Windows.Media.Stretch.UniformToFill };
                }
            }
            catch { }

            // Load logo image from property settings if provided
            // Refresh rooms board assets (logo/background) so dashboard shows any saved images
            try
            {
                try
                {
                    var tc = this.FindName("MainTabControl") as System.Windows.Controls.TabControl;
                    if (tc != null)
                    {
                        foreach (var item in tc.Items)
                        {
                            if (item is System.Windows.Controls.TabItem ti && ti.Content is Views.RoomsBoardView rb)
                            {
                                try { rb.RefreshAssets(); } catch { }
                            }
                        }
                    }
                }
                catch { }
            }
            catch { }

            DataContext = new MainViewModel();

            // Dispose view-model on window close to allow cleanup (unsubscribe events)
            this.Closed += MainWindow_Closed;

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

            // Mandatory login on each app start: show LoginWindow and require success
            try
            {
                var appSettings = new Data.SettingsService(dbPath);
                var lw = new Views.LoginWindow(Repository);
                if (lw.ShowDialog() != true)
                {
                    // if login cancelled or failed, exit application
                    try { Application.Current.Shutdown(); } catch { }
                    return;
                }
                // store current user/role for session (still persisted if desired)
                try { appSettings.Set("CurrentUser", lw.AuthenticatedUser ?? string.Empty); appSettings.Set("CurrentRole", lw.AuthenticatedRole ?? string.Empty); } catch { }
                var role = lw.AuthenticatedRole;
                if (!string.Equals(role, "Administrator", StringComparison.OrdinalIgnoreCase))
                {
                    try { TabAdmin.Visibility = System.Windows.Visibility.Collapsed; } catch { }
                }
                // Ensure the dashboard (first tab) is shown after successful login
                try { if (MainTabControl != null) MainTabControl.SelectedIndex = 0; } catch { }
            }
            catch { }
        }

        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            try
            {
                if (DataContext is System.IDisposable d) d.Dispose();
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

        private void BtnSummary_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var summary = new Views.SummaryWindow();
                summary.Owner = this;
                summary.ShowDialog();
            }
            catch { }
        }
    }
}
