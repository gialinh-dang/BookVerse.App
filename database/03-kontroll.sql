/*
    BookVerse – kontroll mot databasen (punkt 12)
    Kör en del i taget (markera och tryck F5) medan du testar appen.
*/
USE BookVerseDB;
GO

/* 1. Senaste ordern: finns den i ALLA fyra tabellerna? (Ordrar, OrderDetaljer, Betalningar, Leveranser) */
DECLARE @OrderID int = (SELECT MAX(ID) FROM dbo.Ordrar);

SELECT * FROM dbo.Ordrar        WHERE ID      = @OrderID;
SELECT * FROM dbo.OrderDetaljer WHERE OrderID = @OrderID;
SELECT * FROM dbo.Betalningar   WHERE OrderID = @OrderID;
SELECT * FROM dbo.Leveranser    WHERE OrderID = @OrderID;
GO

/* 2. Lagret minskade i rätt butik: jämför saldot före och efter en beställning */
SELECT s.Butiksnamn, b.Titel, l.Antal
FROM dbo.LagerSaldo l
JOIN dbo.Butiker s ON s.ID = l.ButikID
JOIN dbo.Böcker  b ON b.ISBN13 = l.ISBN
WHERE b.Titel = N'Coraline'        -- byt till boken du beställde
ORDER BY s.Butiksnamn;
GO

/* 3. Priset vid köptillfället sparas: Styckpris i OrderDetaljer ändras INTE när bokens pris ändras.
      Ändra priset på en bok i Bokhantering och kör frågan igen – Styckpris ska vara samma som förut. */
SELECT od.OrderID, b.Titel, od.Styckpris AS PrisVidKöp, b.Pris AS PrisNu
FROM dbo.OrderDetaljer od
JOIN dbo.Böcker b ON b.ISBN13 = od.ISBN
WHERE od.Styckpris <> b.Pris;
GO

/* 4. Inga negativa saldon och ingen order med fler böcker än som fanns (CHECK Antal >= 0 skyddar också) */
SELECT * FROM dbo.LagerSaldo WHERE Antal < 0;
GO

/* 5. Betalningens belopp = summan av orderraderna */
SELECT o.ID, p.Belopp, SUM(od.Antal * od.Styckpris) AS SummaRader
FROM dbo.Ordrar o
JOIN dbo.Betalningar   p  ON p.OrderID  = o.ID
JOIN dbo.OrderDetaljer od ON od.OrderID = o.ID
GROUP BY o.ID, p.Belopp
HAVING p.Belopp <> SUM(od.Antal * od.Styckpris);
GO

/* 6. Personalkonton och senaste inloggning (efter att du loggat in i appen) */
SELECT p.AnställdID, p.Kontonamn, p.Roll, p.Aktiv, p.SenastInloggad
FROM dbo.Personalkonton p
ORDER BY p.SenastInloggad DESC;
GO

/* 7. Omslag: hur många böcker har fått ett riktigt omslag? (NULL = inte sökt, '' = inget hittades) */
SELECT CASE WHEN CoverImageUrl IS NULL THEN N'Inte sökt ännu'
            WHEN CoverImageUrl = N''   THEN N'Inget omslag hittades'
            ELSE N'Har omslag' END AS Status,
       COUNT(*) AS Antal
FROM dbo.Böcker
GROUP BY CASE WHEN CoverImageUrl IS NULL THEN N'Inte sökt ännu'
              WHEN CoverImageUrl = N''   THEN N'Inget omslag hittades'
              ELSE N'Har omslag' END;

-- Sök omslag igen för alla böcker nästa gång appen startar:
-- UPDATE dbo.Böcker SET CoverImageUrl = NULL;
GO
