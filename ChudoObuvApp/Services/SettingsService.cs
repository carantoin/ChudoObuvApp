using System.IO;
using System.Text.Json;
using Npgsql;

namespace ChudoObuvApp.Services
{
    public class SettingsService
    {
        private readonly string _settingsFilePath;

        public SettingsService()
        {
            _settingsFilePath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        }

        public AppSettings LoadSettings()
        {
            if (!File.Exists(_settingsFilePath))
            {
                return new AppSettings();
            }

            try
            {
                string jsonContent = File.ReadAllText(_settingsFilePath);
                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(jsonContent, options);
                return loaded ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }

        public void SaveSettings(AppSettings settings)
        {
            JsonSerializerOptions options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            string jsonContent = JsonSerializer.Serialize(settings, options);
            File.WriteAllText(_settingsFilePath, jsonContent);
        }

        public string BuildConnectionString(DatabaseSettings dbSettings)
        {
            // Приоритетно используем указанную схему (dem), оставляя public запасной
            string searchPath = string.IsNullOrWhiteSpace(dbSettings.Schema)
                ? "public"
                : $"{dbSettings.Schema.Trim()},public";

            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder
            {
                Host = dbSettings.Host.Trim(),
                Port = dbSettings.Port,
                Database = dbSettings.DatabaseName.Trim(),
                Username = dbSettings.Username.Trim(),
                Password = dbSettings.Password,
                SearchPath = searchPath,
                Timeout = 5
            };

            return builder.ConnectionString;
        }
    }
}
