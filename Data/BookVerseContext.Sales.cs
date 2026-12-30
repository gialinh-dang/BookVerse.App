using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Data;

/// <summary>
/// Mappning för försäljningstabellerna i BookVerseDB:
/// Kunder, Ordrar, OrderDetaljer, Betalningar och Leveranser.
/// </summary>
public partial class BookVerseContext
{
    public DbSet<Kund> Kunder => Set<Kund>();
    public DbSet<Order> Ordrar => Set<Order>();
    public DbSet<OrderDetalj> OrderDetaljer => Set<OrderDetalj>();
    public DbSet<Betalning> Betalningar => Set<Betalning>();
    public DbSet<Leverans> Leveranser => Set<Leverans>();

    private static void ConfigureSales(ModelBuilder mb)
    {
        mb.Entity<Kund>(e =>
        {
            e.ToTable("Kunder");
            e.HasKey(k => k.Id);
            e.Property(k => k.Id).HasColumnName("ID");
            e.Property(k => k.Fornamn).HasColumnName("Förnamn").HasMaxLength(100);
            e.Property(k => k.Efternamn).HasMaxLength(100);
            e.Property(k => k.Epost).HasMaxLength(254);
            e.Property(k => k.Telefon).HasMaxLength(25).IsUnicode(false);
        });

        mb.Entity<Order>(e =>
        {
            e.ToTable("Ordrar");
            e.HasKey(o => o.Id);
            e.Property(o => o.Id).HasColumnName("ID");
            e.Property(o => o.KundId).HasColumnName("KundID");
            e.Property(o => o.ButikId).HasColumnName("ButikID");
            e.Property(o => o.Ordertyp).HasMaxLength(20);
            e.Property(o => o.Orderstatus).HasMaxLength(30);

            e.HasOne(o => o.Kund).WithMany(k => k.Ordrar).HasForeignKey(o => o.KundId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Butik).WithMany().HasForeignKey(o => o.ButikId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Leverans).WithOne(l => l.Order).HasForeignKey<Leverans>(l => l.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<OrderDetalj>(e =>
        {
            e.ToTable("OrderDetaljer");
            e.HasKey(r => new { r.OrderId, r.Isbn });
            e.Property(r => r.OrderId).HasColumnName("OrderID");
            e.Property(r => r.Isbn).HasColumnName("ISBN").HasMaxLength(13).IsFixedLength().IsUnicode(false);
            e.Property(r => r.Styckpris).HasColumnType("decimal(10,2)");

            e.HasOne(r => r.Order).WithMany(o => o.Rader).HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Bok).WithMany().HasForeignKey(r => r.Isbn).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Betalning>(e =>
        {
            e.ToTable("Betalningar");
            e.HasKey(b => b.Id);
            e.Property(b => b.Id).HasColumnName("ID");
            e.Property(b => b.OrderId).HasColumnName("OrderID");
            e.Property(b => b.Betalningsmetod).HasMaxLength(30);
            e.Property(b => b.Belopp).HasColumnType("decimal(10,2)");
            e.Property(b => b.Betalningsstatus).HasMaxLength(30);
            e.Property(b => b.Referensnummer).HasMaxLength(100);
            e.HasOne(b => b.Order).WithMany(o => o.Betalningar).HasForeignKey(b => b.OrderId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Leverans>(e =>
        {
            e.ToTable("Leveranser");
            e.HasKey(l => l.Id);
            e.Property(l => l.Id).HasColumnName("ID");
            e.Property(l => l.OrderId).HasColumnName("OrderID");
            e.Property(l => l.Transportor).HasColumnName("Transportör").HasMaxLength(100);
            e.Property(l => l.Sparningsnummer).HasColumnName("Spårningsnummer").HasMaxLength(100);
            e.Property(l => l.Leveransadress).HasMaxLength(200);
            e.Property(l => l.Postnummer).HasMaxLength(5).IsFixedLength().IsUnicode(false);
            e.Property(l => l.Stad).HasMaxLength(100);
            e.Property(l => l.Leveransstatus).HasMaxLength(30);
        });
    }
}
