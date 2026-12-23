namespace Cinema
{
    public static class UserSession
    {
        public static int UserId { get; set; }
        public static string Login { get; set; }
        public static string FullName { get; set; }
        public static int RoleId { get; set; }
        public static int BonusLevelId { get; set; }
        public static bool IsGuest { get; set; }

        public static void SetGuest()
        {
            UserId = 0;
            Login = "guest";
            FullName = "Гость";
            RoleId = 0;
            BonusLevelId = 1;
            IsGuest = true;
        }

        public static void Clear()
        {
            UserId = 0;
            Login = null;
            FullName = null;
            RoleId = 0;
            BonusLevelId = 0;
            IsGuest = false;
        }
    }
}