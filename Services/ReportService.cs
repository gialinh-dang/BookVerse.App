using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Försäljningsrapport. Avbrutna ordrar räknas inte med.</summary>
public class ReportService
{
    private const double MonthBarMax = 150;   // px, stående staplar per månad
    private const double RowBarMax = 300;     // px, liggande staplar per butik

    public async Task<SalesReport> GetReportAsync()
    {
        await using var db = new BookVerseContext();
        var rows = await db.OrderDetaljer.AsNoTracking()
            .Where(r => r.Order!.Orderstatus != DbValues.StatusAvbruten)
            .Select(r => new
            {
                r.OrderId, r.Order!.Orderdatum, Butik = r.Order.Butik!.Butiksnamn,
                Titel = r.Bok!.Titel, r.Antal, Summa = r.Antal * r.Styckpris
            })
            .ToListAsync();

        // Vyerna från Labb 1 används direkt med SqlQuery
        var perKanal = await db.Database
            .SqlQuery<ChannelRow>($"SELECT Ordertyp, AntalOrdrar, SåldaBöcker, Intäkter, SnittPerOrder FROM FörsäljningPerKanal")
            .ToListAsync();
        var perForfattare = await db.Database
            .SqlQuery<AuthorReportRow>($"SELECT Namn, Ålder, Titlar, Lagervärde FROM TitlarPerFörfattare")
            .ToListAsync();

        var intakter = rows.Sum(r => r.Summa);
        var antalOrdrar = rows.Select(r => r.OrderId).Distinct().Count();

        // De senaste 12 månaderna, även månader utan försäljning
        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
        var months = Enumerable.Range(0, 12).Select(i => first.AddMonths(i))
            .Select(m => (Label: m.ToString("MMM yy"),
                          Value: rows.Where(r => r.Orderdatum.Year == m.Year && r.Orderdatum.Month == m.Month).Sum(r => r.Summa)))
            .ToList();

        var perButik = rows.GroupBy(r => r.Butik)
            .Select(g => (Label: g.Key, Value: g.Sum(r => r.Summa)))
            .OrderByDescending(x => x.Value).ToList();

        var topp = rows.GroupBy(r => r.Titel)
            .Select(g => new { Titel = g.Key, Antal = g.Sum(r => r.Antal), Intakt = g.Sum(r => r.Summa) })
            .OrderByDescending(x => x.Antal).ThenByDescending(x => x.Intakt).Take(10)
            .Select((x, i) => new TopBook(i + 1, x.Titel, x.Antal, x.Intakt))
            .ToList();

        return new SalesReport(
            intakter, antalOrdrar, rows.Sum(r => r.Antal),
            antalOrdrar == 0 ? 0 : intakter / antalOrdrar,
            Bars(months, MonthBarMax), Bars(perButik, RowBarMax), topp,
            perKanal, perForfattare.OrderByDescending(a => a.Lagervärde ?? 0).ToList());
    }

    private static List<ReportBar> Bars(List<(string Label, decimal Value)> data, double maxPx)
    {
        var max = data.Count == 0 ? 0 : data.Max(d => d.Value);
        return data.Select(d => new ReportBar(d.Label, d.Value, max == 0 ? 0 : (double)(d.Value / max) * maxPx)).ToList();
    }
}
