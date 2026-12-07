using Microsoft.Data.Sqlite;
using WeText.Api;
using WeText.tui;
using WeText.utils;
using WeText.Database;
namespace WeText;

public class WeText
{
    private static readonly ContextLogger Log = Logger.For("main");
    public static async Task Main(string[] args)
    {
        Log.Info("Starting...");
        
        string mode = args.FirstOrDefault()?.ToLowerInvariant() ?? "help";
        
        switch (mode)
        {
            case "tui":
                // TUI mode:
                break;
            
            case "serve":
                // Server mode: runs in background
                Log.Info("Starting WeText server...");
                string dbPath = DatabaseInitializer.Initialize();
                var db = new WeTextDb(dbPath);

                if (Environment.GetEnvironmentVariable("WETEXT_ENV")?.Equals("dev", StringComparison.OrdinalIgnoreCase) == true)
                {
                    if (db.Users.GetAll().Count == 0)
                    {
                        TestDataSeeder.Seed(db);
                    }
                }

                var server = new HttpServer(db);
                await server.RunAsync();
                break;
            
            case "help":
            default:
                break;
        }
        
        
        
    }
    
    // TODO:
    // - eee
    // - ...
}
