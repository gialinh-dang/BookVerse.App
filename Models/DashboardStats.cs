namespace BookVerse.App.Models;

public record StoreSummary(string Butiksnamn, string Stad, int AntalTitlar, int AntalExemplar, decimal Lagervarde);
public record LowStockItem(string Titel, string Butiksnamn, int Antal);
public record RecentOrder(int Id, DateTime Datum, string Kund, string Typ, string Status, decimal Belopp);

public record DashboardStats(
    int AntalTitlar, int AntalForfattare, int AntalButiker, int TotaltExemplar, decimal TotaltLagervarde,
    decimal TotalForsaljning, int AntalOrdrar, int AntalKunder, int AktivaOrdrar,
    List<StoreSummary> Butiker, List<LowStockItem> LagtLager, List<RecentOrder> SenasteOrdrar);

public record ReportBar(string Etikett, decimal Varde, double Langd);
public record TopBook(int Placering, string Titel, int Antal, decimal Intakt);

/// <summary>En rad ur vyn FörsäljningPerKanal (Labb 1).</summary>
public class ChannelRow
{
    public string Ordertyp { get; set; } = string.Empty;
    public int? AntalOrdrar { get; set; }
    public int? SåldaBöcker { get; set; }
    public decimal? Intäkter { get; set; }
    public decimal? SnittPerOrder { get; set; }
}

/// <summary>En rad ur vyn TitlarPerFörfattare (Labb 1).</summary>
public class AuthorReportRow
{
    public string? Namn { get; set; }
    public int? Ålder { get; set; }
    public int? Titlar { get; set; }
    public decimal? Lagervärde { get; set; }
}

public record SalesReport(decimal Intakter, int AntalOrdrar, int SaldaBocker, decimal SnittPerOrder,
    List<ReportBar> PerManad, List<ReportBar> PerButik, List<TopBook> Topplista,
    List<ChannelRow> PerKanal, List<AuthorReportRow> PerForfattare);
