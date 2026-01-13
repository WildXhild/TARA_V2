using System;
using System.IO;
using System.Windows;

namespace Tara.App.Views
{
    public partial class InvoicePreviewWindow : Window
    {
        public InvoicePreviewWindow(string filePath)
        {
            InitializeComponent();
            try
            {
                if (File.Exists(filePath))
                {
                    var uri = new Uri(filePath).AbsoluteUri;
                    Wb.Navigate(uri);
                }
            }
            catch { }
        }
    }
}
