using System;
using System.Collections.Generic;
using System.Linq;

namespace Гостиница
{
    public class RoomReportRow
    {
        public int RoomId { get; set; }
        public string RoomNumber { get; set; }
        public int Floor { get; set; }
        public int Bookings { get; set; }
        public int Nights { get; set; }
        public decimal Revenue { get; set; }
        public string FloorText { get { return Floor + " этаж"; } }
    }

    public class ReportSummary
    {
        public int Rooms { get; set; }
        public int Nights { get; set; }
        public int Bookings { get; set; }
        public decimal Revenue { get; set; }
        public decimal AvgPrice { get; set; }
        public double LoadPercent { get; set; }
        public string PeriodText { get; set; }
    }

    /// <summary>Отчёты и настройки отеля.</summary>
    public static class HotelReports
    {
        public static List<RoomReportRow> GetRoomReport(ТестEntities db, DateTime from, DateTime to)
        {
            const string sql = @"
WITH p AS (SELECT @p0 AS d1, DATEADD(day, 1, @p1) AS d2)
SELECT r.Id AS RoomId, r.RoomNumber, r.Floor,
       COUNT(DISTINCT b.Id) AS Bookings,
       ISNULL(SUM(DATEDIFF(day,
           CASE WHEN b.CheckInDate < p.d1 THEN p.d1 ELSE b.CheckInDate END,
           CASE WHEN b.CheckOutDate > p.d2 THEN p.d2 ELSE b.CheckOutDate END)), 0) AS Nights,
       ISNULL(SUM(DATEDIFF(day,
           CASE WHEN b.CheckInDate < p.d1 THEN p.d1 ELSE b.CheckInDate END,
           CASE WHEN b.CheckOutDate > p.d2 THEN p.d2 ELSE b.CheckOutDate END) * ISNULL(r.PricePerNight, 0)), 0) AS Revenue
FROM dbo.Комнаты r
CROSS JOIN p
LEFT JOIN dbo.Брони b ON b.RoomId = r.Id
     AND b.Status IN (N'closed', N'active')
     AND b.CheckInDate < p.d2 AND b.CheckOutDate > p.d1
GROUP BY r.Id, r.RoomNumber, r.Floor
ORDER BY r.Floor, r.RoomNumber";
            return db.Database.SqlQuery<RoomReportRow>(sql, from.Date, to.Date).ToList();
        }

        public static ReportSummary Summarize(List<RoomReportRow> rows, DateTime from, DateTime to)
        {
            var s = new ReportSummary();
            s.Rooms = rows.Count;
            s.Nights = rows.Sum(r => r.Nights);
            s.Bookings = rows.Sum(r => r.Bookings);
            s.Revenue = rows.Sum(r => r.Revenue);
            s.AvgPrice = s.Nights > 0 ? Math.Round(s.Revenue / s.Nights, 0) : 0;
            int days = Math.Max(1, (int)(to.Date - from.Date).TotalDays + 1);
            s.LoadPercent = s.Rooms > 0 ? Math.Round(100.0 * s.Nights / (s.Rooms * days), 1) : 0;
            s.PeriodText = HotelData.FormatDate(from) + " — " + HotelData.FormatDate(to);
            return s;
        }

        public static Dictionary<string, string> GetSettings(ТестEntities db)
        {
            var result = new Dictionary<string, string>();
            try
            {
                foreach (var row in db.Database.SqlQuery<SettingRow>("SELECT Ключ AS [Key], Значение AS [Value] FROM dbo.Настройки").ToList())
                    result[row.Key] = row.Value ?? "";
            }
            catch { }
            return result;
        }

        public static string GetSetting(ТестEntities db, string key, string fallback)
        {
            try
            {
                var rows = db.Database.SqlQuery<string>("SELECT Значение FROM dbo.Настройки WHERE Ключ = @p0", key).ToList();
                return rows.Count > 0 && !string.IsNullOrEmpty(rows[0]) ? rows[0] : fallback;
            }
            catch { return fallback; }
        }

        public static void SetSetting(ТестEntities db, string key, string value)
        {
            db.Database.ExecuteSqlCommand(@"
MERGE dbo.Настройки AS t
USING (SELECT @p0 AS Ключ, @p1 AS Значение) AS s
ON t.Ключ = s.Ключ
WHEN MATCHED THEN UPDATE SET Значение = s.Значение
WHEN NOT MATCHED THEN INSERT (Ключ, Значение) VALUES (s.Ключ, s.Значение);", key, value ?? "");
        }

        private class SettingRow
        {
            public string Key { get; set; }
            public string Value { get; set; }
        }
    }
}
