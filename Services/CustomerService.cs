using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

public record CustomerInput(int Id, string Fornamn, string Efternamn, string Epost, string? Telefon);

/// <summary>CRUD mot tabellen Kunder.</summary>
public class CustomerService
{
    public async Task<Kund?> FindByEmailAsync(string epost)
    {
        await using var db = new BookVerseContext();
        var e = epost.Trim();
        return await db.Kunder.AsNoTracking().FirstOrDefaultAsync(k => k.Epost == e);
    }

    public async Task<List<Kund>> GetAllSimpleAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Kunder.AsNoTracking().OrderBy(k => k.Efternamn).ThenBy(k => k.Fornamn).ToListAsync();
    }

    public async Task<List<CustomerRow>> GetAllAsync()
    {
        await using var db = new BookVerseContext();
        var rows = await db.Kunder.AsNoTracking()
            .OrderBy(k => k.Efternamn).ThenBy(k => k.Fornamn)
            .Select(k => new
            {
                Kund = k,
                Antal = k.Ordrar.Count(),
                Summa = k.Ordrar.Where(o => o.Orderstatus != DbValues.StatusAvbruten)
                                .SelectMany(o => o.Rader)
                                .Sum(r => (decimal?)(r.Antal * r.Styckpris)) ?? 0m
            })
            .ToListAsync();

        return rows.Select(r => new CustomerRow(r.Kund, r.Antal, r.Summa)).ToList();
    }

    public async Task<Kund> RegisterAsync(CustomerInput input)
    {
        await using var db = new BookVerseContext();
        var epost = input.Epost.Trim();
        if (await db.Kunder.AnyAsync(k => k.Epost == epost))
            throw new InvalidOperationException("Det finns redan ett konto med den e-postadressen.");

        var kund = new Kund { Registreringsdatum = DateTime.Now };
        Apply(kund, input);
        db.Kunder.Add(kund);
        await db.SaveChangesAsync();
        return kund;
    }

    public async Task<Kund> UpdateAsync(CustomerInput input)
    {
        await using var db = new BookVerseContext();
        var kund = await db.Kunder.FindAsync(input.Id)
                   ?? throw new InvalidOperationException("Kunden finns inte längre.");

        var epost = input.Epost.Trim();
        if (await db.Kunder.AnyAsync(k => k.Epost == epost && k.Id != input.Id))
            throw new InvalidOperationException("En annan kund använder redan den e-postadressen.");

        Apply(kund, input);
        await db.SaveChangesAsync();
        return kund;
    }

    /// <summary>Kunder med ordrar tas inte bort – orderhistoriken ska finnas kvar.</summary>
    public async Task DeleteAsync(int id)
    {
        await using var db = new BookVerseContext();
        var kund = await db.Kunder.Include(k => k.Ordrar).FirstOrDefaultAsync(k => k.Id == id);
        if (kund is null) return;
        if (kund.Ordrar.Count > 0)
            throw new InvalidOperationException(
                $"{kund.FullName} har {kund.Ordrar.Count} order(s) och kan inte tas bort, eftersom orderhistoriken måste sparas.");

        db.Kunder.Remove(kund);
        await db.SaveChangesAsync();
    }

    private static void Apply(Kund k, CustomerInput i)
    {
        k.Fornamn = i.Fornamn.Trim();
        k.Efternamn = i.Efternamn.Trim();
        k.Epost = i.Epost.Trim();
        k.Telefon = string.IsNullOrWhiteSpace(i.Telefon) ? null : i.Telefon.Trim();
    }
}
