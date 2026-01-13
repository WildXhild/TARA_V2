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

        private (XColor primary, XColor accent) GetBrandColors()
        {
            XColor primary = XColors.SteelBlue;
            XColor accent = XColors.DarkSlateBlue;
            try
            {
                var raw = _repo.GetAppSetting("BrandColors");
                if (string.IsNullOrEmpty(raw)) raw = _repo.GetAppSetting("BrandColor");
                if (!string.IsNullOrEmpty(raw))
                {
                    var parts = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();
                    if (parts.Length > 0)
                    {
                        var s = parts[0]; if (s.StartsWith("#")) s = s.Substring(1);
                        if (s.Length == 6) { var r = Convert.ToByte(s.Substring(0, 2), 16); var g = Convert.ToByte(s.Substring(2, 2), 16); var b = Convert.ToByte(s.Substring(4, 2), 16); primary = XColor.FromArgb(r, g, b); }
                    }
                    if (parts.Length > 1)
                    {
                        var s2 = parts[1]; if (s2.StartsWith("#")) s2 = s2.Substring(1);
                        if (s2.Length == 6) { var r2 = Convert.ToByte(s2.Substring(0, 2), 16); var g2 = Convert.ToByte(s2.Substring(2, 2), 16); var b2 = Convert.ToByte(s2.Substring(4, 2), 16); accent = XColor.FromArgb(r2, g2, b2); } else { accent = primary; }
                    }
                }
            }
            catch { }
            return (primary, accent);
        }

        private void DrawHeader(XGraphics gfx, PdfPage page)
        {
            var hotel = _repo?.GetPropertyName() ?? string.Empty;
            var contact = _repo?.GetAppSetting("Contact") ?? string.Empty;
            var titleFont = new XFont("Helvetica", 18, XFontStyle.Bold);
            var infoFont = new XFont("Helvetica", 10, XFontStyle.Regular);
            // brand color from settings (hex like #336699)
            var (primary, accent) = GetBrandColors();
            var brand = primary;
            var headerY = 28;
            var centerX = page.Width / 2;
            // draw logo centered if available
            try
            {
                var logoPath = _repo?.GetAppSetting("LogoPath");
                if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
                {
                    using var img = XImage.FromFile(logoPath);
                    var maxW = page.Width.Point * 0.4;
                    var ratio = Math.Min(1.0, maxW / img.PixelWidth);
                    var w = img.PixelWidth * ratio;
                    var h = img.PixelHeight * ratio;
                    gfx.DrawImage(img, centerX - (w / 2), 8, w, h);
                    headerY = (int)(8 + h + 6);
                }
            }
            catch { }

            // title and contact centered
            var center = new XPoint(centerX, headerY);
            gfx.DrawString(hotel, titleFont, new XSolidBrush(brand), center, XStringFormats.TopCenter);
            if (!string.IsNullOrEmpty(contact)) gfx.DrawString(contact, infoFont, XBrushes.DarkGray, new XPoint(centerX, headerY + 18), XStringFormats.TopCenter);
        }

        public void ExportCurrentGuestList(string outputPath)
        {
            var reservations = _repo.GetReservations().Where(r => r.Status == ReservationStatus.CheckedIn).ToArray();

            using var doc = new PdfDocument();
            var page = doc.AddPage();
            page.Size = PdfSharpCore.PageSize.A4;
            var gfx = XGraphics.FromPdfPage(page);
            // determine brand colors for invoice elements
            var (primaryInv, accentInv) = GetBrandColors();
            DrawHeader(gfx, page);
            var font = new XFont("Arial", 12);
            double y = 60;

            gfx.DrawString("Current Guest List", new XFont("Arial", 14, XFontStyle.Bold), XBrushes.Black, new XPoint(40, 44));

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
            var (primary, accent) = GetBrandColors();
            DrawHeader(gfx, page);
            var font = new XFont("Arial", 12);
            double y = 60;
            gfx.DrawString($"Daily Expected Occupancy - {date:d}", new XFont("Arial", 14, XFontStyle.Bold), XBrushes.Black, new XPoint(40, 44));

            foreach (var r in reservations)
            {
                var line = $"Res#{r.Id}  Room:{r.RoomId}  Guest:{r.GuestId}  {r.CheckIn:d} - {r.CheckOut:d}  Status:{r.Status}";
                gfx.DrawString(line, font, XBrushes.Black, new XPoint(40, y));
                y += 18;
                if (y > page.Height - 40) { page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); y = 40; }
            }

            doc.Save(outputPath);
        }

        public void ExportInvoiceByBookingId(string bookingId, string outputPath)
        {
            if (string.IsNullOrEmpty(bookingId)) throw new ArgumentNullException(nameof(bookingId));
            var reservations = _repo.GetReservations().Where(r => string.Equals(r.BookingId ?? string.Empty, bookingId, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (reservations.Length == 0) throw new InvalidOperationException("No reservations found for booking.");

            var guest = _repo.GetGuest(reservations[0].GuestId);
            // Pricing config: breakfast price per night (app setting) - default 0
            decimal breakfastPrice = 0m;
            try { var bp = _repo.GetAppSetting("BreakfastPrice"); if (!string.IsNullOrEmpty(bp) && decimal.TryParse(bp, out var bpv)) breakfastPrice = bpv; } catch { }

            using var doc = new PdfDocument();
            var page = doc.AddPage();
            page.Size = PdfSharpCore.PageSize.A4;
            var gfx = XGraphics.FromPdfPage(page);
            var (primary, accent) = GetBrandColors();
            DrawHeader(gfx, page);
            var font = new XFont("Helvetica", 10);
            var titleFont = new XFont("Helvetica", 16, XFontStyle.Bold);
            double y = 60;

            gfx.DrawString($"INVOICE", titleFont, XBrushes.Black, new XPoint(40, 44));
            gfx.DrawString($"Booking: {bookingId}", font, XBrushes.DarkGray, new XPoint(40, y));
            gfx.DrawString($"Guest: {guest?.FullName ?? string.Empty}", font, XBrushes.DarkGray, new XPoint(320, y));
            y += 18;
            gfx.DrawString($"Check-in: {reservations.Min(r=>r.CheckIn):d}", font, XBrushes.Black, new XPoint(40, y));
            gfx.DrawString($"Check-out: {reservations.Max(r=>r.CheckOut):d}", font, XBrushes.Black, new XPoint(320, y));
            y += 20;

            // Table header with band
            var colX = new[] { 40.0, 160.0, 260.0, 340.0, 420.0, 500.0 };
            var headerRect = new XRect(36, y - 4, page.Width.Point - 72, 18);
            var headerBrush = XBrushes.LightGray;
            try { headerBrush = new XSolidBrush(XColor.FromArgb(220, primary.R, primary.G, primary.B)); } catch { headerBrush = XBrushes.LightGray; }
            gfx.DrawRectangle(headerBrush, headerRect);
            gfx.DrawString("Room", font, XBrushes.Black, new XPoint(colX[0], y));
            gfx.DrawString("Category", font, XBrushes.Black, new XPoint(colX[1], y));
            gfx.DrawString("Nights", font, XBrushes.Black, new XPoint(colX[2], y));
            gfx.DrawString("Rate/Night", font, XBrushes.Black, new XPoint(colX[3], y));
            gfx.DrawString("Breakfast", font, XBrushes.Black, new XPoint(colX[4], y));
            gfx.DrawString("Line Total", font, XBrushes.Black, new XPoint(colX[5], y));
            y += 18;

            decimal subTotal = 0m;
            decimal totalBreakfast = 0m;
            decimal totalDiscount = 0m;
            decimal totalReceived = 0m;

            foreach (var r in reservations)
            {
                var room = _repo.GetRoomById(r.RoomId);
                var cat = room == null ? null : _repo.GetRoomCategory(room.CategoryId);
                var nights = Math.Max(1, (int)(r.CheckOut.Date - r.CheckIn.Date).TotalDays);
                var rate = cat?.Price ?? 0m;
                var lineBase = rate * nights;
                var breakfastLine = r.BreakfastInclusive ? (breakfastPrice * nights) : 0m;
                var discountAmt = (r.DiscountValue > 0m) ? Math.Round(lineBase * (r.DiscountValue / 100m), 2) : 0m;
                var lineTotal = lineBase + breakfastLine - discountAmt;

                // write row
                gfx.DrawString(room?.Number ?? r.RoomId.ToString(), font, XBrushes.Black, new XPoint(colX[0], y));
                gfx.DrawString(cat?.Description ?? string.Empty, font, XBrushes.Black, new XPoint(colX[1], y));
                gfx.DrawString(nights.ToString(), font, XBrushes.Black, new XPoint(colX[2], y));
                gfx.DrawString(rate.ToString("C"), font, XBrushes.Black, new XPoint(colX[3], y));
                gfx.DrawString(breakfastLine > 0 ? breakfastLine.ToString("C") : "-", font, XBrushes.Black, new XPoint(colX[4], y));
                // right-align line total
                var lt = lineTotal.ToString("C");
                var ltSize = gfx.MeasureString(lt, font);
                gfx.DrawString(lt, font, XBrushes.Black, new XPoint(colX[5] - ltSize.Width, y));
                y += 16;

                subTotal += lineBase;
                totalBreakfast += breakfastLine;
                totalDiscount += discountAmt;
                totalReceived += _repo.GetAdvancePaymentTotal(r.Id);

                if (y > page.Height - 120) { page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); DrawHeader(gfx, page); y = 60; }
            }

            // totals block - right aligned labels and values
            y += 8;
            var rightX = colX[5];
            void DrawRightLabelValue(string label, string value)
            {
                var vSize = gfx.MeasureString(value, font);
                gfx.DrawString(label, font, XBrushes.DarkGray, new XPoint(rightX - 140, y));
                gfx.DrawString(value, font, XBrushes.Black, new XPoint(rightX - vSize.Width, y));
                y += 14;
            }

            DrawRightLabelValue("Subtotal:", subTotal.ToString("C"));
            DrawRightLabelValue("Breakfasts:", totalBreakfast.ToString("C"));
            DrawRightLabelValue("Discounts:", (-totalDiscount).ToString("C"));

            var totalPrice = subTotal + totalBreakfast - totalDiscount;
            DrawRightLabelValue("Total Price:", totalPrice.ToString("C"));
            DrawRightLabelValue("Total Received:", totalReceived.ToString("C"));

            var amountDue = totalPrice - totalReceived;
            // Amount Due block - brand background with white text
            var amtRect = new XRect(rightX - 160, y - 4, 160, 20);
            var amtBrush = XBrushes.Black;
            try { amtBrush = new XSolidBrush(XColor.FromArgb(255, accent.R, accent.G, accent.B)); } catch { amtBrush = XBrushes.Black; }
            gfx.DrawRectangle(amtBrush, amtRect);
            var amtFont = new XFont("Helvetica", 12, XFontStyle.Bold);
            var amtSize = gfx.MeasureString(amountDue.ToString("C"), amtFont);
            gfx.DrawString("Amount Due:", amtFont, XBrushes.White, new XPoint(rightX - 140, y));
            gfx.DrawString(amountDue.ToString("C"), amtFont, XBrushes.White, new XPoint(rightX - amtSize.Width, y));

            doc.Save(outputPath);
        }
    }
}
