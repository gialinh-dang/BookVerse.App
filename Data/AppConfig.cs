using System.IO;
using Microsoft.Extensions.Configuration;

namespace BookVerse.App.Data;

/// <summary>
/// Läser connection string från appsettings.json (kopieras till bin-mappen vid build).
/// En valfri appsettings.Development.json (ignoreras av git) kan skriva över den lokalt.
/// </summary>
public static class AppConfig
{
    private static readonly IConfigurationRoot Configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .AddJsonFile("appsettings.Development.json", optional: true)
        .Build();

    public static string ConnectionString =>
        Configuration.GetConnectionString("BookVerseDB")
        ?? throw new InvalidOperationException(
            "Connection string 'BookVerseDB' saknas i appsettings.json.");
}
