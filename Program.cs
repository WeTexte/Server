using System.Reflection;
using System.Security.Cryptography;
using WeText.Api;
using WeText.Api.Security;
using WeText.Database;
using WeText.tui;
using WeText.utils;

namespace WeText;

public class WeText
{
    private static readonly ContextLogger Log = Logger.For("main");

    public static async Task Main(string[] args)
    {
        Log.Info("Starting...");

        string dataDir = Environment.GetEnvironmentVariable("WETEXT_DATA_DIR") ?? "./data";
        bool isDev =
            Environment
                .GetEnvironmentVariable("WETEXT_ENV")
                ?.Equals("dev", StringComparison.OrdinalIgnoreCase) == true;
        string serverName =
            Environment.GetEnvironmentVariable("WETEXT_SERVER_NAME") ?? "Serveur WeText";
        int port = int.TryParse(Environment.GetEnvironmentVariable("WETEXT_PORT"), out int p)
            ? p
            : 7874;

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

                if (isDev)
                {
                    if (db.Users.GetAll().Count == 0)
                    {
                        TestDataSeeder.Seed(db);
                    }
                }

                string publicKeyPem = LoadPublicKeyPem(dataDir, isDev);
                var jwtValidator = new JwtValidator(publicKeyPem);

                var broadcaster = new EventBroadcaster(db);
                var server = new HttpServer(db, jwtValidator, serverName, port);
                await server.RunAsync();
                break;

            case "version":
            case "-v":
            case "--version":
                PrintVersion();
                break;
            
            case "help":
            case "-h":
            case "--help":
            default:
                PrintHelp();
                if (mode is not ("help" or "-h" or "--help"))
                {
                    Environment.ExitCode = 1;
                }
                break;
        }
    }
    
    private static void PrintVersion()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
        Console.WriteLine($"WeText Server v{version}");
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
                          WeText Server - Self-hosted messaging node

                          Usage:
                            WeText <command>
                            dotnet run -- <command>

                          Commands:
                            serve                  Start the HTTP API server
                            tui                    Launch the terminal interface (coming soon)
                            version, -v, --version Show the server version
                            help, -h, --help       Show this help message

                          Environment variables:
                            WETEXT_PORT            HTTP listening port (default: 7874)
                            WETEXT_DATA_DIR        Directory for SQLite data and JWT keys (default: ./data)
                            WETEXT_SERVER_NAME     Display name of the server (default: "WeText Server")
                            WETEXT_ENV             Set to "dev" to generate a temporary RSA keypair
                          """);
    }

    private static string LoadPublicKeyPem(string dataDir, bool isDev)
    {
        string publicKeyPath = Path.Combine(dataDir, "public_key.pem");

        if (File.Exists(publicKeyPath))
        {
            Log.Info($"Loaded JWT public key from {publicKeyPath}.");
            return File.ReadAllText(publicKeyPath);
        }

        if (!isDev)
        {
            throw new FileNotFoundException(
                $"JWT public key not found at '{publicKeyPath}'. Fetch it from the central Web Server (POST /api/v1/auth/public-key) before starting in production."
            );
        }

        // In dev mode, generate a temporary RSA-2048 keypair so the server can start standalone
        using var rsa = RSA.Create(2048);
        string pubPem = rsa.ExportSubjectPublicKeyInfoPem();
        string privPem = rsa.ExportPkcs8PrivateKeyPem();

        File.WriteAllText(publicKeyPath, pubPem);
        File.WriteAllText(Path.Combine(dataDir, "dev_private_key.pem"), privPem);

        Log.Warning($"No public_key.pem found. Generated temporary dev RSA keypair in {dataDir}.");
        return pubPem;
    }
}
