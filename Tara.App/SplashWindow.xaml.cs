using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Tara.App
{
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
            Loaded += SplashWindow_Loaded;
        }

        private void BtnContinue_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void SplashWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            try
            {
                // For the credits splash we ALWAYS show the embedded creator logo if present
                try
                {
                    var packUri = new Uri("pack://application:,,,/Tara.App;component/Images/CreatorLogo.png", UriKind.Absolute);
                    ImgLogo.Source = new BitmapImage(packUri);
                    return;
                }
                catch { }

                // fallback to previous embedded Logo.png (historic)
                try
                {
                    var packUri2 = new Uri("pack://application:,,,/Tara.App;component/Images/Logo.png", UriKind.Absolute);
                    ImgLogo.Source = new BitmapImage(packUri2);
                    return;
                }
                catch { }
            }
            catch { }
        }
    }
}
