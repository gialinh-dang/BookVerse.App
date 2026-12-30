/*
    BookVerse – uppgradering av databasen (Labb 2)
    Körs EN gång i SSMS mot BookVerseDB (F5). Skriptet går att köra igen utan fel.

    1. Böcker.CoverImageUrl  – länk till bokomslag (punkt 06)
    2. Personalkonton        – inloggning för personal och administratörer (punkt 01)
*/
USE BookVerseDB;
GO

/* ---------- 1. Omslagsbild per bok ---------- */
IF COL_LENGTH(N'dbo.Böcker', N'CoverImageUrl') IS NULL
    ALTER TABLE dbo.Böcker ADD CoverImageUrl nvarchar(500) NULL;
GO

/* ---------- 2. Personalkonton ---------- */
IF OBJECT_ID(N'dbo.Personalkonton', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Personalkonton
    (
        ID              int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Personalkonton PRIMARY KEY,
        AnställdID      int            NOT NULL CONSTRAINT UQ_Personalkonton_Anställd UNIQUE
                                       CONSTRAINT FK_Personalkonton_Anställda REFERENCES dbo.Anställda(ID),
        Kontonamn       nvarchar(50)   NOT NULL CONSTRAINT UQ_Personalkonton_Kontonamn UNIQUE,
        LösenordHash    varbinary(32)  NOT NULL,   -- SHA-256 av (salt + lösenord)
        Salt            varbinary(16)  NOT NULL,   -- slumpat per konto
        Roll            nvarchar(20)   NOT NULL
                        CONSTRAINT CK_Personalkonton_Roll CHECK (Roll IN (N'Personal', N'Administratör')),
        Aktiv           bit            NOT NULL CONSTRAINT DF_Personalkonton_Aktiv DEFAULT (1),
        SenastInloggad  datetime2(0)   NULL
    );
END
GO

/*
    Ett konto per anställd.
    - Kontonamn: förnamn.efternamn med små bokstäver, utan å/ä/ö och mellanslag (t.ex. anna.lindqvist)
    - Personal-ID: Anställda.ID (går också att logga in med)
    - Butikschef blir Administratör, övriga befattningar blir Personal
    - Demolösenord: Admin123!  (administratör)   Personal123!  (personal)
    Lösenordet lagras aldrig i klartext – bara ett saltat SHA-256-hashvärde.
*/
INSERT INTO dbo.Personalkonton (AnställdID, Kontonamn, LösenordHash, Salt, Roll)
SELECT  a.ID,
        k.Kontonamn,
        HASHBYTES('SHA2_256', s.Salt + CAST(CASE WHEN a.Befattning = N'Butikschef'
                                                 THEN N'Admin123!' ELSE N'Personal123!' END AS varbinary(max))),
        s.Salt,
        CASE WHEN a.Befattning = N'Butikschef' THEN N'Administratör' ELSE N'Personal' END
FROM dbo.Anställda AS a
CROSS APPLY (SELECT CAST(NEWID() AS varbinary(16)) AS Salt) AS s   -- 16 slumpade byte per rad
CROSS APPLY (SELECT LOWER(
                 REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(
                     a.Förnamn + N'.' + a.Efternamn,
                     N'å', N'a'), N'ä', N'a'), N'ö', N'o'), N'Å', N'a'), N'Ä', N'a'), N'Ö', N'o'), N' ', N'')
             ) AS Kontonamn) AS k
WHERE NOT EXISTS (SELECT 1 FROM dbo.Personalkonton AS p WHERE p.AnställdID = a.ID);
GO

/* Visa kontona – skriv upp ett administratörskonto för att kunna logga in */
SELECT  p.AnställdID AS [Personal-ID], p.Kontonamn, p.Roll, a.Förnamn, a.Efternamn, a.Befattning
FROM dbo.Personalkonton AS p
JOIN dbo.Anställda      AS a ON a.ID = p.AnställdID
ORDER BY p.Roll DESC, p.Kontonamn;
GO
