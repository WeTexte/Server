using Microsoft.Data.Sqlite;
using WeText.tui;
using WeText.Daemon;
using WeText.utils;
using WeText.Database;
namespace WeText;

public class WeText
{
    private static readonly ContextLogger Log = Logger.For("main");
    public static async Task Main(string[] args)
    {
        Log.Info("Starting...");

        string dbPath = DatabaseInitializer.Initialize();
        var db = new WeTextDb(dbPath);
        
        if (Environment.GetEnvironmentVariable("WETEXT_ENV")?.Equals("dev", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (db.Users.GetAll().Count > 0)
            {
                Log.Info("Test dataset already exists, skipping seed.");
            }
            else
            {
                TestDataSeeder.Seed(db);
            }
        }
        
        if (args.Length > 0 && args[0].ToLower() == "tui")
        {
            TuiClient.Init();
        }
        else
        {
            var daemon = new Daemon.Daemon("/tmp/wetext.sock");
            await daemon.Start();
        }
        
        
    }
    
    // TODO:
    // - eee
    // - ...
}
