# BookVerse

Labb 2 i kursen Databaser, förslag 1: en app för en bokhandel. Appen är byggd i WPF (.NET 10) med Entity Framework Core och använder databasen BookVerseDB från Labb 1.

Utöver det som förslaget kräver finns också en kundbutik. Den använder mer av databasen, alltså kunder, ordrar, betalningar och leveranser, och inte bara lagret.

## Vad appen gör

Appen har två delar: en butik för kunder och en administrationsdel för personalen.

### Butiken

När appen startar hamnar man på startsidan. Där finns nyheter som går att köpa, kategorier och några populära författare. Omslagen hämtas från Open Library via bokens ISBN, och länken sparas i databasen så att det bara behöver göras en gång.

Varje butik (Göteborg, Malmö och Stockholm) har en egen sida med adress och kontaktuppgifter. Där ser man vilka böcker just den butiken har och hur många exemplar som finns. Man kan söka, filtrera och lägga böcker i varukorgen direkt därifrån.

Under "Böcker" finns hela sortimentet. Man kan söka på titel, författare eller ISBN och filtrera på språk, kategori, pris och om boken finns i lager.

Klickar man på en bok kommer man till en detaljsida. Där visas pris och köpknapp överst och under det en sammanfattning med ISBN, kategori, språk, format och lagerstatus. Längst ner ser man hur många exemplar som finns i varje butik.

I varukorgen väljer man butik, adress, leveranssätt och betalning. Om något saknas visas en lista med vad som är fel innan beställningen skickas. Själva beställningen sparas i en transaktion. Ordern, orderraderna, betalningen och leveransen skapas och lagret minskas, och går något fel sparas ingenting.

Under "Mitt konto" kan kunden logga in med sin e-post eller skapa ett nytt konto, ändra sina uppgifter och se gamla ordrar och hur leveransen går.

Det finns en Tillbaka-knapp som går till förra sidan. Filter och sökningar ligger kvar när man går tillbaka.

### Administrationen

För att komma in i administrationen måste man logga in. Det görs med användarnamn eller anställnings-ID plus lösenord. Lösenorden sparas inte i klartext utan som en hash med salt. Det finns två roller:

- **Personal** kan se översikten, lagret, ordrarna och kunderna.
- **Administratör** kan dessutom hantera böcker och författare och se försäljningsrapporten.

Sidorna i administrationen:

- **Översikt:** försäljning, antal ordrar och kunder, de senaste ordrarna och böcker som håller på att ta slut.
- **Lager:** välj en butik och se saldot. Här kan man lägga till böcker från sortimentet, ändra antal, ta bort böcker från butiken och flytta exemplar mellan butiker. Flytten görs med den lagrade proceduren `FlyttaBok` från Labb 1.
- **Bokhantering:** lägga till, ändra och ta bort titlar och koppla dem till en eller flera författare. Här kan man också skapa, ändra och ta bort författare.
- **Ordrar:** filtrera och ändra status på ordrar. Om en order avbryts läggs böckerna tillbaka i lagret.
- **Kunder:** lägga till, ändra och ta bort kunder. Kunder som har ordrar går inte att ta bort.
- **Försäljningsrapport:** försäljning per månad och butik, en topplista, och två av vyerna från Labb 1.

## Kraven

- **CRUD med EF Core:** finns i Lager, Bokhantering, Kunder och Ordrar.
- **Relationer:** till exempel många-till-många mellan böcker och författare via BokFörfattare.
- **Lägga till böcker i en butik från sortimentet (G):** görs på sidan Lager.
- **Nya titlar med befintliga författare, nya författare, ändra och ta bort (VG):** görs i Bokhantering.
- **Asynkron databaskommunikation (VG):** alla anrop till databasen är async (`ToListAsync`, `SaveChangesAsync` osv.) och körs via en `AsyncRelayCommand`, så att gränssnittet inte fryser.

Formulären har validering, appen frågar innan något tas bort och transaktioner används där flera tabeller ändras samtidigt.

## Så kör man appen

Det här behövs:

- Visual Studio 2022 med .NET desktop development och .NET 10
- SQL Server 2025 och SSMS
- Internet första gången, för omslagen. Utan internet visas ett enkelt reservomslag.

1. **Återställ databasen** från `database/BookVerseDB.bak`. I SSMS: högerklicka på Databases → Restore Database → Device → välj filen. Det går också att använda `database/restore-database.sql` om man ändrar sökvägen i skriptet. Backupen är gjord i SQL Server 2025, så den går inte att återställa i en äldre version.
2. **Kör `database/01-uppgradering.sql`** en gång. Skriptet lägger till kolumnen för omslag, skapar tabellen `Personalkonton` och ett konto för varje anställd.
3. **Kolla connection stringen** i `appsettings.json`. Den pekar på `localhost`. Har man SQL Express får man ändra till `localhost\\SQLEXPRESS`.
4. **Öppna `BookVerse.App.slnx`** och tryck F5.

Konton att testa med:

- Administratör: `anna.lindqvist` (eller ID `1`), lösenord `Admin123!`
- Personal: `ahmed.karimi` (eller ID `6`), lösenord `Personal123!`

Butikscheferna är administratörer och alla andra anställda har rollen Personal.

## Testa

Ett förslag på hur man kan gå igenom appen:

1. Gå in på Göteborg, kryssa i "Bara böcker i lager" och lägg en bok i varukorgen.
2. Öppna varukorgen och försök beställa utan att fylla i något. Då ska felen visas.
3. Skapa ett konto under Mitt konto, fyll i adressen och slutför beställningen.
4. Logga in i administrationen som `ahmed.karimi`. Bokhantering och rapporten ska inte synas.
5. Logga ut och logga in som `anna.lindqvist`. Ändra status på den nya ordern till Skickad och kolla att spårningen ändras i butiken.
6. Testa att flytta några exemplar mellan butiker under Lager.

I `database/03-kontroll.sql` finns några frågor man kan köra i SSMS för att se att allt hamnade rätt i databasen. Till exempel kan man kolla att ordern finns i alla tabeller, att lagret minskade i rätt butik och att priset på orderraden inte ändras om bokens pris ändras.

## Hur koden är uppdelad

Appen följer MVVM:

- `Models` – klasserna som motsvarar tabellerna
- `Data` – `BookVerseContext`, där tabellerna mappas
- `Services` – all kod som pratar med databasen
- `ViewModels` och `Views` – uppdelade i `Store` (butiken) och `Admin`

Eftersom databasen redan fanns används "database first". Klasserna har namn utan å, ä och ö, och i `OnModelCreating` kopplas de till de riktiga tabell- och kolumnnamnen. Varje metod i services skapar en egen `DbContext` med `await using`, så att den inte lever längre än den behöver.

## Begränsningar

- Kunderna loggar in bara med e-post, eftersom tabellen Kunder inte har någon lösenordskolumn. Personalen har lösenord. Ingen riktig betalning görs, det är bara en demo.
- Omslagen kommer från Open Library, och ibland får en bok den engelska utgåvans omslag.
- ISBN är primärnyckel, så den går inte att ändra efter att boken har skapats.
- Böcker och kunder som finns med i ordrar går inte att ta bort, eftersom orderhistoriken annars skulle försvinna.
- Det är en Windows-app. Fönstret anpassar sig när man gör det mindre, men appen går inte att köra på mobil.

## Inloggning till Personal & administration

Administrationsdelen kräver inloggning med ett personalkonto. Kontona skapas av skriptet `database/01-uppgradering.sql`, som behöver köras en gång efter att databasen har återställts från `database/BookVerseDB.bak`.

**Så loggar man in**

1. Starta appen (öppna `BookVerse.App.slnx` och tryck F5).
2. Klicka på **Personal & administration** uppe till höger.
3. Skriv användarnamn eller anställnings-ID och lösenord.
4. Klicka på **Logga in**.

**Testkonton**

| Roll | Användarnamn (eller ID) | Lösenord |
|---|---|---|
| Administratör | `anna.lindqvist` (ID `1`) | `Admin123!` |
| Personal | `ahmed.karimi` (ID `6`) | `Personal123!` |

- **Administratör** ser alla sidor: Översikt, Försäljningsrapport, Bokhantering, Lager, Ordrar och Kunder.
- **Personal** ser bara Översikt, Lager, Ordrar och Kunder. Bokhantering och Försäljningsrapport är dolda.
