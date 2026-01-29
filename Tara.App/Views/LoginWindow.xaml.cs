using System;
using System.Windows;
using Tara.App.Repositories;

namespace Tara.App.Views
{
    public partial class LoginWindow : Window
    {
        private readonly ISqliteRepository _repo;

        public string? AuthenticatedUser { get; private set; }
        public string? AuthenticatedRole { get; private set; }

        public LoginWindow(ISqliteRepository repo)
        {
            InitializeComponent();
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            var u = TxtUser.Text?.Trim() ?? string.Empty;
            var p = TxtPass.Password ?? string.Empty;
            string? role = null;
            try
            {
                role = _repo.AuthenticateUser(u, p);
            }
            catch
            {
                // ignore DB auth errors and allow fallback below
                role = null;
            }

            // allow built-in default admin credentials if DB auth fails
            if (role == null)
            {
                if (string.Equals(u, "Admin", StringComparison.OrdinalIgnoreCase) && p == "123456")
                {
                    role = "Administrator";
                }
                else
                {
                    MessageBox.Show("Invalid username or password.");
                    return;
                }
            }
            AuthenticatedUser = u;
            AuthenticatedRole = role;
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
