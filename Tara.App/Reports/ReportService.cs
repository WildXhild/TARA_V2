using PdfSharpCore.Drawing;
using System.IO;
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

        private void DrawFooter(XGraphics gfx, PdfPage page)
        {
            try
            {
                // top-line (single line directly above footer) and main footer text
                var footerTop = _repo.GetAppSetting("InvoiceFooterTop") ?? "Payments on accommodation are non-refundable";
                var footerText = _repo.GetAppSetting("InvoiceFooterText")
                                 ?? _repo.GetAppSetting("InvoiceFooter")
                                 ?? _repo.GetAppSetting("FooterText")
                                 ?? _repo.GetAppSetting("Footer")
                                 ?? _repo.GetAppSetting("Contact")
                                 ?? ( _repo.GetPropertyName() is string pn && !string.IsNullOrEmpty(pn) ? $"Thank you for choosing {pn}. We look forward to welcoming you and making your stay memorable" : "Thank you for choosing [put Hotel Name here]. We look forward to welcoming you and making your stay memorable");
                var ffont = new XFont("Helvetica", 9, XFontStyle.Regular);
                // position footer elements anchored to page bottom
                var footerBaseY = page.Height.Point - 36; // baseline above page bottom
                // draw the single top line directly above the separator
                if (!string.IsNullOrEmpty(footerTop))
                {
                    gfx.DrawString(footerTop, ffont, XBrushes.DarkGray, new XRect(36, footerBaseY - 28, page.Width.Point - 72, 16), XStringFormats.Center);
                }
                // separator line sits just below the top line
                gfx.DrawLine(XPens.Gray, 36, footerBaseY - 10, page.Width.Point - 36, footerBaseY - 10);
                // main footer text sits below the separator
                if (!string.IsNullOrEmpty(footerText))
                {
                    gfx.DrawString(footerText, ffont, XBrushes.Gray, new XRect(36, footerBaseY - 4, page.Width.Point - 72, 36), XStringFormats.Center);
                }
            }
            catch { }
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
            // preferred currency from admin settings
            string prefCur = string.Empty;
            try { prefCur = _repo.GetAppSetting("PreferredCurrency") ?? string.Empty; } catch { prefCur = string.Empty; }
            // Pricing config: breakfast price per night (app setting) - default 0
            decimal breakfastPrice = 0m;
            try { var bp = _repo.GetAppSetting("BreakfastPrice"); if (!string.IsNullOrEmpty(bp) && decimal.TryParse(bp, out var bpv)) breakfastPrice = bpv; } catch { }

            using var doc = new PdfDocument();
            var page = doc.AddPage();
            page.Size = PdfSharpCore.PageSize.A4;
            var gfx = XGraphics.FromPdfPage(page);
            var (primary, accent) = GetBrandColors();
            // fallback orange for accent if not set
            var accentColor = accent.IsEmpty ? XColors.SkyBlue : accent;

            // draw centered translucent logo as background if present
            try
            {
                var logoPath = _repo?.GetAppSetting("LogoPath");
                if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
                {
                    using var img = XImage.FromFile(logoPath);
                    var maxW = page.Width.Point * 0.5;
                    var ratio = Math.Min(1.0, maxW / img.PixelWidth);
                    var w = img.PixelWidth * ratio;
                    var h = img.PixelHeight * ratio;
                    var cx = (page.Width.Point - w) / 2.0;
                    var cy = (page.Height.Point - h) / 2.0; // center vertically as well
                    gfx.DrawImage(img, cx, cy, w, h);
                    // overlay a subtle white tint to reduce contrast
                    try { gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(200, 255, 255, 255)), new XRect(0, cy + (h * 0.0), page.Width.Point, h)); } catch { }
                }
            }
            catch { }

            var font = new XFont("Helvetica", 11);
            var titleFont = new XFont("Helvetica", 22, XFontStyle.Bold);
            var guestFont = new XFont("Helvetica", 16, XFontStyle.Bold);

            // Header layout coordinates
            double headerTop = 36;
            double leftX = 40;
            double pageRight = page.Width.Point;

            // First row: left = hotel name + contact, right = small logo
            var isPaid = false; // we don't compute payment state here; caller can choose

            // Use admin-configured contact fields: Address, Phones, Email, Website
            var contactLines = new System.Collections.Generic.List<string>();
            var addr = _repo?.GetAppSetting("Address") ?? string.Empty;
            var phones = _repo?.GetAppSetting("Phones") ?? string.Empty;
            var email = _repo?.GetAppSetting("Email") ?? string.Empty;
            var website = _repo?.GetAppSetting("Website") ?? string.Empty;
            if (!string.IsNullOrEmpty(addr)) contactLines.Add(addr);
            if (!string.IsNullOrEmpty(phones)) contactLines.Add(phones);
            if (!string.IsNullOrEmpty(email)) contactLines.Add(email);
            if (!string.IsNullOrEmpty(website)) contactLines.Add(website);

            // Probe small logo to determine available vertical span for left block
            double smallLogoW = 0, smallLogoH = 0;
            var logoPathSmall = _repo!.GetAppSetting("LogoPath");
            if (!string.IsNullOrEmpty(logoPathSmall) && File.Exists(logoPathSmall))
            {
                try
                {
                    using var imgProbe = XImage.FromFile(logoPathSmall);
                    var maxW2 = 120.0; // points
                    var ratio2 = Math.Min(1.0, maxW2 / imgProbe.PixelWidth);
                    smallLogoW = imgProbe.PixelWidth * ratio2;
                    smallLogoH = imgProbe.PixelHeight * ratio2;
                }
                catch { smallLogoW = smallLogoH = 0; }
            }

            // Build left block lines: INVOICE, hotel name, contact lines
            var hotelName = _repo.GetPropertyName() ?? string.Empty;
            var leftLines = new System.Collections.Generic.List<(string text, XFont f)>();
            leftLines.Add((isPaid ? "RECEIPT" : "INVOICE", titleFont));
            leftLines.Add((hotelName, new XFont("Helvetica", 12, XFontStyle.Bold)));
            foreach (var cl in contactLines) leftLines.Add((cl, font));

            double logoSpan = smallLogoH > 0 ? smallLogoH : 60;
            int n = leftLines.Count;

            // Measure total text height for the left block so we can distribute gaps
            double totalTextHeight = 0;
            var lineHeights = new double[n];
            for (int i = 0; i < n; i++)
            {
                var measured = gfx.MeasureString(leftLines[i].text ?? string.Empty, leftLines[i].f ?? font);
                lineHeights[i] = measured.Height;
                totalTextHeight += measured.Height;
            }

            double availableGapSpace = Math.Max(0, logoSpan - totalTextHeight);
            double gap = (n > 1) ? availableGapSpace / (n - 1) : 0;

            // Draw left block so its top aligns with logo top and its bottom aligns with logo bottom
            double curY = headerTop;
            for (int i = 0; i < n; i++)
            {
                var item = leftLines[i];
                var brush = i == 0 ? XBrushes.Black : XBrushes.DarkGray;
                gfx.DrawString(item.text, item.f, brush, new XPoint(leftX, curY), XStringFormats.TopLeft);
                curY += lineHeights[i] + gap;
            }

            // Draw the small logo top-right (if available)
            if (!string.IsNullOrEmpty(logoPathSmall) && File.Exists(logoPathSmall))
            {
                try
                {
                    using var img2 = XImage.FromFile(logoPathSmall);
                    var ratio2 = smallLogoW / img2.PixelWidth;
                    var w2 = img2.PixelWidth * ratio2;
                    var h2 = img2.PixelHeight * ratio2;
                    var rx = pageRight - 36 - w2;
                    var ry = headerTop;
                    gfx.DrawImage(img2, rx, ry, w2, h2);
                }
                catch { }
            }

            // compute header height from logo span
            double headerHeight = Math.Max(60, logoSpan + 8);

            // Second row: guest details left; check-in/check-out right
            // increase gap between row1 and row2 to ~3x the previous small gap (~12 points)
            var gapBetweenRows = 36; // points (tripled per request)
            var secondRowTop = headerTop + headerHeight + gapBetweenRows;
            gfx.DrawString(guest?.FullName ?? string.Empty, guestFont, XBrushes.Black, new XPoint(leftX, secondRowTop));
            gfx.DrawString($"Phone: {guest?.Phone ?? string.Empty}", font, XBrushes.DarkGray, new XPoint(leftX, secondRowTop + 18));

            // right-aligned check-in/check-out with date+time (align fully to right margin)
            var rightMargin = 36.0;
            var invRightX = pageRight - rightMargin; // we'll measure text width and offset to fully right-align
            try
            {
                var ci = reservations.Min(r => r.CheckIn);
                var co = reservations.Max(r => r.CheckOut);
                var ciText = $"Check-in: {ci:g}";
                var coText = $"Check-out: {co:g}";
                var ciW = gfx.MeasureString(ciText, font).Width;
                var coW = gfx.MeasureString(coText, font).Width;
                gfx.DrawString(ciText, font, XBrushes.DarkGray, new XPoint(invRightX - ciW, secondRowTop));
                gfx.DrawString(coText, font, XBrushes.DarkGray, new XPoint(invRightX - coW, secondRowTop + 18));
                // Transaction Log: show most recent city ledger transaction and username for this booking
                try
                {
                    var latest = reservations
                        .SelectMany(r => _repo.GetCityLedgerEntries(r.Id))
                        .OrderByDescending(e => e.TransactionDate)
                        .FirstOrDefault();
                    if (latest != null)
                    {
                        var txText = $"Transaction Log: {latest.TransactionDate:g} by {latest.Username}";
                        var txW = gfx.MeasureString(txText, font).Width;
                        gfx.DrawString(txText, font, XBrushes.DarkGray, new XPoint(invRightX - txW, secondRowTop + 36));
                    }
                }
                catch { }
            }
            catch { }

            // table start Y (add extra gap between row2 and table)
            var y = secondRowTop + 72;

            // Build grouped rows by (CategoryId, CheckIn.Date, CheckOut.Date)
            var groups = reservations
                .Select(r => new { Res = r, Room = _repo.GetRoomById(r.RoomId), Category = _repo.GetRoomById(r.RoomId) is var rr && rr != null ? _repo.GetRoomCategory(rr.CategoryId) : null })
                .GroupBy(x => new { CatId = x.Room?.CategoryId ?? 0, CheckIn = x.Res.CheckIn.Date, CheckOut = x.Res.CheckOut.Date })
                .Select(g => new { CategoryId = g.Key.CatId, CheckIn = g.Key.CheckIn, CheckOut = g.Key.CheckOut, Rooms = g.Select(x => new { x.Res, x.Room, x.Category }).ToArray() })
                .OrderBy(g => g.CheckIn).ThenBy(g => g.CheckOut).ThenBy(g => g.CategoryId)
                .ToArray();

            // table columns per spec (tight date column) - adjusted spacing
            var colDateX = 40.0; // left-aligned date column (no internal centering)
            var colDescX = 110.0; // description starts after date
            // Keep amount firmly at the right margin and give space for Rate
            var colAmtX = page.Width.Point - 40.0;
            // fixed widths for last two columns to avoid wrapping
            var amountWidth = 80.0;
            var rateWidth = 80.0;
            // compute rate column X so header and rows align
            var colRateX = colAmtX - amountWidth - rateWidth;
            var colNightsX = colRateX - 60.0;
            var colQtyX = colNightsX - 50.0;

            // orange header band
            var headBandBrush = new XSolidBrush(XColor.FromArgb(230, accentColor.R, accentColor.G, accentColor.B));
            var headerRect = new XRect(36, y - 6, page.Width.Point - 72, 26);
            gfx.DrawRectangle(headBandBrush, headerRect);
            // header column widths
            var dateWidth = colDescX - colDateX;
            var descWidth = colQtyX - colDescX;
            var qtyWidth = colNightsX - colQtyX;
            var nightsWidth = colRateX - colNightsX;
            // use the fixed widths defined above for last two columns
            var rateRectX = colRateX;
            var amountRectX = colAmtX - amountWidth;

            // Date header: left-aligned inside its column (no extra margins)
            gfx.DrawString("Dates", font, XBrushes.White, new XRect(colDateX - 6, y - 2, dateWidth, 30), XStringFormats.TopLeft);
            gfx.DrawString("Description", font, XBrushes.White, new XRect(colDescX - 6, y - 2, descWidth, 30), XStringFormats.Center);
            gfx.DrawString("Qty", font, XBrushes.White, new XRect(colQtyX - 6, y - 2, qtyWidth, 30), XStringFormats.Center);
            gfx.DrawString("Nights", font, XBrushes.White, new XRect(colNightsX - 6, y - 2, nightsWidth, 30), XStringFormats.Center);
            gfx.DrawString("Rate", font, XBrushes.White, new XRect(rateRectX, y - 2, rateWidth, 30), XStringFormats.Center);
            gfx.DrawString("Amount", font, XBrushes.White, new XRect(amountRectX, y - 2, amountWidth, 30), XStringFormats.TopRight);
            y += 36; // increase gap between header band and first row

            decimal subTotal = 0m;
            decimal totalDiscount = 0m;
            decimal totalReceived = 0m;

            double footerHeight = 50; // space reserved for footer
            double totalsBlockHeight = 120; // estimated totals area height
            double bottomReserve = footerHeight + totalsBlockHeight + 20; // make room for totals block and amount due + footer

            foreach (var g in groups)
            {
                var roomNumbers = g.Rooms
                    .Select(r => r.Room?.Number ?? (_repo.GetRoomById(r.Res.RoomId)?.Number ?? string.Empty))
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToArray();
                var qty = roomNumbers.Length;
                var nights = Math.Max(1, (int)(g.CheckOut.Date - g.CheckIn.Date).TotalDays);

                decimal lineBase = 0m; // sum of base rates * nights (pre-discount)
                decimal lineBreakfast = 0m;
                decimal lineDiscount = 0m;
                foreach (var item in g.Rooms)
                {
                    var r = item.Res;
                    var baseRate = r.BaseRate;
                    var appliedRate = r.FinalRate > 0m ? r.FinalRate : r.BaseRate;
                    var baseAmount = baseRate * nights;
                    var bf = r.BreakfastInclusive ? (breakfastPrice * nights) : 0m;

                    decimal disc = 0m;
                    try
                    {
                        var appliedAmount = appliedRate * nights;
                        // discount is the difference between base amount and applied amount (covers percent, flat, rack)
                        disc = Math.Round(baseAmount - appliedAmount, 2);
                        if (disc < 0m) disc = 0m;
                    }
                    catch { disc = 0m; }

                    lineBase += baseAmount;
                    lineBreakfast += bf;
                    lineDiscount += disc;
                    totalReceived += _repo.GetAdvancePaymentTotal(r.Id);
                }
                var lineTotal = lineBase + lineBreakfast - lineDiscount;

                // Dates column: two lines
                var dateStr1 = g.CheckIn.ToString("dd/MM") + " -";
                var dateStr2 = g.CheckOut.ToString("dd/MM");
                // draw date lines so they vertically align with header band
                gfx.DrawString(dateStr1, font, XBrushes.Black, new XPoint(colDateX, y - 4));
                gfx.DrawString(dateStr2, font, XBrushes.Black, new XPoint(colDateX, y + 8));

                // Description and rooms: derive Room Category Description from reservation rows
                var catDesc = string.Empty;
                try
                {
                    var catNames = g.Rooms
                        .Select(rm => rm.Category != null ? (!string.IsNullOrEmpty(rm.Category.Description) ? rm.Category.Description : (string.IsNullOrEmpty(rm.Category.Code) ? string.Empty : rm.Category.Code)) : string.Empty)
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct()
                        .ToArray();
                    if (catNames.Length == 1)
                    {
                        catDesc = catNames[0];
                    }
                    else if (catNames.Length > 1)
                    {
                        // join multiple category names with slash
                        catDesc = string.Join(" / ", catNames);
                    }
                    else
                    {
                        // fallback to repository lookup for the first room
                        var firstRoom = g.Rooms.FirstOrDefault()?.Room ?? _repo.GetRoomById(g.Rooms.FirstOrDefault()?.Res.RoomId ?? 0);
                        if (firstRoom != null)
                        {
                            var cat = _repo.GetRoomCategory(firstRoom.CategoryId);
                            if (cat != null) catDesc = !string.IsNullOrEmpty(cat.Description) ? cat.Description : (!string.IsNullOrEmpty(cat.Code) ? cat.Code : string.Empty);
                        }
                    }
                }
                catch { }
                var desc = (string.IsNullOrEmpty(catDesc) ? "Room" : catDesc) + (roomNumbers.Length > 0 ? " (" + string.Join(", ", roomNumbers) + ")" : string.Empty);
                gfx.DrawString(desc, font, XBrushes.Black, new XRect(colDescX - 6, y - 4, descWidth, 30), XStringFormats.TopLeft);

                // Qty, Nights, Rate, Amount
                gfx.DrawString(qty.ToString(), font, XBrushes.Black, new XRect(colQtyX - 6, y - 4, qtyWidth, 30), XStringFormats.Center);
                gfx.DrawString(nights.ToString(), font, XBrushes.Black, new XRect(colNightsX - 6, y - 4, nightsWidth, 30), XStringFormats.Center);
                try
                {
                    decimal ratePerNightDecimal = 0m;
                    var firstRes = g.Rooms.FirstOrDefault()?.Res;
                    if (firstRes != null) ratePerNightDecimal = firstRes.FinalRate > 0m ? firstRes.FinalRate : firstRes.BaseRate;
                    gfx.DrawString(Tara.App.Services.CurrencyService.Format(ratePerNightDecimal, prefCur), font, XBrushes.Black, new XRect(colRateX, y - 4, rateWidth, 30), XStringFormats.Center);
                }
                catch
                {
                    gfx.DrawString((g.Rooms.FirstOrDefault()?.Res.BaseRate ?? 0m).ToString("N2"), font, XBrushes.Black, new XPoint(colRateX, y));
                }
                var amountText = Tara.App.Services.CurrencyService.Format(lineTotal, prefCur);
                // right-align amount inside the fixed amount column
                gfx.DrawString(amountText, font, XBrushes.Black, new XRect(amountRectX, y - 4, amountWidth, 30), XStringFormats.TopRight);

                y += 36; // slightly larger row spacing to avoid overlap with header

                subTotal += lineBase;
                totalDiscount += lineDiscount;

                if (y > page.Height.Point - bottomReserve)
                {
                    // draw footer for the page we're finishing
                    DrawFooter(gfx, page);
                    // start a fresh page
                    page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); DrawHeader(gfx, page); y = 60;
                    // redraw header band
                    var headerRect2 = new XRect(36, y - 4, page.Width.Point - 72, 20);
                    gfx.DrawRectangle(headBandBrush, headerRect2);
                    // recompute fixed widths for paginated header
                    var amountWidth_p = 80.0;
                    var rateWidth_p = 80.0;
                    var rateRectX_p = colAmtX - amountWidth_p - rateWidth_p;
                    var amountRectX_p = colAmtX - amountWidth_p;
                    gfx.DrawString("Dates", font, XBrushes.White, new XRect(colDateX - 6, y - 4, dateWidth, 20), XStringFormats.TopLeft);
                    gfx.DrawString("Description", font, XBrushes.White, new XRect(colDescX - 6, y - 4, descWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Qty", font, XBrushes.White, new XRect(colQtyX - 6, y - 4, qtyWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Nights", font, XBrushes.White, new XRect(colNightsX - 6, y - 4, nightsWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Rate", font, XBrushes.White, new XRect(rateRectX_p, y - 4, rateWidth_p, 20), XStringFormats.Center);
                    gfx.DrawString("Amount", font, XBrushes.White, new XRect(amountRectX_p, y - 4, amountWidth_p, 20), XStringFormats.TopRight);
                    y += 24;
                }
            }

            // discount block under final room row: render as large left-aligned 3-line block ("@", "5%", "Discount")
            if (totalDiscount != 0m)
            {
                // pick a representative discount value/type from reservations (first non-zero)
                string repDiscType = string.Empty;
                decimal repDiscValue = 0m;
                foreach (var rr in reservations)
                {
                    if (rr.DiscountValue > 0m) { repDiscValue = rr.DiscountValue; repDiscType = rr.DiscountType ?? string.Empty; break; }
                }

                // ensure space for totals; if not enough, push to next page
                if (y + totalsBlockHeight + footerHeight > page.Height.Point)
                {
                    DrawFooter(gfx, page);
                    page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); DrawHeader(gfx, page);
                    // redraw header band
                    var headerRect3 = new XRect(36, 60 - 4, page.Width.Point - 72, 20);
                    gfx.DrawRectangle(headBandBrush, headerRect3);
                    var amountWidth_3 = 80.0;
                    var rateWidth_3 = 80.0;
                    var rateRectX_3 = colAmtX - amountWidth_3 - rateWidth_3;
                    var amountRectX_3 = colAmtX - amountWidth_3;
                    gfx.DrawString("Dates", font, XBrushes.White, new XRect(colDateX - 6, 60 - 4, dateWidth, 20), XStringFormats.TopLeft);
                    gfx.DrawString("Description", font, XBrushes.White, new XRect(colDescX - 6, 60 - 4, descWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Qty", font, XBrushes.White, new XRect(colQtyX - 6, 60 - 4, qtyWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Nights", font, XBrushes.White, new XRect(colNightsX - 6, 60 - 4, nightsWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Rate", font, XBrushes.White, new XRect(rateRectX_3, 60 - 4, rateWidth_3, 20), XStringFormats.Center);
                    gfx.DrawString("Amount", font, XBrushes.White, new XRect(amountRectX_3, 60 - 4, amountWidth_3, 20), XStringFormats.TopRight);
                    y = 60 + 24;
                }

                var discFont = new XFont("Helvetica", 18, XFontStyle.Bold);
                var smallGap = 4; // small gap between lines
                gfx.DrawString("@", discFont, XBrushes.DarkGray, new XPoint(colDescX, y));
                y += gfx.MeasureString("@", discFont).Height + smallGap;
                if (string.Equals(repDiscType, "Flat rate", StringComparison.OrdinalIgnoreCase))
                {
                    // show flat amount
                    gfx.DrawString(Tara.App.Services.CurrencyService.Format(repDiscValue, prefCur), discFont, XBrushes.Black, new XPoint(colDescX, y));
                    y += gfx.MeasureString(Tara.App.Services.CurrencyService.Format(repDiscValue, prefCur), discFont).Height + smallGap;
                }
                else
                {
                    // percent
                    gfx.DrawString($"{repDiscValue}%", discFont, XBrushes.Black, new XPoint(colDescX, y));
                    y += gfx.MeasureString($"{repDiscValue}%", discFont).Height + smallGap;
                }
                gfx.DrawString("Discount", discFont, XBrushes.Black, new XPoint(colDescX, y));
                y += gfx.MeasureString("Discount", discFont).Height + 6;
            }

            // ensure totals fit on current page; if not, push to new page
            if (y + totalsBlockHeight + footerHeight > page.Height.Point)
            {
                DrawFooter(gfx, page);
                page = doc.AddPage(); gfx = XGraphics.FromPdfPage(page); DrawHeader(gfx, page);
                    // redraw header band
                    var headerRect4 = new XRect(36, 60 - 4, page.Width.Point - 72, 20);
                    gfx.DrawRectangle(headBandBrush, headerRect4);
                    var amountWidth_4 = 80.0;
                    var rateWidth_4 = 80.0;
                    var rateRectX_4 = colAmtX - amountWidth_4 - rateWidth_4;
                    var amountRectX_4 = colAmtX - amountWidth_4;
                    gfx.DrawString("Dates", font, XBrushes.White, new XRect(colDateX - 6, 60 - 4, dateWidth, 20), XStringFormats.TopLeft);
                    gfx.DrawString("Description", font, XBrushes.White, new XRect(colDescX - 6, 60 - 4, descWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Qty", font, XBrushes.White, new XRect(colQtyX - 6, 60 - 4, qtyWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Nights", font, XBrushes.White, new XRect(colNightsX - 6, 60 - 4, nightsWidth, 20), XStringFormats.Center);
                    gfx.DrawString("Rate", font, XBrushes.White, new XRect(rateRectX_4, 60 - 4, rateWidth_4, 20), XStringFormats.Center);
                    gfx.DrawString("Amount", font, XBrushes.White, new XRect(amountRectX_4, 60 - 4, amountWidth_4, 20), XStringFormats.TopRight);
                y = 60 + 24;
            }

            // Totals block anchored to bottom (36pt above footer)
            double totalsBottom = page.Height.Point - footerHeight - 36; // 36pt space from footer
            double totalsTop = totalsBottom - totalsBlockHeight;
            void DrawTotalsLine(double yy, string label, string value)
            {
                gfx.DrawString(label, font, XBrushes.DarkGray, new XPoint(colRateX - 40, yy));
                gfx.DrawString(value, font, XBrushes.Black, new XPoint(colAmtX - gfx.MeasureString(value, font).Width, yy));
            }

            // Show only Total, Payment Received, and Amount Due
            var totalPrice = subTotal - totalDiscount;
            DrawTotalsLine(totalsTop, "Total:", Tara.App.Services.CurrencyService.Format(totalPrice, prefCur));
            DrawTotalsLine(totalsTop + 20, "Payment Received:", Tara.App.Services.CurrencyService.Format(totalReceived, prefCur));

            var amountDue = totalPrice - totalReceived;
            var amtRect = new XRect(colAmtX - 160, totalsTop + 44, 160, 26);
            var amtBrush = new XSolidBrush(XColor.FromArgb(255, accentColor.R, accentColor.G, accentColor.B));
            gfx.DrawRectangle(amtBrush, amtRect);
            var amtFont = new XFont("Helvetica", 12, XFontStyle.Bold);
            var amountDueText = Tara.App.Services.CurrencyService.Format(amountDue, prefCur);
                gfx.DrawString("Payment Due:", amtFont, XBrushes.White, new XPoint(colAmtX - 140, totalsTop + 48));
                gfx.DrawString(amountDueText, amtFont, XBrushes.White, new XPoint(colAmtX - gfx.MeasureString(amountDueText, amtFont).Width, totalsTop + 48));

            // final footer on the page
            DrawFooter(gfx, page);

            doc.Save(outputPath);
        }
    }
}
