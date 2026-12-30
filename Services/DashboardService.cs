using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Nyckeltal till administrationens översikt.</summary>
public class DashboardService
{
    public const int LowStockLimit = 3;

    public async Task<DashboardStats> GetStatsAsync()
    {
        await using var db = new BookVerseContext();

        var antalTitlar = await db.Bocker.CountAsync();
        var antalForfattare = await db.Forfattare.CountAsync();
        var antalButiker = await db.Butiker.CountAsync();
        var totaltExemplar = await db.LagerSaldon.SumAsync(l => (int?)l.Antal) ?? 0;
        var totaltVarde = await db.LagerSaldon.SumAsync(l => (decimal?)(l.Antal * l.Bok!.Pris)) ?? 0m;

        var forsaljning = await db.OrderDetaljer
            .Where(r => r.Order!.Orderstatus != DbValues.StatusAvbruten)
            .SumAsync(r => (decimal?)(r.Antal * r.Styckpris)) ?? 0m;
        var antalOrdrar = await db.Ordrar.CountAsync(o => o.Orderstatus != DbValues.StatusAvbruten);
        var antalKunder = await db.Kunder.CountAsync();
        var aktiva = await db.Ordrar.CountAsync(o =>
            o.Orderstatus != DbValues.StatusSlutford && o.Orderstatus != DbValues.StatusAvbruten);

        var butiker = await db.Butiker.AsNoTracking()
            .OrderBy(b => b.Butiksnamn)
            .Select(b => new StoreSummary(b.Butiksnamn, b.Stad, b.LagerSaldon.Count(),
                b.LagerSaldon.Sum(l => (int?)l.Antal) ?? 0,
                b.LagerSaldon.Sum(l => (decimal?)(l.Antal * l.Bok!.Pris)) ?? 0m))
            .ToListAsync();

        var lagt = await db.LagerSaldon.AsNoTracking()
            .Where(l => l.Antal <= LowStockLimit)
            .OrderBy(l => l.Antal).ThenBy(l => l.Bok!.Titel)
            .Select(l => new LowStockItem(l.Bok!.Titel, l.Butik!.Butiksnamn, l.Antal))
            .Take(8)
            .ToListAsync();

        var senaste = await db.Ordrar.AsNoTracking()
            .OrderByDescending(o => o.Orderdatum).Take(6)
            .Select(o => new RecentOrder(o.Id, o.Orderdatum,
                o.Kund != null ? o.Kund.Fornamn + " " + o.Kund.Efternamn : "Butikskund",
                o.Ordertyp, o.Orderstatus,
                o.Rader.Sum(r => (decimal?)(r.Antal * r.Styckpris)) ?? 0m))
            .ToListAsync();

        return new DashboardStats(antalTitlar, antalForfattare, antalButiker, totaltExemplar, totaltVarde,
            forsaljning, antalOrdrar, antalKunder, aktiva, butiker, lagt, senaste);
    }
}
