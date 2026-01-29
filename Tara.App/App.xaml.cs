using System;
using System.Windows;

namespace Tara.App
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
            // Prepare for global exception handling
            AppDomain.CurrentDomain.UnhandledException += (sender, args) => 
            {
                // Handle unhandled exceptions here
            };
            this.DispatcherUnhandledException += (sender, args) => 
            {
                // Handle dispatcher unhandled exceptions here
            };
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (sender, args) => 
            {
                // Handle unobserved task exceptions here
            };
            base.OnStartup(e);
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            try
            {
                var p = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tara_login_debug.log");
                System.IO.File.AppendAllText(p, $"{DateTime.UtcNow:O} - DispatcherUnhandledException: {e.Exception}\n-------------------------------\n");
                try { System.IO.File.AppendAllText("c:\\Users\\SHARBET\\Desktop\\TARA\\tara_login_debug.log", $"{DateTime.UtcNow:O} - DispatcherUnhandledException: {e.Exception}\n-------------------------------\n"); } catch { }
            }
            catch { }
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                var ex = e.ExceptionObject as Exception;
                var p = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tara_login_debug.log");
                System.IO.File.AppendAllText(p, $"{DateTime.UtcNow:O} - DomainUnhandledException: {ex}\n-------------------------------\n");
                try { System.IO.File.AppendAllText("c:\\Users\\SHARBET\\Desktop\\TARA\\tara_login_debug.log", $"{DateTime.UtcNow:O} - DomainUnhandledException: {ex}\n-------------------------------\n"); } catch { }
            }
            catch { }
        }

        private void TaskScheduler_UnobservedTaskException(object? sender, System.Threading.Tasks.UnobservedTaskExceptionEventArgs e)
        {
            try
            {
                var p = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tara_login_debug.log");
                System.IO.File.AppendAllText(p, $"{DateTime.UtcNow:O} - UnobservedTaskException: {e.Exception}\n-------------------------------\n");
                try { System.IO.File.AppendAllText("c:\\Users\\SHARBET\\Desktop\\TARA\\tara_login_debug.log", $"{DateTime.UtcNow:O} - UnobservedTaskException: {e.Exception}\n-------------------------------\n"); } catch { }
            }
            catch { }
        }
    }
}
