namespace Cinema.Shared
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public int RoleId { get; set; }
        public int BonusLevelId { get; set; }
    }

    public class EmployeeItem
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }

        public string Status
        {
            get
            {
                var name = (RoleName ?? string.Empty).ToLowerInvariant();
                if (RoleId == 2 || name.Contains("админ") || name.Contains("admin"))
                    return "admin";
                if (RoleId == 3 || name.Contains("касс") || name.Contains("менедж") || name.Contains("cashier"))
                    return "menedger";
                return "user";
            }
        }
    }

    public enum UserRoleType
    {
        Guest = 0,
        Client = 1,
        Admin = 2,
        Cashier = 3
    }

    public class DbUserRoleInfo
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
    }
}