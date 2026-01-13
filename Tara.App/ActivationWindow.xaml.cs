using System;
using System.Windows;
using Tara.App.Data;

namespace Tara.App
{
    public partial class ActivationWindow : Window
    {
        private readonly SettingsService _settings;

        public bool DontShowAgainForDemo { get; private set; }

        public ActivationWindow(SettingsService settings)
        {
            InitializeComponent();
            _settings = settings;
        }

        private void BtnActivate_Click(object sender, RoutedEventArgs e)
        {
            var key = TxtKey.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(key))
            {
                TxtStatus.Text = "Enter a license key or start demo.";
                return;
            }

            // For now accept any non-empty key as activated placeholder
            _settings.SetActivated(key);
            TxtStatus.Text = "Activated (placeholder).";
            DialogResult = true;
            Close();
        }

        private void BtnDemo_Click(object sender, RoutedEventArgs e)
        {
            _settings.StartDemoForDays(14);
            DontShowAgainForDemo = ChkDontShow.IsChecked == true;
            if (DontShowAgainForDemo) _settings.Set("ShowActivationPrompt", "False");
            DialogResult = true;
            Close();
        }

        private void BtnSkip_Click(object sender, RoutedEventArgs e)
        {
            // Allow skipping activation; respects ShowActivationPrompt
            DialogResult = false;
            Close();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
