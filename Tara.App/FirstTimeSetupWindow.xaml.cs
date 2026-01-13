using System;
using System.Windows;
using Microsoft.Data.Sqlite;

namespace Tara.App
{
    public partial class FirstTimeSetupWindow : Window
    {
        private readonly string _dbPath;

        public FirstTimeSetupWindow(string dbPath)
        {
            InitializeComponent();
            _dbPath = dbPath;
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            var prop = TxtProperty.Text?.Trim() ?? "";
            var admin = TxtAdminUser.Text?.Trim() ?? "admin";
            var pass = TxtAdminPass.Password ?? "";
            var note = TxtPricingNote.Text ?? "";

            if (string.IsNullOrEmpty(prop) || string.IsNullOrEmpty(admin) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Please fill property, admin username and password.");
                return;
            }

            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var tx = conn.BeginTransaction();
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO properties (Name) VALUES ($name)";
                cmd.Parameters.AddWithValue("$name", prop);
                cmd.ExecuteNonQuery();

                using var cmd2 = conn.CreateCommand();
                cmd2.Transaction = tx;
                cmd2.CommandText = "INSERT INTO users (Username, Role, PasswordHash) VALUES ($u, 'Administrator', $ph)";
                cmd2.Parameters.AddWithValue("$u", admin);
                var ph = ComputeHash(pass);
                cmd2.Parameters.AddWithValue("$ph", ph);
                cmd2.ExecuteNonQuery();

                tx.Commit();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to create initial data: " + ex.Message);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private static string ComputeHash(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            using var sha = System.Security.Cryptography.SHA256.Create();
            var b = System.Text.Encoding.UTF8.GetBytes(input);
            var h = sha.ComputeHash(b);
            return BitConverter.ToString(h).Replace("-", string.Empty);
        }
    }
}
