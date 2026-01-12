using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using System;
using System.Linq;
using Tara.App.Models;
using Tara.App.Repositories;

namespace Tara.App.Reports
{
    public class ReportService
    {
        private readonly ISqliteRepository _repo;

        public ReportService(ISqliteRepository repo)
        {
            _repo = repo;
        }

        public void ExportCurrentGuestList(string outputPath)
        {
            var reservations = _repo.GetReservations().Where(r => r.Status == ReservationStatus.CheckedIn).ToArray();

            using var doc = new PdfDocument();
            var page = doc.AddPage();
            page.Size = PdfSharpCore.PageSize.A4;
            var gfx = XGraphics.FromPdfPage(page);
            var font = new XFont("Verdana", 12);
            double y = 40;
            gfx.DrawString("Current Guest List", new XFont("Verdana", 16, XFontStyle.Bold), XBrushes.Black, new XPoint(40, 24));

            foreach (var r in reservations)
            {
                var line = $"Res#{r.Id}  Room:{r.RoomId}  Guest:{r.GuestId}  {r.CheckIn:d} - {r.CheckOut:d}";
                gfx.DrawString(line, font, XBrushes.Black, new XPoint(40, y));
                y += 18;
                if (y > page.Height - 40) { page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); y = 40; }
            }

            doc.Save(outputPath);
        }

        public void ExportDailyExpectedOccupancy(DateTime date, string outputPath)
        {
            var reservations = _repo.GetReservations().Where(r => r.CheckIn < date.AddDays(1) && r.CheckOut > date).ToArray();

            using var doc = new PdfDocument();
            var page = doc.AddPage();
            page.Size = PdfSharpCore.PageSize.A4;
            var gfx = XGraphics.FromPdfPage(page);
            var font = new XFont("Verdana", 12);
            double y = 40;
            gfx.DrawString($"Daily Expected Occupancy - {date:d}", new XFont("Verdana", 16, XFontStyle.Bold), XBrushes.Black, new XPoint(40, 24));

            foreach (var r in reservations)
            {
                var line = $"Res#{r.Id}  Room:{r.RoomId}  Guest:{r.GuestId}  {r.CheckIn:d} - {r.CheckOut:d}  Status:{r.Status}";
                gfx.DrawString(line, font, XBrushes.Black, new XPoint(40, y));
                y += 18;
                if (y > page.Height - 40) { page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); y = 40; }
            }

            doc.Save(outputPath);
        }
    }
}
