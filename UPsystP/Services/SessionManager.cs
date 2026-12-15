using System;
using System.Data.Entity;
using System.Linq;

namespace UPsystP
{
    public static class SessionManager
    {
        public static User CurrentUser { get; set; }
        public static bool IsGuest { get; set; } = true;

        // Флаг для предотвращения открытия нескольких окон редактирования
        public static bool IsProductWindowOpen { get; set; } = false;

        public static string RoleName
        {
            get
            {
                if (IsGuest || CurrentUser == null) return "Гость";
                return CurrentUser.Role?.role_name ?? "Неизвестно";
            }
        }
        public static string FullName
        {
            get
            {
                if (IsGuest || CurrentUser == null) return "Гость";
                return CurrentUser.full_name ?? "Неизвестно";
            }
        }

        public static bool IsAdmin => RoleName == "Администратор";
        public static bool IsManager => RoleName == "Менеджер";
        public static bool IsClient => RoleName == "Авторизированный клиент";

        public static void Logout()
        {
            CurrentUser = null;
            IsGuest = true;
            IsProductWindowOpen = false;
        }
    }
}