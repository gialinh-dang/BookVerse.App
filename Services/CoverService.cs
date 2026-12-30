using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using BookVerse.App.Data;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>
/// Punkt 06: hämtar riktiga bokomslag från Open Library (gratis, öppet API) och sparar länken
/// i Böcker.CoverImageUrl så att varje bok bara söks en gång.
///   1. Sök på ISBN13 – men bara om titeln i svaret stämmer med vår titel.
///   2. Annars: sök på titel + författare.
/// Hittas inget sparas en tom sträng och appen visar det tecknade reservomslaget.
/// </summary>
public class CoverService
{
    private const string SearchUrl = "https://openlibrary.org/search.json?fields=title,cover_i&limit=1&";
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("BookVerse-skolprojekt/1.0");
        return client;
    }

    public static string CoverUrl(int coverId) => $"https://covers.openlibrary.org/b/id/{coverId}-M.jpg";

    /// <summary>Söker omslag för alla böcker som inte sökts ännu. Returnerar antal hittade omslag.</summary>
    public async Task<int> FillMissingCoversAsync()
    {
        try
        {
            await using var db = new BookVerseContext();
            var books = await db.Bocker
                .Include(b => b.Forfattare)
                .Where(b => b.CoverImageUrl == null)
                .ToListAsync();

            var found = 0;
            foreach (var bok in books)
            {
                try
                {
                    var url = await FindCoverAsync(bok.Isbn13, bok.Titel, bok.Forfattare.FirstOrDefault()?.FullName);
                    bok.CoverImageUrl = url ?? string.Empty;
                    if (url is not null) found++;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
                {
                    // Nätverksfel: lämna null så att boken söks igen nästa gång appen startar.
                    Debug.WriteLine($"Omslag för {bok.Isbn13} kunde inte hämtas: {ex.Message}");
                }
            }

            await db.SaveChangesAsync();
            return found;
        }
        catch (Exception ex)
        {
            // Omslag är en extrafunktion – ett fel här får aldrig stoppa appen.
            Debug.WriteLine($"Omslagssökningen avbröts: {ex.Message}");
            return 0;
        }
    }

    public static async Task<string?> FindCoverAsync(string isbn, string titel, string? forfattare)
    {
        var (foundTitle, coverId) = await SearchAsync($"isbn={isbn.Trim()}");
        if (coverId is > 0 && TitlesMatch(foundTitle, titel)) return CoverUrl(coverId.Value);

        var query = $"title={Uri.EscapeDataString(titel)}";
        if (!string.IsNullOrWhiteSpace(forfattare)) query += $"&author={Uri.EscapeDataString(forfattare)}";

        (_, coverId) = await SearchAsync(query);
        return coverId is > 0 ? CoverUrl(coverId.Value) : null;
    }

    private static async Task<(string? Title, int? CoverId)> SearchAsync(string query)
    {
        await using var stream = await Http.GetStreamAsync(SearchUrl + query);
        using var json = await JsonDocument.ParseAsync(stream);

        if (!json.RootElement.TryGetProperty("docs", out var docs) || docs.GetArrayLength() == 0)
            return (null, null);

        var first = docs[0];
        var title = first.TryGetProperty("title", out var t) ? t.GetString() : null;
        int? cover = first.TryGetProperty("cover_i", out var c) && c.TryGetInt32(out var id) ? id : null;
        return (title, cover);
    }

    /// <summary>Jämför titlar utan skiljetecken och versaler ("The Hobbit" = "the hobbit, or there and back again").</summary>
    private static bool TitlesMatch(string? a, string b)
    {
        if (a is null) return false;
        static string Normalize(string s) => new(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        var x = Normalize(a);
        var y = Normalize(b);
        return x.Length > 0 && y.Length > 0 && (x.Contains(y) || y.Contains(x));
    }
}
