using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Data;

/// <summary>Mappning för personal: Anställda (Labb 1) och Personalkonton (ny tabell för inloggning).</summary>
public partial class BookVerseContext
{
    public DbSet<Anstalld> Anstallda => Set<Anstalld>();
    public DbSet<Personalkonto> Personalkonton => Set<Personalkonto>();

    private static void ConfigureStaff(ModelBuilder mb)
    {
        mb.Entity<Anstalld>(e =>
        {
            e.ToTable("Anställda");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("ID");
            e.Property(a => a.ButikId).HasColumnName("ButikID");
            e.Property(a => a.Fornamn).HasColumnName("Förnamn");
            e.Ignore(a => a.FullName);

            e.HasOne(a => a.Butik)
                .WithMany()
                .HasForeignKey(a => a.ButikId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Personalkonto>(e =>
        {
            e.ToTable("Personalkonton");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("ID");
            e.Property(p => p.AnstalldId).HasColumnName("AnställdID");
            e.Property(p => p.Kontonamn).HasMaxLength(50);
            e.Property(p => p.LosenordHash).HasColumnName("LösenordHash").HasMaxLength(32);
            e.Property(p => p.Salt).HasMaxLength(16);
            e.Property(p => p.Roll).HasMaxLength(20);
            e.Property(p => p.SenastInloggad).HasColumnType("datetime2(0)");

            e.HasOne(p => p.Anstalld)
                .WithOne()
                .HasForeignKey<Personalkonto>(p => p.AnstalldId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
