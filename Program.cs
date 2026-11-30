using Microsoft.Data.Sqlite;
using WeText.tui;
using WeText.Daemon;
using WeText.utils;
using WeText.database;

namespace WeText;

public class WeText
{
    public static async Task Main(string[] args)
    {
        Logger.Info("[main] starting...");

        SqliteConnection db = DatabaseInitializer.Initialize();
        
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
