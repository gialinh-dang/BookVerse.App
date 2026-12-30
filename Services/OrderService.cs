using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

public record CheckoutLine(string Isbn, int Antal);

public record CheckoutInput(int KundId, int ButikId, IReadOnlyList<CheckoutLine> Rader,
                            string Betalningsmetod, string Transportor, string Adress, string Postnummer, string Stad);

/// <summary>Ordrar: kassa, listor och statusändringar.</summary>
public class OrderService
{
    /// <summary>Vilka butiker har ALLA böcker i varukorgen i tillräckligt antal?</summary>
    public async Task<List<int>> GetStoresThatCanDeliverAsync(IReadOnlyList<CheckoutLine> rader)
    {
        await using var db = new BookVerseContext();
        var isbns = rader.Select(r => r.Isbn).ToList();
        var saldon = await db.LagerSaldon.AsNoTracking().Where(l => isbns.Contains(l.Isbn)).ToListAsync();

        return saldon.Select(s => s.ButikId).Distinct()
            .Where(butik => rader.All(r => saldon.Any(s => s.ButikId == butik && s.Isbn == r.Isbn && s.Antal >= r.Antal)))
            .ToList();
    }

    /// <summary>
    /// Lägger en onlineorder i EN transaktion: kontrollerar lager, skapar Ordrar, OrderDetaljer,
    /// Betalningar och Leveranser och minskar LagerSaldo. Går något fel sparas ingenting.
    /// </summary>
    public async Task<int> PlaceOrderAsync(CheckoutInput input)
    {
        if (input.Rader.Count == 0) throw new InvalidOperationException("Varukorgen är tom.");

        await using var db = new BookVerseContext();
        await using var tx = await db.Database.BeginTransactionAsync();

        var isbns = input.Rader.Select(r => r.Isbn).ToList();
        var books = await db.Bocker.Where(b => isbns.Contains(b.Isbn13)).ToDictionaryAsync(b => b.Isbn13);
        var lager = await db.LagerSaldon.Where(l => l.ButikId == input.ButikId && isbns.Contains(l.Isbn))
                                        .ToDictionaryAsync(l => l.Isbn);

        var saknas = new List<string>();
        foreach (var r in input.Rader)
        {
            if (!books.ContainsKey(r.Isbn))
                throw new InvalidOperationException("En bok i varukorgen finns inte längre i sortimentet.");
            var iLager = lager.TryGetValue(r.Isbn, out var s) ? s.Antal : 0;
            if (iLager < r.Antal) saknas.Add($"{books[r.Isbn].Titel} (finns {iLager} st)");
        }
        if (saknas.Count > 0)
            throw new InvalidOperationException(
                "Butiken har inte tillräckligt i lager:\n• " + string.Join("\n• ", saknas) +
                "\n\nVälj en annan butik eller minska antalet.");

        // Klarna (faktura) betalas senare, kort och Swish dras direkt.
        var betald = input.Betalningsmetod != DbValues.Klarna;

        var order = new Order
        {
            KundId = input.KundId,
            ButikId = input.ButikId,
            Orderdatum = DateTime.Now,
            Ordertyp = DbValues.Online,
            Orderstatus = betald ? DbValues.StatusBekraftad : DbValues.StatusSkapad
        };

        foreach (var r in input.Rader)
        {
            order.Rader.Add(new OrderDetalj { Isbn = r.Isbn, Antal = r.Antal, Styckpris = books[r.Isbn].Pris });
            lager[r.Isbn].Antal -= r.Antal;
        }

        order.Betalningar.Add(new Betalning
        {
            Betalningsmetod = input.Betalningsmetod,
            Belopp = order.Rader.Sum(r => r.Antal * r.Styckpris),
            Betalningsdatum = betald ? DateTime.Now : null,
            Betalningsstatus = betald ? DbValues.BetalningGenomford : DbValues.BetalningVantar,
            Referensnummer = $"BV-{DateTime.Now:yyMMddHHmmssfff}"
        });

        order.Leverans = new Leverans
        {
            Transportor = input.Transportor,
            Leveransadress = input.Adress.Trim(),
            Postnummer = input.Postnummer,
            Stad = input.Stad.Trim(),
            Leveransstatus = DbValues.LeveransForbereds
        };

        db.Ordrar.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return order.Id;
    }

    public async Task<List<Order>> GetForCustomerAsync(int kundId)
    {
        await using var db = new BookVerseContext();
        return await FullOrders(db).Where(o => o.KundId == kundId)
                                   .OrderByDescending(o => o.Orderdatum).ToListAsync();
    }

    public async Task<List<Order>> GetAllAsync()
    {
        await using var db = new BookVerseContext();
        return await FullOrders(db).OrderByDescending(o => o.Orderdatum).ToListAsync();
    }

    /// <summary>
    /// Ändrar orderstatus och håller betalning, leverans och lager i takt:
    /// Skickad/Slutförd fyller i leveransdatum, Avbruten lägger tillbaka böckerna i lager
    /// och återbetalar en genomförd betalning.
    /// </summary>
    public async Task UpdateStatusAsync(int orderId, string status)
    {
        await using var db = new BookVerseContext();
        await using var tx = await db.Database.BeginTransactionAsync();

        var o = await db.Ordrar.Include(x => x.Rader).Include(x => x.Leverans).Include(x => x.Betalningar)
                    .FirstOrDefaultAsync(x => x.Id == orderId)
                ?? throw new InvalidOperationException("Ordern finns inte längre.");

        var old = o.Orderstatus;
        if (old == status) return;
        if (old is DbValues.StatusAvbruten or DbValues.StatusSlutford)
            throw new InvalidOperationException($"En order med status {old} kan inte ändras.");

        var betalning = o.Betalningar.OrderByDescending(b => b.Id).FirstOrDefault();

        if (status == DbValues.StatusAvbruten)
        {
            if (old == DbValues.StatusSkickad)
                throw new InvalidOperationException("En order som redan har skickats kan inte avbrytas.");

            foreach (var r in o.Rader)
            {
                var saldo = await db.LagerSaldon.FindAsync(o.ButikId, r.Isbn);
                if (saldo is null) db.LagerSaldon.Add(new LagerSaldo { ButikId = o.ButikId, Isbn = r.Isbn, Antal = r.Antal });
                else saldo.Antal += r.Antal;
            }

            if (betalning is not null)
                betalning.Betalningsstatus = betalning.Betalningsstatus == DbValues.BetalningGenomford
                    ? DbValues.BetalningAterbetald
                    : DbValues.BetalningMisslyckad;
        }

        if (o.Leverans is not null)
        {
            if (status is DbValues.StatusSkickad or DbValues.StatusSlutford && o.Leverans.SkickadDatum is null)
            {
                o.Leverans.SkickadDatum = DateTime.Now;
                o.Leverans.Sparningsnummer ??= $"BV{o.Id:D6}SE";
                o.Leverans.Leveransstatus = DbValues.LeveransSkickad;
            }
            if (status == DbValues.StatusSlutford)
            {
                o.Leverans.LevereradDatum ??= DateTime.Now;
                o.Leverans.Leveransstatus = DbValues.LeveransLevererad;
            }
        }

        // En slutförd order är betald (t.ex. Klarna-faktura som betalats).
        if (status == DbValues.StatusSlutford && betalning is { Betalningsstatus: DbValues.BetalningVantar })
        {
            betalning.Betalningsstatus = DbValues.BetalningGenomford;
            betalning.Betalningsdatum ??= DateTime.Now;
        }

        o.Orderstatus = status;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static IQueryable<Order> FullOrders(BookVerseContext db) =>
        db.Ordrar.AsNoTracking()
            .Include(o => o.Kund)
            .Include(o => o.Butik)
            .Include(o => o.Rader).ThenInclude(r => r.Bok)
            .Include(o => o.Betalningar)
            .Include(o => o.Leverans)
            .AsSplitQuery();
}
