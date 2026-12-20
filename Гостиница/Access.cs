using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Гостиница
{
    public enum AppRole
    {
        Admin,
        Manager,
        Maid,
        Technician,
        Storekeeper,
        Unknown
    }

    /// <summary>
    /// Роли и права. Роль хранится в БД (Должности.RoleCode), а не вычисляется
    /// из названия должности — так права не ломаются при переименовании.
    /// </summary>
    public static class Access
    {
        public static AppRole Parse(string code)
        {
            switch ((code ?? "").Trim().ToLowerInvariant())
            {
                case "admin": return AppRole.Admin;
                case "manager": return AppRole.Manager;
                case "maid": return AppRole.Maid;
                case "tech": return AppRole.Technician;
                case "storekeeper": return AppRole.Storekeeper;
                default: return AppRole.Unknown;
            }
        }

        public static string Title(AppRole role)
        {
            switch (role)
            {
                case AppRole.Admin: return "Администратор";
                case AppRole.Manager: return "Менеджер по бронированию";
                case AppRole.Maid: return "Горничная";
                case AppRole.Technician: return "Техник";
                case AppRole.Storekeeper: return "Кладовщик";
                default: return "Сотрудник";
            }
        }

        public static bool CanSee(AppRole role, string page)
        {
            if (role == AppRole.Admin) return true;
            switch (page)
            {
                case "dashboard": return true;
                case "bookings":
                case "guests": return role == AppRole.Manager;
                case "rooms": return role == AppRole.Manager || role == AppRole.Maid || role == AppRole.Technician;
                case "service": return role == AppRole.Manager || role == AppRole.Maid || role == AppRole.Technician;
                case "stock": return role == AppRole.Storekeeper || role == AppRole.Technician;
                default: return false;
            }
        }

        public static bool CanEdit(AppRole role, string page)
        {
            if (role == AppRole.Admin) return true;
            switch (page)
            {
                case "bookings":
                case "guests": return role == AppRole.Manager;
                case "service": return role == AppRole.Maid || role == AppRole.Technician;
                case "stock": return role == AppRole.Storekeeper;
                case "rooms": return false;
                default: return false;
            }
        }
    }

    /// <summary>
    /// Пароли хранятся как SHA-256. Старые демо-базы с UTF-8-байтами
    /// поддерживаются при входе и автоматически обновляются до хеша.
    /// </summary>
    public static class PasswordHasher
    {
        public static byte[] Hash(string password)
        {
            using (var sha = SHA256.Create())
                return sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? ""));
        }

        public static bool Verify(byte[] stored, string password)
        {
            if (stored == null || stored.Length == 0) return false;
            byte[] hash = Hash(password);
            if (stored.Length == hash.Length && stored.SequenceEqual(hash)) return true;

            // Совместимость со старым форматом (пароль как UTF-8-байты).
            byte[] legacy = Encoding.UTF8.GetBytes(password ?? "");
            return stored.SequenceEqual(legacy);
        }

        public static bool IsLegacy(byte[] stored)
        {
            return stored != null && stored.Length != 32;
        }
    }
}
