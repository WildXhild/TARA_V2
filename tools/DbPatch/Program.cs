using System;
using System.IO;
using Microsoft.Data.Sqlite;

class Program
{
    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: DbPatch <path-to-tara.db>");
            return 2;
        }
        var dbPath = args[0];
        if (!File.Exists(dbPath))
        {
            Console.Error.WriteLine($"DB file not found: {dbPath}");
            return 3;
        }

        var backup = dbPath + ".bak." + DateTime.Now.ToString("yyyyMMddHHmmss");
        Console.WriteLine($"Backing up DB to: {backup}");
        File.Copy(dbPath, backup);

        var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        using var conn = new SqliteConnection(cs);
        conn.Open();

        void TryExec(string sql)
        {
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
                Console.WriteLine("OK: " + sql);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Skipped/Failed: " + sql + " -- " + ex.Message);
            }
        }

        // Ensure columns exist
        TryExec("ALTER TABLE city_ledger ADD COLUMN Amount REAL DEFAULT 0.0;");
        TryExec("ALTER TABLE city_ledger ADD COLUMN Username TEXT;");
        TryExec("ALTER TABLE city_ledger ADD COLUMN TransactionDate TEXT;");
        TryExec("ALTER TABLE city_ledger ADD COLUMN ReservationId INTEGER;");

        // Ensure audit_log exists with Username
        TryExec(@"CREATE TABLE IF NOT EXISTS audit_log (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ReservationId INTEGER,
    Message TEXT,
    CreatedOn TEXT,
    Username TEXT
);");

        Console.WriteLine("DB patch complete.");
        return 0;
    }
}
