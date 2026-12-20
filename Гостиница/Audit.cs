using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Гостиница
{
    /// <summary>
    /// Журнал действий: любые изменения через EF автоматически попадают
    /// в dbo.AuditLog (кто, что и когда изменил). UI-код не нужно править.
    /// </summary>
    public partial class ТестEntities
    {
        /// <summary>ФИО сотрудника, под которым открыта сессия.</summary>
        public string AuditUser { get; set; }

        /// <summary>Id сотрудника, под которым открыта сессия.</summary>
        public int? CurrentUserId { get; set; }

        private bool auditSuspended;

        public override int SaveChanges()
        {
            if (auditSuspended) return base.SaveChanges();

            var changes = new List<PendingAudit>();
            foreach (DbEntityEntry entry in ChangeTracker.Entries())
            {
                if (entry.State != EntityState.Added &&
                    entry.State != EntityState.Modified &&
                    entry.State != EntityState.Deleted) continue;
                if (entry.Entity is sysdiagrams) continue;

                changes.Add(new PendingAudit
                {
                    Entry = entry,
                    State = entry.State,
                    Details = BuildDetails(entry)
                });
            }

            int result = base.SaveChanges();

            auditSuspended = true;
            try
            {
                foreach (var change in changes)
                {
                    string action;
                    switch (change.State)
                    {
                        case EntityState.Added: action = "INSERT"; break;
                        case EntityState.Modified: action = "UPDATE"; break;
                        default: action = "DELETE"; break;
                    }
                    AuditWriter.Write(this, change.Entry.Entity.GetType().Name,
                        ReadKey(change.Entry.Entity), action, AuditUser, change.Details);
                }
            }
            catch
            {
                // Журнал не должен ломать основную операцию.
            }
            finally
            {
                auditSuspended = false;
            }
            return result;
        }

        private static string ReadKey(object entity)
        {
            try
            {
                PropertyInfo id = entity.GetType().GetProperty("Id");
                if (id == null) return null;
                object value = id.GetValue(entity, null);
                return value == null ? null : value.ToString();
            }
            catch { return null; }
        }

        private static string BuildDetails(DbEntityEntry entry)
        {
            try
            {
                var sb = new StringBuilder();
                if (entry.State == EntityState.Modified)
                {
                    foreach (string name in entry.CurrentValues.PropertyNames)
                    {
                        object current = entry.CurrentValues[name];
                        object original = entry.OriginalValues[name];
                        if (Equals(current, original)) continue;
                        if (current is byte[] || original is byte[]) continue;
                        if (sb.Length > 0) sb.Append("; ");
                        sb.Append(name).Append(": «").Append(Format(original)).Append("» → «").Append(Format(current)).Append("»");
                    }
                    if (sb.Length == 0) sb.Append("Изменение записи");
                }
                else
                {
                    var parts = new List<string>();
                    foreach (string name in entry.CurrentValues.PropertyNames)
                    {
                        if (name == "Id") continue;
                        object value = entry.CurrentValues[name];
                        if (value == null || value is byte[]) continue;
                        string text = Format(value);
                        if (string.IsNullOrWhiteSpace(text)) continue;
                        parts.Add(name + "=" + text);
                        if (parts.Count >= 4) break;
                    }
                    sb.Append(string.Join("; ", parts));
                }
                string result = sb.ToString();
                return result.Length > 950 ? result.Substring(0, 950) : result;
            }
            catch
            {
                return null;
            }
        }

        private static string Format(object value)
        {
            if (value == null) return "";
            if (value is DateTime) return ((DateTime)value).ToString("dd.MM.yyyy HH:mm");
            return value.ToString();
        }

        private class PendingAudit
        {
            public DbEntityEntry Entry { get; set; }
            public EntityState State { get; set; }
            public string Details { get; set; }
        }
    }

    public static class AuditWriter
    {
        public static void Write(ТестEntities db, string table, string recordId, string action, string user, string details)
        {
            try
            {
                db.Database.ExecuteSqlCommand(
                    @"INSERT INTO dbo.AuditLog (TableName, RecordId, Action, ChangedBy, Details)
                      VALUES (@p0, @p1, @p2, @p3, @p4)",
                    table ?? "", recordId ?? "", action ?? "", user ?? "", details ?? "");
            }
            catch
            {
                // Журнал не должен ломать основную операцию.
            }
        }
    }
}
