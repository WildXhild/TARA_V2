using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Tara.App.Reports;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class ReportsView : UserControl
    {
        private ISqliteRepository? _repo;

        public ReportsView()
        {
            InitializeComponent();
            Loaded += ReportsView_Loaded;
            CbReportType.SelectionChanged += CbReportType_SelectionChanged;
        }

        private void ReportsView_Loaded(object sender, RoutedEventArgs e)
        {
            var mw = Application.Current?.MainWindow as MainWindow;
            if (mw == null) return;
            _repo = mw.Repository;
        }

        private void CbReportType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var sel = (CbReportType?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (DpDate != null) DpDate.Visibility = sel == "Daily Expected Occupancy" ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void BtnPreview_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await EnsureWebViewInitialized();
                var html = GenerateHtmlPreview();
                if (WvPreview?.CoreWebView2 != null)
                {
                    WvPreview.CoreWebView2.NavigateToString(html);
                }
                else
                {
                    MessageBox.Show("Preview control not ready.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Preview failed: " + ex.Message);
            }
        }

        private string GenerateHtmlPreview()
        {
            var sel = (CbReportType?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset=\"utf-8\"><style>body{font-family:Segoe UI,Arial;}table{border-collapse:collapse;width:100%;}td,th{border:1px solid #ddd;padding:6px;}th{background:#f3f3f3}</style></head><body>");
            sb.Append($"<h2>{sel}</h2>");
            if (_repo == null)
            {
                sb.Append("<p><em>Repository not initialized</em></p>");
            }
            else if (sel == "Daily Expected Occupancy")
            {
                var date = DpDate?.SelectedDate ?? DateTime.Today;
                sb.Append($"<p>Date: {date:d}</p>");
                var repo = _repo;
                var reservations = repo.GetReservations().Where(r => r.CheckIn < date.AddDays(1) && r.CheckOut > date).ToArray();
                sb.Append("<table><tr><th>Res#</th><th>Room</th><th>Guest</th><th>Dates</th><th>Status</th></tr>");
                foreach (var r in reservations)
                {
                    sb.Append($"<tr><td>{r.Id}</td><td>{r.RoomId}</td><td>{r.GuestId}</td><td>{r.CheckIn:d} - {r.CheckOut:d}</td><td>{r.Status}</td></tr>");
                }
                sb.Append("</table>");
            }
            else
            {
                var repo = _repo;
                var reservations = repo.GetReservations().Where(r => r.Status == Tara.App.Models.ReservationStatus.CheckedIn).ToArray();
                sb.Append($"<p>Checked-in guests: {reservations.Length}</p>");
                sb.Append("<table><tr><th>Res#</th><th>Room</th><th>Guest</th><th>Dates</th></tr>");
                foreach (var r in reservations)
                {
                    sb.Append($"<tr><td>{r.Id}</td><td>{r.RoomId}</td><td>{r.GuestId}</td><td>{r.CheckIn:d} - {r.CheckOut:d}</td></tr>");
                }
                sb.Append("</table>");
            }

            sb.Append("</body></html>");
            return sb.ToString();
        }

        private async Task EnsureWebViewInitialized()
        {
            if (WvPreview == null) throw new InvalidOperationException("Preview control not available");
            if (WvPreview.CoreWebView2 != null) return;
            await WvPreview.EnsureCoreWebView2Async();
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var repo = _repo;
                if (repo == null) { MessageBox.Show("Repository not initialized"); return; }
                var svc = new ReportService(repo);
                var sel = (CbReportType.SelectedItem as ComboBoxItem)?.Content?.ToString();
                if (sel == "Daily Expected Occupancy")
                {
                    var date = DpDate.SelectedDate ?? DateTime.Today;
                    var dlg = new SaveFileDialog { FileName = $"DailyOccupancy_{date:yyyyMMdd}.pdf", Filter = "PDF files (*.pdf)|*.pdf" };
                    if (dlg.ShowDialog() == true)
                    {
                        svc.ExportDailyExpectedOccupancy(date, dlg.FileName);
                        MessageBox.Show($"Exported to {dlg.FileName}");
                    }
                }
                else
                {
                    var dlg = new SaveFileDialog { FileName = "CurrentGuestList.pdf", Filter = "PDF files (*.pdf)|*.pdf" };
                    if (dlg.ShowDialog() == true)
                    {
                        svc.ExportCurrentGuestList(dlg.FileName);
                        MessageBox.Show($"Exported to {dlg.FileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Export failed: " + ex.Message);
            }
        }
    }
}
