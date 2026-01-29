using System;
using System.IO;
using System.Linq;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.UIA3;

class Program
{
    static int Main(string[] args)
    {
        try
        {
            var possible = new[] {
                // Common build output for the solution
                Path.GetFullPath(Path.Combine("c:", "Users", "SHARBET", "Desktop", "TARA", "src", "Tara.App", "bin", "Debug", "net7.0-windows", "Tara.App.exe")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "Tara.App", "bin", "Debug", "net7.0-windows", "Tara.App.exe")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "src", "Tara.App", "bin", "Debug", "net7.0-windows", "Tara.App.exe"))
            };
            var exe = possible.FirstOrDefault(File.Exists);
            if (exe == null) exe = possible.First();
            Console.WriteLine("Launching: " + exe);
            var app = FlaUI.Core.Application.Launch(exe);
            using var automation = new UIA3Automation();
            var main = app.GetMainWindow(automation, TimeSpan.FromSeconds(10));
            if (main == null) { Console.WriteLine("Main window not found"); return 2; }
            Console.WriteLine("Main window found: " + main.Title);

            // Wait for UI to settle
            Thread.Sleep(1000);

            // Try to find CbPeriod and select Week then Month to trigger calendar mode changes
            var cbPeriod = main.FindFirstDescendant(cf => cf.ByAutomationId("CbPeriod"))?.AsComboBox();
            if (cbPeriod == null)
            {
                Console.WriteLine("CbPeriod not found");
            }
            else
            {
                Console.WriteLine("Found CbPeriod: items=" + cbPeriod.Items.Length);
                // Try select Week (search by text)
                var weekItem = cbPeriod.Items.FirstOrDefault(i => (i.Text ?? string.Empty).IndexOf("Week", StringComparison.OrdinalIgnoreCase) >= 0);
                if (weekItem != null) { weekItem.Select(); Console.WriteLine("Selected Week"); }
                else if (cbPeriod.Items.Length > 1) { cbPeriod.Select(1); Console.WriteLine("Selected index 1"); }

                Thread.Sleep(1000);

                var monthItem = cbPeriod.Items.FirstOrDefault(i => (i.Text ?? string.Empty).IndexOf("Month", StringComparison.OrdinalIgnoreCase) >= 0);
                if (monthItem != null) { monthItem.Select(); Console.WriteLine("Selected Month"); }
                else if (cbPeriod.Items.Length > 2) { cbPeriod.Select(2); Console.WriteLine("Selected index 2"); }
            }

            Thread.Sleep(2000);
            try { if (!app.HasExited) app.Close(); } catch { }
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Exception: " + ex);
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "ui_repro_error.log"), ex + "\n"); } catch { }
            return 3;
        }
    }
}
