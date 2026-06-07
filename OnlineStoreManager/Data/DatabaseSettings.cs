using System.IO;
using System.Text.Json;

namespace OnlineStoreManager.Data;

public sealed class DatabaseSettings
{
    public string ConnectionString { get; }

    private DatabaseSettings(string connectionString)
    {
        ConnectionString = connectionString;
    }

    public static DatabaseSettings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Не найден appsettings.json с настройками подключения.", path);
        }

        using var stream = File.OpenRead(path);
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        var connectionString = root
            .GetProperty("ConnectionStrings")
            .GetProperty("Default")
            .GetString();

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("В appsettings.json не задана строка подключения ConnectionStrings:Default.");
        }

        return new DatabaseSettings(connectionString);
    }
}
