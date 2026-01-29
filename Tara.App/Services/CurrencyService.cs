using System;
using System.Collections.Generic;

namespace Tara.App.Services
{
    public static class CurrencyService
    {
        private static readonly Dictionary<string, string> Symbols = new(StringComparer.OrdinalIgnoreCase)
        {
            ["USD"] = "$",
            ["EUR"] = "€",
            ["JPY"] = "¥",
            ["GBP"] = "£",
            ["CNY"] = "¥",
            ["INR"] = "₹",
            ["NGN"] = "₦",
            ["KES"] = "KSh",
            ["AUD"] = "A$",
            ["CAD"] = "C$",
        };

        public static string GetSymbol(string? code)
        {
            if (string.IsNullOrEmpty(code)) return "$";
            return Symbols.TryGetValue(code.Trim(), out var s) ? s : code.ToUpperInvariant() + " ";
        }

        public static string Format(decimal amount, string? code)
        {
            // If caller did not supply a currency code, attempt to read the preferred currency
            // from the app settings (Admin Panel). This lookup is defensive and will fall
            // back to the existing behavior if the repository or setting is unavailable.
            if (string.IsNullOrEmpty(code))
            {
                try
                {
                    var app = System.Windows.Application.Current;
                    if (app?.MainWindow is Tara.App.MainWindow mw && mw.Repository != null)
                    {
                        var pref = mw.Repository.GetAppSetting("PreferredCurrency");
                        if (!string.IsNullOrEmpty(pref)) code = pref;
                    }
                }
                catch
                {
                    // ignore and fall back to default
                }
            }

            var sym = GetSymbol(code);
            // simple formatting: currency symbol + number with grouping and two decimals
            try
            {
                // for symbols like KSh we want symbol before the amount
                if (sym.EndsWith(" "))
                    return string.Format("{0}{1:N2}", sym, amount);
                return string.Format("{0}{1:N2}", sym, Math.Abs(amount));
            }
            catch
            {
                return amount.ToString("N2");
            }
        }
    }
}
