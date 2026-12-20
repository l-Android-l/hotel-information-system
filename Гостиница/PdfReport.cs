using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Гостиница
{
    /// <summary>PDF-отчёт по загрузке и выручке (PdfSharp, A4 landscape).</summary>
    public static class PdfReport
    {
        public static void Write(string path, string hotelName, ReportSummary summary, List<RoomReportRow> rows)
        {
            var doc = new PdfDocument();
            doc.Info.Title = "Отчёт по загрузке и выручке";
            doc.Info.Author = hotelName;

            var titleFont = new XFont("Segoe UI", 18, XFontStyle.Bold);
            var subFont = new XFont("Segoe UI", 9, XFontStyle.Regular);
            var hFont = new XFont("Segoe UI", 9, XFontStyle.Bold);
            var cellFont = new XFont("Segoe UI", 9, XFontStyle.Regular);
            var kpiFont = new XFont("Segoe UI", 16, XFontStyle.Bold);
            var kpiLabel = new XFont("Segoe UI", 8, XFontStyle.Regular);

            XColor ink = XColor.FromArgb(28, 37, 54);
            XColor muted = XColor.FromArgb(110, 120, 135);
            XColor line = XColor.FromArgb(222, 228, 236);
            XColor headerBg = XColor.FromArgb(31, 78, 121);
            XColor stripe = XColor.FromArgb(245, 247, 250);
            XColor accent = XColor.FromArgb(45, 108, 223);

            const double margin = 36;
            int pageIndex = 0;

            // Разбиваем строки на страницы по 26 строк
            const int perPage = 26;
            var pages = new List<List<RoomReportRow>>();
            if (rows.Count == 0) pages.Add(new List<RoomReportRow>());
            for (int i = 0; i < rows.Count; i += perPage)
                pages.Add(rows.Skip(i).Take(perPage).ToList());

            foreach (var pageRows in pages)
            {
                pageIndex++;
                PdfPage page = pageIndex == 1 ? doc.AddPage() : doc.AddPage();
                page.Orientation = PdfSharp.PageOrientation.Landscape;
                page.Size = PdfSharp.PageSize.A4;
                using (XGraphics g = XGraphics.FromPdfPage(page))
                {
                    double w = page.Width.Point;
                    double h = page.Height.Point;
                    double y = margin;

                    // Шапка
                    g.DrawString(hotelName, titleFont, new XSolidBrush(ink), margin, y + 18);
                    g.DrawString("Отчёт по загрузке и выручке", subFont, new XSolidBrush(muted), margin, y + 36);
                    string right = "Период: " + summary.PeriodText;
                    g.DrawString(right, subFont, new XSolidBrush(muted), w - margin - g.MeasureString(right, subFont).Width, y + 18);
                    g.DrawLine(new XPen(line, 1), margin, y + 48, w - margin, y + 48);
                    y += 62;

                    if (pageIndex == 1)
                    {
                        // KPI-карточки
                        var kpis = new[]
                        {
                            new { Label = "Загрузка", Value = summary.LoadPercent.ToString("0.#", CultureInfo.GetCultureInfo("ru-RU")) + " %" },
                            new { Label = "Продано ночей", Value = summary.Nights.ToString() },
                            new { Label = "Выручка, ₽", Value = summary.Revenue.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) },
                            new { Label = "Средняя цена ночи, ₽", Value = summary.AvgPrice.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) }
                        };
                        double gap = 12;
                        double cardW = (w - 2 * margin - gap * (kpis.Length - 1)) / kpis.Length;
                        for (int i = 0; i < kpis.Length; i++)
                        {
                            double x = margin + i * (cardW + gap);
                            g.DrawRectangle(new XPen(line, 1), new XSolidBrush(stripe), x, y, cardW, 58);
                            g.DrawString(kpis[i].Label, kpiLabel, new XSolidBrush(muted), x + 12, y + 16);
                            g.DrawString(kpis[i].Value, kpiFont, new XSolidBrush(ink), x + 12, y + 42);
                        }
                        y += 78;
                    }

                    // Таблица
                    double[] widths = { 90, 110, 100, 110, 140, 160 };
                    string[] headers = { "Номер", "Этаж", "Брони", "Ночей", "Выручка, ₽", "Средняя цена, ₽" };
                    double tableW = widths.Sum();
                    double scale = (w - 2 * margin) / tableW;
                    for (int i = 0; i < widths.Length; i++) widths[i] *= scale;

                    double rowH = 22;
                    double x0 = margin;
                    g.DrawRectangle(new XSolidBrush(headerBg), x0, y, widths.Sum(), rowH);                    double cx = x0;
                    for (int c = 0; c < headers.Length; c++)
                    {
                        g.DrawString(headers[c], hFont, XBrushes.White, new XRect(cx + 8, y, widths[c] - 8, rowH), XStringFormats.CenterLeft);
                        cx += widths[c];
                    }
                    y += rowH;

                    int r = 0;
                    foreach (var row in pageRows)
                    {
                        if (r % 2 == 1)
                            g.DrawRectangle(new XSolidBrush(stripe), x0, y, widths.Sum(), rowH);
                        double avg = row.Nights > 0 ? (double)(row.Revenue / row.Nights) : 0;
                        string[] values =
                        {
                            row.RoomNumber, row.FloorText, row.Bookings.ToString(), row.Nights.ToString(),
                            row.Revenue.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")),
                            avg.ToString("N0", CultureInfo.GetCultureInfo("ru-RU"))
                        };
                        cx = x0;
                        for (int c = 0; c < values.Length; c++)
                        {
                            var fmt = c >= 1 ? XStringFormats.CenterLeft : XStringFormats.CenterLeft;
                            g.DrawString(values[c], cellFont, new XSolidBrush(ink), new XRect(cx + 8, y, widths[c] - 8, rowH), fmt);
                            cx += widths[c];
                        }
                        g.DrawLine(new XPen(line, 0.5), x0, y + rowH, x0 + widths.Sum(), y + rowH);
                        y += rowH;
                        r++;
                    }
                    if (pageRows.Count == 0)
                        g.DrawString("За выбранный период данных нет.", cellFont, new XSolidBrush(muted), x0 + 8, y + 18);

                    // Итог
                    y += 10;
                    string total = string.Format(CultureInfo.GetCultureInfo("ru-RU"),
                        "Итого: ночей — {0}, броней — {1}, выручка — {2:N0} ₽",
                        summary.Nights, summary.Bookings, summary.Revenue);
                    g.DrawString(total, hFont, new XSolidBrush(ink), margin, y + 10);

                    // Подвал
                    string footer = "Сформировано: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm") + "   ·   стр. " + pageIndex + " из " + pages.Count;
                    g.DrawString(footer, kpiLabel, new XSolidBrush(muted), margin, h - 22);
                }
            }

            doc.Save(path);
        }
    }
}
