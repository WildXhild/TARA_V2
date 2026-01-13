using Microsoft.Data.Sqlite;
using System;

namespace Tara.App.Data
{
    public class SettingsService
    {
        private readonly string _dbPath;

        public SettingsService(string dbPath)
        {
            _dbPath = dbPath;
        }

        private SqliteConnection GetConnection() => new(new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString());

        public string? Get(string key)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM app_settings WHERE Key = $k";
            cmd.Parameters.AddWithValue("$k", key);
            var obj = cmd.ExecuteScalar();
            return obj == null || obj == DBNull.Value ? null : Convert.ToString(obj);
        }

        public void Set(string key, string value)
        {
            using var conn = GetConnection(); conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO app_settings (Key, Value) VALUES ($k, $v) ON CONFLICT(Key) DO UPDATE SET Value=$v";
            cmd.Parameters.AddWithValue("$k", key);
            cmd.Parameters.AddWithValue("$v", value);
            cmd.ExecuteNonQuery();
        }

        public bool IsActivated()
        {
            var v = Get("ActivationStatus");
            return string.Equals(v, "Activated", StringComparison.OrdinalIgnoreCase);
        }

        public void SetActivated(string licenseKey)
        {
            Set("ActivationStatus", "Activated");
            Set("LicenseKey", licenseKey ?? string.Empty);
            Set("DemoExpiry", string.Empty);
        }

        public void StartDemoForDays(int days)
        {
            var expiry = DateTime.UtcNow.AddDays(days).ToString("o");
            Set("ActivationStatus", "Demo");
            Set("DemoExpiry", expiry);
        }

        public bool IsDemoExpired()
        {
            var v = Get("DemoExpiry");
            if (string.IsNullOrEmpty(v)) return true;
            if (DateTime.TryParse(v, out var dt)) return DateTime.UtcNow > dt;
            return true;
        }
    }
}
