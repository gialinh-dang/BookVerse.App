/*
    Återställer BookVerseDB från backupfilen i samma mapp.
    Kör i SSMS (ansluten till din lokala SQL Server) efter att ha ändrat sökvägarna nedan.

    1. @backup  = full sökväg till BookVerseDB.bak i den klonade repo-mappen.
    2. @dataDir = SQL Servers DATA-mapp på din dator. Den visas med:
                  SELECT SERVERPROPERTY('InstanceDefaultDataPath');
*/
DECLARE @backup  nvarchar(400) = N'C:\Users\DITT_NAMN\source\repos\BookVerse.App\database\BookVerseDB.bak';
DECLARE @dataDir nvarchar(400) = CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400));

DECLARE @mdf nvarchar(400) = @dataDir + N'BookVerseDB.mdf';
DECLARE @ldf nvarchar(400) = @dataDir + N'BookVerseDB_log.ldf';

RESTORE DATABASE BookVerseDB
FROM DISK = @backup
WITH MOVE N'BookVerseDB'     TO @mdf,
     MOVE N'BookVerseDB_log' TO @ldf,
     REPLACE,
     RECOVERY;
GO

USE BookVerseDB;
SELECT COUNT(*) AS AntalBöcker FROM Böcker;
