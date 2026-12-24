/* Administracija > Korisnici: polje "Firma za koju radi" na ERP korisniku (dbo.Delavci).
   Skripta moze da se pokrene vise puta. */

IF COL_LENGTH('dbo.Delavci', 'DeFirma') IS NOT NULL
    PRINT 'Kolona dbo.Delavci.DeFirma vec postoji.';
ELSE IF EXISTS (
    /* procedura ili trigger koji upisuje u Delavci bez liste kolona prestao bi da radi posle nove kolone */
    SELECT 1
    FROM (SELECT REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(definition,
                 '[', ''), ']', ''), 'dbo.', ''), CHAR(13), ' '), CHAR(10), ' '), CHAR(9), ' '),
                 '  ', ' '), '  ', ' ') AS d
          FROM sys.sql_modules) x
    WHERE d LIKE '%INSERT INTO Delavci VALUES%' OR d LIKE '%INSERT INTO Delavci SELECT%'
       OR d LIKE '%INSERT Delavci VALUES%'      OR d LIKE '%INSERT Delavci SELECT%')
    RAISERROR('Kolona nije dodata: postoji INSERT u Delavci bez liste kolona. Prvo ispraviti tu proceduru.', 16, 1);
ELSE
BEGIN
    ALTER TABLE dbo.Delavci ADD DeFirma nvarchar(100) NULL;
    PRINT 'Dodata kolona dbo.Delavci.DeFirma.';
END
GO
