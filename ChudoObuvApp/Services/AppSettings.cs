namespace ChudoObuvApp.Services
{
    public class DatabaseSettings
    {
        public string Host { get; set; } = "localhost";

        public int Port { get; set; } = 5432;

        public string DatabaseName { get; set; } = "postgres";

        public string Schema { get; set; } = "dem";

        public string Username { get; set; } = "postgres";

        public string Password { get; set; } = string.Empty;
    }

    public class AppSettings
    {
        public DatabaseSettings Database { get; set; } = new DatabaseSettings();
    }
}
