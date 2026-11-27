namespace ChudoObuvApp.Models
{
    public class UserAccount
    {
        public int Id { get; set; }

        public string LastName { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string? MiddleName { get; set; }

        public string Login { get; set; } = string.Empty;

        public int RoleId { get; set; }

        public string RoleName { get; set; } = string.Empty;

        public UserRoleType RoleType { get; set; } = UserRoleType.Guest;

        public string FullName => string.IsNullOrWhiteSpace(MiddleName)
            ? $"{LastName} {FirstName}".Trim()
            : $"{LastName} {FirstName} {MiddleName}".Trim();

        public override string ToString() => FullName;
    }
}
