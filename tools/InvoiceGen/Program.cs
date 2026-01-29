using System;
using System.IO;
using System.Linq;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using Tara.App.Data;
using Tara.App.Repositories;
using Tara.App.Reports;
using Tara.App.Models;

class Program
{
    static void Main(string[] args)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tara");
            Directory.CreateDirectory(folder);
            var dbPath = Path.Combine(folder, "tara.db");
            Console.WriteLine($"DB path: {dbPath}");

            MigrationService.EnsureDatabase(dbPath);
            Console.WriteLine("Migration ensure complete");
            var repo = new SqliteRepository(dbPath);

            var reservations = repo.GetReservations().ToArray();
            Console.WriteLine($"Found reservations: {reservations.Length}");
            string bookingId;
            if (reservations.Length == 0)
            {
                // create sample guest and reservation
                var g = new Guest { FullName = "Invoice Sample Guest", Phone = "000" };
                var gid = repo.CreateGuest(g);
                var room = repo.GetRooms().FirstOrDefault();
                if (room == null)
                {
                    var catId = repo.AddRoomCategory("SMP", "Sample", 100m);
                    repo.AddRoomsToCategory(catId, new[] { "999" });
                    room = repo.GetRoomsByCategory(catId).FirstOrDefault();
                }
                bookingId = Guid.NewGuid().ToString("N");
                var r = new Reservation
                {
                    BookingId = bookingId,
                    RoomId = room.Id,
                    GuestId = gid,
                    CheckIn = DateTime.Today,
                    CheckOut = DateTime.Today.AddDays(2),
                    Status = ReservationStatus.Booked,
                    BaseRate = repo.GetRoomCategory(room.CategoryId)?.Price ?? 0m,
                    FinalRate = repo.GetRoomCategory(room.CategoryId)?.Price ?? 0m
                };
                repo.CreateReservation(r);
            }
            else
            {
                bookingId = reservations[0].BookingId ?? reservations[0].Id.ToString();
            }

            Console.WriteLine($"Using bookingId: {bookingId}");
            var svc = new ReportService(repo);
            var outPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"Invoice_{bookingId}.pdf");
            Console.WriteLine($"Exporting invoice to: {outPath}");
            svc.ExportInvoiceByBookingId(bookingId, outPath);
            Console.WriteLine($"Invoice exported to: {outPath}");

            // if requested, create a grid-overlay PDF to help pick exact X/Y
            if (args != null && args.Length > 0 && args.Contains("--grid"))
            {
                var gridOut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"Invoice_{bookingId}_grid.pdf");
                CreateGridOverlay(outPath, gridOut);
                Console.WriteLine($"Grid overlay exported to: {gridOut}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex}");
        }
    }

    static void CreateGridOverlay(string inputPdf, string outputPdf)
    {
        try
        {
            if (!File.Exists(inputPdf)) throw new FileNotFoundException("Input PDF not found", inputPdf);
            using var doc = PdfSharpCore.Pdf.IO.PdfReader.Open(inputPdf, PdfSharpCore.Pdf.IO.PdfDocumentOpenMode.Modify);
            for (int i = 0; i < doc.PageCount; i++)
            {
                var page = doc.Pages[i];
                var gfx = XGraphics.FromPdfPage(page);
                var w = page.Width.Point;
                var h = page.Height.Point;
                var pen = new XPen(XColors.LightGray, 0.25);
                var font = new XFont("Helvetica", 6);
                // draw vertical grid every 36 points (0.5 inch)
                for (double x = 36; x < w - 36; x += 36)
                {
                    gfx.DrawLine(pen, x, 36, x, h - 36);
                    gfx.DrawString(((int)x).ToString(), font, XBrushes.Gray, new XPoint(x + 2, 30));
                }
                // draw horizontal grid every 36 points
                for (double y = 36; y < h - 36; y += 36)
                {
                    gfx.DrawLine(pen, 36, y, w - 36, y);
                    gfx.DrawString(((int)y).ToString(), font, XBrushes.Gray, new XPoint(6, y + 2));
                }
                // draw page bounds
                gfx.DrawRectangle(new XPen(XColors.DarkGray, 0.5), 36, 36, w - 72, h - 72);
            }
            doc.Save(outputPdf);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Grid overlay error: {ex}");
        }
    }
}
