using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Media;

namespace Гостиница
{
    /// <summary>
    /// Строки для чтения данных, которых нет в EDMX-модели
    /// (гости, брони, журнал). Запросы параметризованные.
    /// </summary>
    public class GuestRow
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Passport { get; set; }
        public DateTime? BirthDate { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public int BookingsCount { get; set; }
        public string Display { get { return FullName + (string.IsNullOrEmpty(Phone) ? "" : " · " + Phone); } }
    }

    public class BookingRow
    {
        public int Id { get; set; }
        public int GuestId { get; set; }
        public string GuestName { get; set; }
        public string GuestPhone { get; set; }
        public int RoomId { get; set; }
        public string RoomNumber { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public string Status { get; set; }
        public int GuestsCount { get; set; }
        public string Notes { get; set; }
        public int? CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public int Nights { get; set; }

        public string PeriodText
        {
            get { return HotelData.FormatDate(CheckIn) + " — " + HotelData.FormatDate(CheckOut); }
        }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case "active": return "Проживает";
                    case "booked": return "Забронирована";
                    case "closed": return "Завершена";
                    case "cancelled": return "Отменена";
                    default: return Status;
                }
            }
        }

        public Brush StatusBrush
        {
            get
            {
                string color;
                switch (Status)
                {
                    case "active": color = "#0E9F6E"; break;
                    case "booked": color = "#C27803"; break;
                    case "closed": color = "#6B7280"; break;
                    case "cancelled": color = "#DC2626"; break;
                    default: color = "#6B7280"; break;
                }
                return (Brush)new BrushConverter().ConvertFromString(color);
            }
        }
    }

    public class AuditRow
    {
        public long Id { get; set; }
        public string TableName { get; set; }
        public string RecordId { get; set; }
        public string Action { get; set; }
        public string ChangedBy { get; set; }
        public DateTime ChangedAt { get; set; }
        public string Details { get; set; }

        public string ActionText
        {
            get
            {
                switch (Action)
                {
                    case "INSERT": return "Добавление";
                    case "UPDATE": return "Изменение";
                    case "DELETE": return "Удаление";
                    case "LOGIN": return "Вход";
                    default: return Action;
                }
            }
        }
    }

    public class RecentServiceRow
    {
        public int Id { get; set; }
        public string RoomNumber { get; set; }
        public string TypeName { get; set; }
        public string EmployeeName { get; set; }
        public DateTime ServiceDate { get; set; }
    }

    public class FloorLoadRow
    {
        public int Floor { get; set; }
        public int Total { get; set; }
        public int Busy { get; set; }
        public int Free { get; set; }
        public int LoadPercent { get; set; }
        public string FloorText { get { return Floor + " этаж"; } }
    }

    public class StockAlertRow
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public string RoomNumber { get; set; }
        public string StateName { get; set; }
        public string Reason { get; set; }
    }

    public class RoomOption
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int? Capacity { get; set; }
    }

    public static class HotelData
    {
        public static List<GuestRow> GetGuests(ТестEntities db, string search)
        {
            string q = (search ?? "").Trim();
            const string sql = @"
SELECT g.Id, g.ФИО AS FullName, g.Phone, g.Email, g.Passport,
       g.BirthDate, g.Notes, g.CreatedAt,
       (SELECT COUNT(*) FROM dbo.Брони b WHERE b.GuestId = g.Id) AS BookingsCount
FROM dbo.Гости g
WHERE @p0 = N'' OR g.ФИО LIKE @p1 OR ISNULL(g.Phone, N'') LIKE @p1
      OR ISNULL(g.Email, N'') LIKE @p1 OR ISNULL(g.Passport, N'') LIKE @p1
      OR ISNULL(g.Notes, N'') LIKE @p1
ORDER BY g.ФИО";
            return db.Database.SqlQuery<GuestRow>(sql, q, "%" + q + "%").ToList();
        }

        public static List<BookingRow> GetBookings(ТестEntities db, string search, string status)
        {
            string q = (search ?? "").Trim();
            string st = string.IsNullOrEmpty(status) ? "all" : status;
            const string sql = @"
SELECT b.Id, b.GuestId, g.ФИО AS GuestName, g.Phone AS GuestPhone,
       b.RoomId, r.RoomNumber, b.CheckInDate AS CheckIn, b.CheckOutDate AS CheckOut,
       b.Status, b.GuestsCount, b.Notes, b.CreatedBy, e.ФИО AS CreatedByName,
       DATEDIFF(day, b.CheckInDate, b.CheckOutDate) AS Nights
FROM dbo.Брони b
JOIN dbo.Гости g ON g.Id = b.GuestId
JOIN dbo.Комнаты r ON r.Id = b.RoomId
LEFT JOIN dbo.Сотрудники e ON e.Id = b.CreatedBy
WHERE (@p0 = N'all' OR b.Status = @p0)
  AND (@p1 = N'' OR g.ФИО LIKE @p2 OR ISNULL(g.Phone, N'') LIKE @p2 OR r.RoomNumber LIKE @p2
       OR ISNULL(b.Notes, N'') LIKE @p2)
ORDER BY CASE b.Status WHEN N'active' THEN 0 WHEN N'booked' THEN 1 ELSE 2 END,
         b.CheckInDate DESC, b.Id DESC";
            return db.Database.SqlQuery<BookingRow>(sql, st, q, "%" + q + "%").ToList();
        }

        public static List<AuditRow> GetAudit(ТестEntities db, string search)
        {
            string q = (search ?? "").Trim();
            const string sql = @"
SELECT TOP (500) Id, TableName, RecordId, Action, ChangedBy, ChangedAt, Details
FROM dbo.AuditLog
WHERE @p0 = N'' OR TableName LIKE @p1 OR ISNULL(ChangedBy, N'') LIKE @p1
      OR ISNULL(Details, N'') LIKE @p1 OR ISNULL(RecordId, N'') LIKE @p1
ORDER BY ChangedAt DESC, Id DESC";
            return db.Database.SqlQuery<AuditRow>(sql, q, "%" + q + "%").ToList();
        }

        public static List<RecentServiceRow> GetRecentService(ТестEntities db, int count)
        {
            const string sql = @"
SELECT TOP (@p0) o.Id, r.RoomNumber, t.Наименование AS TypeName,
       e.ФИО AS EmployeeName, o.ServiceDate
FROM dbo.Обслуживание o
JOIN dbo.Комнаты r ON r.Id = o.RoomId
JOIN dbo.ТипыОбслуживания t ON t.Id = o.TypeId
JOIN dbo.Сотрудники e ON e.Id = o.EmployeeId
ORDER BY o.ServiceDate DESC";
            return db.Database.SqlQuery<RecentServiceRow>(sql, count).ToList();
        }

        public static List<FloorLoadRow> GetFloorLoad(ТестEntities db)
        {
            const string sql = @"
SELECT Floor,
       COUNT(*) AS Total,
       SUM(CASE WHEN StatusId = 2 THEN 1 ELSE 0 END) AS Busy,
       SUM(CASE WHEN StatusId = 1 THEN 1 ELSE 0 END) AS Free,
       CAST(ROUND(100.0 * SUM(CASE WHEN StatusId = 2 THEN 1 ELSE 0 END) / COUNT(*), 0) AS INT) AS LoadPercent
FROM dbo.Комнаты
GROUP BY Floor
ORDER BY Floor";
            return db.Database.SqlQuery<FloorLoadRow>(sql).ToList();
        }

        public static List<StockAlertRow> GetStockAlerts(ТестEntities db)
        {
            const string sql = @"
SELECT TOP (8) s.Id, s.Наименование AS Name, s.Quantity,
       r.RoomNumber, so.Наименование AS StateName,
       CASE WHEN s.Quantity <= 3 THEN N'Мало на складе'
            ELSE N'Требует внимания' END AS Reason
FROM dbo.Склад s
LEFT JOIN dbo.Комнаты r ON r.Id = s.RoomId
LEFT JOIN dbo.Состояния so ON so.Id = s.ConditionId
WHERE s.Quantity <= 3 OR s.ConditionId IN (3, 4)
ORDER BY CASE WHEN s.Quantity <= 3 THEN 0 ELSE 1 END, s.Quantity";
            return db.Database.SqlQuery<StockAlertRow>(sql).ToList();
        }

        public static int Count(ТестEntities db, string sql, params object[] args)
        {
            return db.Database.SqlQuery<int>(sql, args).FirstOrDefault();
        }

        public static void Exec(ТестEntities db, string sql, params object[] args)
        {
            db.Database.ExecuteSqlCommand(sql, args);
        }

        public static bool RoomHasConflict(ТестEntities db, int roomId, DateTime checkIn, DateTime checkOut, int excludeBookingId)
        {
            const string sql = @"
SELECT COUNT(*) FROM dbo.Брони
WHERE RoomId = @p0 AND Id <> @p1 AND Status IN (N'booked', N'active')
  AND CheckInDate < @p3 AND CheckOutDate > @p2";
            int count = db.Database.SqlQuery<int>(sql, roomId, excludeBookingId, checkIn.Date, checkOut.Date).FirstOrDefault();
            return count > 0;
        }

        /// <summary>
        /// Автоматически закрывает проживания, срок выезда которых наступил (CheckOutDate &lt;= сегодня),
        /// и приводит статусы номеров в соответствие с бронями: «Занят» → «Уборка» после выезда,
        /// «Свободен» ↔ «Забронирован» по броням с наступившей датой заезда.
        /// Возвращает количество закрытых проживаний.
        /// </summary>
        public static int CloseExpiredStays(ТестEntities db, DateTime? today = null)
        {
            DateTime day = (today ?? DateTime.Today).Date;

            var roomIds = db.Database.SqlQuery<int>(
                "SELECT DISTINCT RoomId FROM dbo.Брони WHERE Status = N'active' AND CheckOutDate <= @p0", day).ToList();

            int closed = 0;
            if (roomIds.Count > 0)
            {
                closed = db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.Брони SET Status = N'closed' WHERE Status = N'active' AND CheckOutDate <= @p0", day);

                foreach (int roomId in roomIds)
                {
                    db.Database.ExecuteSqlCommand(@"
UPDATE dbo.Комнаты SET StatusId = 3
WHERE Id = @p0 AND StatusId = 2
  AND NOT EXISTS (SELECT 1 FROM dbo.Брони WHERE RoomId = @p0 AND Status = N'active')", roomId);
                }
            }

            // Номера, свободные или забронированные, но с наступившей датой заезда по брони.
            db.Database.ExecuteSqlCommand(@"
UPDATE r SET StatusId = 5
FROM dbo.Комнаты r
WHERE r.StatusId = 1
  AND EXISTS (SELECT 1 FROM dbo.Брони b WHERE b.RoomId = r.Id AND b.Status = N'booked' AND b.CheckInDate <= @p0)", day);
            db.Database.ExecuteSqlCommand(@"
UPDATE r SET StatusId = 1
FROM dbo.Комнаты r
WHERE r.StatusId = 5
  AND NOT EXISTS (SELECT 1 FROM dbo.Брони b WHERE b.RoomId = r.Id AND b.Status = N'booked' AND b.CheckInDate <= @p0)", day);

            return closed;
        }

        /// <summary>Пересчитывает статус номера (Занят/Забронирован/Свободен) после переноса брони.</summary>
        public static void RefreshRoomStatus(ТестEntities db, int roomId)
        {
            db.Database.ExecuteSqlCommand(@"
DECLARE @st INT = (SELECT StatusId FROM dbo.Комнаты WHERE Id = @p0);
IF @st IN (2, 5)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Брони WHERE RoomId = @p0 AND Status = N'active')
        UPDATE dbo.Комнаты SET StatusId = 2 WHERE Id = @p0;
    ELSE IF @st = 2
        UPDATE dbo.Комнаты SET StatusId = 3 WHERE Id = @p0;
    ELSE IF EXISTS (SELECT 1 FROM dbo.Брони WHERE RoomId = @p0 AND Status = N'booked' AND CheckInDate <= CAST(GETDATE() AS DATE))
        UPDATE dbo.Комнаты SET StatusId = 5 WHERE Id = @p0;
    ELSE
        UPDATE dbo.Комнаты SET StatusId = 1 WHERE Id = @p0;
END", roomId);
        }

        public static string CsvEscape(string value)
        {
            if (value == null) return "";
            string v = value.Replace("\"", "\"\"");
            if (v.Contains(";") || v.Contains("\"") || v.Contains("\n") || v.Contains("\r"))
                return "\"" + v + "\"";
            return v;
        }

        public static void ExportCsv(string path, IEnumerable<string> headers, IEnumerable<string[]> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(";", headers.Select(CsvEscape)));
            foreach (var row in rows)
                sb.AppendLine(string.Join(";", row.Select(CsvEscape)));
            System.IO.File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public static string FormatDate(DateTime date)
        {
            return date.ToString("dd.MM.yyyy", CultureInfo.GetCultureInfo("ru-RU"));
        }
    }
}
