# BookVerse — The Heritage Library

En WPF-app (.NET 10, MVVM) för bokhandelskedjan **BookVerse**, byggd med **Entity Framework Core 10** mot databasen `BookVerseDB` från Labb 1.

Labb 2 i kursen *Databaser*. Förslag 1: app för administration av en bokhandel. Appen uppfyller G- och VG-kraven. Utöver förslaget har den en kundbutik som använder resten av databasen: kunder, ordrar, betalningar och leveranser.

Appen har två delar. Man växlar mellan dem med länken **Personal & administration** i butikens toppmeny och med **Till bokhandeln** i administrationens sidomeny.

---

## Del 1 – Kundbutik

| Sida | Innehåll | Tabeller |
|---|---|---|
| **1. Startsida** | Hero, utvalda nyheter i lager, kategorier, populära författare, om BookVerse och butikerna | Böcker, Kategorier, Författare, Butiker, LagerSaldo |
| **2. Boksamling** | Alla böcker som kort. Sök på titel, författare eller ISBN. Filtrera på språk, kategori, pris och "bara i lager". Sortera. | Böcker, BokFörfattare, Kategorier, LagerSaldo |
| **3. Bokdetaljer** | Beskrivning, förlag, antal sidor, format, utgivningsdatum, författare och lagerstatus per butik. Lägg i varukorgen. | Böcker, Förlag, Kategorier, Författare, LagerSaldo, Butiker |
| **4. Varukorg** | Antal, totalsumma, val av butik (appen visar vilka butiker som har allt i lager), adress, transportör och betalning. Beställningen sparas i **en transaktion**. | Ordrar, OrderDetaljer, Betalningar, Leveranser, LagerSaldo |
| **5. Mitt konto** | Logga in med e-post eller skapa konto, redigera uppgifter, köphistorik, betalningsstatus och orderspårning steg för steg | Kunder, Ordrar, Betalningar, Leveranser |

## Del 2 – Administration

| Sida | Innehåll |
|---|---|
| **1. Översikt** | Försäljning, ordrar, kunder, lagervärde, senaste ordrar, butiker och böcker med lågt lager |
| **2. Bokhantering** *(VG)* | Fliken **Titlar**: lägg till, redigera och ta bort titlar med all data (ISBN, titel, språk, format, pris, sidor, utgivningsdatum, förlag, kategori, beskrivning) och välj en eller flera befintliga författare. Fliken **Författare**: lägg till, redigera och ta bort författare. |
| **3. Lager** *(G)* | Välj butik och se lagersaldot. Lägg till böcker ur sortimentet, justera med − / +, ta bort från butiken. **Flytta exemplar mellan butiker** med den lagrade proceduren `FlyttaBok`. |
| **4. Ordrar** | Filtrera på status, typ och sökord. Se rader, betalning och leverans. Ändra orderstatus: Skickad ger spårningsnummer och datum, Avbruten lägger tillbaka böckerna i lager och återbetalar. |
| **5. Kunder** | Lista, sök, lägg till, redigera och ta bort kunder. Kunder med ordrar skyddas. |
| **6. Försäljningsrapport** | Intäkter per månad och butik, topplista, samt databasvyerna `FörsäljningPerKanal` och `TitlarPerFörfattare` |

### Hur kraven uppfylls

| Krav | Var |
|---|---|
| CRUD med EF Core | Lager (LagerSaldo), Bokhantering (Böcker, BokFörfattare, Författare), Kunder, Ordrar (skapas i kassan, uppdateras i admin) |
| Minst 2 tabeller med relationer | 12 tabeller används, bland annat många-till-många Böcker ↔ Författare |
| Lägga till böcker i butik ur befintligt sortiment (G) | Lager → "Lägg till i butiken" |
| Nya titlar med befintliga författare, nya författare, redigera/ta bort (VG) | Bokhantering |
| All databaskommunikation asynkron (VG) | Alla services använder `ToListAsync`, `FindAsync`, `SaveChangesAsync` och `ExecuteSqlInterpolatedAsync`. Kommandona körs via `AsyncRelayCommand`, och en laddningsindikator visas medan data hämtas. |
| Kvalitet (VG) | Validering i alla formulär, bekräftelse före borttagning, transaktioner, begripliga felmeddelanden och en genomgående design |

---

## Kom igång

### 1. Krav
- Windows med **.NET 10 SDK**
- **Visual Studio 2022** (17.8 eller senare) med *.NET desktop development*
- **SQL Server** och **SQL Server Management Studio (SSMS)**
- *(Valfritt)* typsnittet *Cormorant Garamond* för rubrikerna. Utan det används Georgia.

### 2. Återställ databasen
Backupen ligger i `database/BookVerseDB.bak`.

- **I SSMS:** högerklicka på *Databases* → **Restore Database…** → *Device* → välj `BookVerseDB.bak` → OK.
- **Med skript:** öppna `database/restore-database.sql`, ändra sökvägen till `.bak`-filen och kör skriptet.

> ⚠️ Backupen är gjord i SQL Server 2025 och kan inte återställas på en äldre version. Kör du en äldre version, använd `database/BookVerseDB-script.sql` (schema + data) i stället.

### 3. Connection string
Den finns i `appsettings.json`:
```json
"BookVerseDB": "Server=localhost;Database=BookVerseDB;Trusted_Connection=True;TrustServerCertificate=True;"
```
Har du en namngiven instans, ändra `Server`, t.ex. till `localhost\\SQLEXPRESS`.

### 4. Kör appen
Öppna `BookVerse.App.slnx` i Visual Studio och tryck **F5**. Från terminalen fungerar `dotnet run`.

---

## Så testar du appen

**Kundbutik**
1. Startsidan laddas. Klicka på en kategori eller en författare för att komma till en filtrerad boksamling.
2. I **Böcker**: sök, filtrera och sortera. Klicka på ett omslag för att se bokdetaljerna och lagret per butik.
3. Lägg några böcker i varukorgen och öppna **Varukorg**.
4. Gå till **Mitt konto** och skapa ett konto (eller logga in med e-posten till en befintlig kund).
5. Fyll i adressen och slutför beställningen. Ordern visas sedan under **Mitt konto**, med spårningssteg.

**Administration** (länken *Personal & administration*)
1. **Översikt**: den nya ordern syns under *Senaste ordrar*.
2. **Ordrar**: välj ordern och ändra status till *Skickad* och sedan *Slutförd*. Gå tillbaka till butiken: spårningen har uppdaterats.
3. **Lager**: välj butik, lägg till en bok, använd − / +, och flytta exemplar till en annan butik (FlyttaBok).
4. **Bokhantering**: skapa en författare, skapa sedan en titel med den författaren, redigera titeln och ta bort den.
5. **Kunder**: redigera en kund. Prova att ta bort en kund som har ordrar.
6. **Försäljningsrapport**: diagram, topplista och de två databasvyerna.

---

## Arkitektur

```
BookVerse.App
├── Data/          BookVerseContext (+ .Sales.cs) – mappning mot tabellerna, AppConfig
├── Models/        Entiteter (Bok, Forfattare, Kund, Order, Betalning, Leverans …) och DbValues
├── Services/      All databaslogik, async: Catalog, Customer, Order, Inventory, Book, Author, Report, Dashboard
├── ViewModels/
│   ├── Store/     Del 1: CustomerShell, Home, Collection, BookDetails, Cart, Account
│   └── Admin/     Del 2: AdminShell, Dashboard, BookManagement, Books, Authors, Inventory, Orders, Customers, SalesReport
├── Views/
│   ├── Store/     XAML för Del 1
│   └── Admin/     XAML för Del 2
├── Commands/      RelayCommand, AsyncRelayCommand
├── Converters/    Värdekonverterare
└── Themes/        Heritage.xaml (färger och kontroller), Store.xaml (butikens stilar och bokkort)
```

- **Database first:** databasen fanns redan från Labb 1. Klasserna har namn utan å/ä/ö och mappas mot de riktiga tabell- och kolumnnamnen i `OnModelCreating`.
- **Kortlivad DbContext:** varje operation skapar en ny context (`await using var db = new BookVerseContext();`).
- **Transaktioner:** en beställning skapar order, rader, betalning och leverans och minskar lagret, allt i en transaktion. Statusändringar körs också i transaktion.
- **Lagrad procedur och vyer:** `FlyttaBok` anropas med `ExecuteSqlInterpolatedAsync`. `FörsäljningPerKanal` och `TitlarPerFörfattare` läses med `Database.SqlQuery<T>`.

## Värden som måste matcha databasen
`Models/DbValues.cs` och `Models/BookFormats.cs` innehåller de värden som CHECK-villkoren tillåter: format, orderstatus, betalningsmetod och -status, leveransstatus. Kontrollera dem vid behov:
```sql
SELECT name, definition FROM sys.check_constraints ORDER BY name;
```

## Kända begränsningar
- Inloggning sker med e-post utan lösenord, eftersom tabellen `Kunder` saknar lösenordskolumn. Det är en demo, och ingen riktig betalning görs.
- ISBN är primärnyckel och kan inte ändras efter att boken har skapats.
- Böcker och kunder som förekommer i ordrar kan inte tas bort, så att orderhistoriken bevaras.
