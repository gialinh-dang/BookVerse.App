using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Data;

/// <summary>
/// DbContext för den befintliga databasen BookVerseDB (database first).
/// Klasserna har C#-vänliga namn utan å/ä/ö, och mappas här mot de riktiga
/// tabell- och kolumnnamnen i databasen.
///
/// Varje databasoperation i appen skapar en ny, kortlivad context:
///     await using var db = new BookVerseContext();
/// Det undviker gammal cachad data och problem med change tracking.
/// </summary>
public partial class BookVerseContext : DbContext
{
    public DbSet<Bok> Bocker => Set<Bok>();
    public DbSet<Forfattare> Forfattare => Set<Forfattare>();
    public DbSet<Forlag> Forlag => Set<Forlag>();
    public DbSet<Kategori> Kategorier => Set<Kategori>();
    public DbSet<Butik> Butiker => Set<Butik>();
    public DbSet<LagerSaldo> LagerSaldon => Set<LagerSaldo>();

    public BookVerseContext() { }

    public BookVerseContext(DbContextOptions<BookVerseContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(AppConfig.ConnectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bok>(e =>
        {
            e.ToTable("Böcker");
            e.HasKey(b => b.Isbn13);

            e.Property(b => b.Isbn13).HasColumnName("ISBN13").HasMaxLength(13).IsFixedLength().IsUnicode(false);
            e.Property(b => b.Titel).HasMaxLength(250);
            e.Property(b => b.Sprak).HasColumnName("Språk").HasMaxLength(50);
            e.Property(b => b.Pris).HasColumnType("decimal(10,2)");
            e.Property(b => b.Utgivningsdatum).HasColumnType("date");
            e.Property(b => b.ForlagId).HasColumnName("FörlagID");
            e.Property(b => b.KategoriId).HasColumnName("KategoriID");
            e.Property(b => b.Format).HasMaxLength(30);
            e.Property(b => b.Beskrivning).HasMaxLength(2000);
            e.Property(b => b.CoverImageUrl).HasMaxLength(500);

            e.HasOne(b => b.Forlag)
                .WithMany(f => f.Bocker)
                .HasForeignKey(b => b.ForlagId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(b => b.Kategori)
                .WithMany(k => k.Bocker)
                .HasForeignKey(b => b.KategoriId)
                .OnDelete(DeleteBehavior.Restrict);

            // Många-till-många: Böcker <-> Författare via BokFörfattare(ISBN, FörfattareID)
            e.HasMany(b => b.Forfattare)
                .WithMany(f => f.Bocker)
                .UsingEntity<Dictionary<string, object>>(
                    "BokFörfattare",
                    right => right.HasOne<Forfattare>().WithMany()
                        .HasForeignKey("FörfattareID")
                        .OnDelete(DeleteBehavior.ClientCascade),
                    left => left.HasOne<Bok>().WithMany()
                        .HasForeignKey("ISBN")
                        .OnDelete(DeleteBehavior.ClientCascade),
                    join =>
                    {
                        join.ToTable("BokFörfattare");
                        join.HasKey("ISBN", "FörfattareID");
                        join.Property<string>("ISBN").HasMaxLength(13).IsFixedLength().IsUnicode(false);
                    });
        });

        modelBuilder.Entity<Forfattare>(e =>
        {
            e.ToTable("Författare");
            e.HasKey(f => f.Id);
            e.Property(f => f.Id).HasColumnName("ID");
            e.Property(f => f.Fornamn).HasColumnName("Förnamn").HasMaxLength(100);
            e.Property(f => f.Efternamn).HasMaxLength(100);
            e.Property(f => f.Fodelsedatum).HasColumnName("Födelsedatum").HasColumnType("date");
            e.Property(f => f.Dodsdatum).HasColumnName("Dödsdatum").HasColumnType("date");
        });

        modelBuilder.Entity<Forlag>(e =>
        {
            e.ToTable("Förlag");
            e.HasKey(f => f.Id);
            e.Property(f => f.Id).HasColumnName("ID");
            e.Property(f => f.Namn).HasMaxLength(150);
            e.Property(f => f.Land).HasMaxLength(100);
            e.Property(f => f.Webbplats).HasMaxLength(500);
            e.Property(f => f.Epost).HasMaxLength(254);
        });

        modelBuilder.Entity<Kategori>(e =>
        {
            e.ToTable("Kategorier");
            e.HasKey(k => k.Id);
            e.Property(k => k.Id).HasColumnName("ID");
            e.Property(k => k.Namn).HasMaxLength(100);
            e.Property(k => k.Beskrivning).HasMaxLength(500);
        });

        modelBuilder.Entity<Butik>(e =>
        {
            e.ToTable("Butiker");
            e.HasKey(b => b.Id);
            e.Property(b => b.Id).HasColumnName("ID");
            e.Property(b => b.Butiksnamn).HasMaxLength(150);
            e.Property(b => b.Gatuadress).HasMaxLength(200);
            e.Property(b => b.Postnummer).HasMaxLength(5).IsFixedLength().IsUnicode(false);
            e.Property(b => b.Stad).HasMaxLength(100);
            e.Property(b => b.Land).HasMaxLength(50);
            e.Property(b => b.Telefon).HasMaxLength(25).IsUnicode(false);
            e.Property(b => b.Epost).HasMaxLength(254);
        });

        modelBuilder.Entity<LagerSaldo>(e =>
        {
            e.ToTable("LagerSaldo");
            e.HasKey(l => new { l.ButikId, l.Isbn });
            e.Property(l => l.ButikId).HasColumnName("ButikID");
            e.Property(l => l.Isbn).HasColumnName("ISBN").HasMaxLength(13).IsFixedLength().IsUnicode(false);

            e.HasOne(l => l.Butik)
                .WithMany(b => b.LagerSaldon)
                .HasForeignKey(l => l.ButikId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(l => l.Bok)
                .WithMany(b => b.LagerSaldon)
                .HasForeignKey(l => l.Isbn)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Kunder, Ordrar, OrderDetaljer, Betalningar, Leveranser (se BookVerseContext.Sales.cs)
        ConfigureSales(modelBuilder);

        // Anställda och Personalkonton (se BookVerseContext.Staff.cs)
        ConfigureStaff(modelBuilder);
    }
}
