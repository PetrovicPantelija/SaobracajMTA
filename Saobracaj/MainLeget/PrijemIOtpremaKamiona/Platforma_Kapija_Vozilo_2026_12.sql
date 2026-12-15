/*
    Platforma: kapija, vaga i dokumenta kontejnera (ZadatakPlatforma.docx, zadaci 1-3)
    Pušta se jednom, pre instalacije nove verzije, na bazi svake firme. Skripta se može pustiti više puta.

    Deo 1: nova tabela RadniNalogInterniNoviVozac (evidencija o izmeni vozila).
           Tipovi i dužine kolona Vozac, Vozilo, BrojLK i BrojTelefona preuzimaju se iz IzvozKonacna,
           a Izmenio iz Korisnici.Korisnik (korisničko ime kao u frmLogovanje.user).
    Deo 2: samo čitanje. Kolone koje nove forme koriste; Nedostaje = 1 znači da kolona ne postoji.
    Deo 3: samo čitanje. Tekst postojećih procedura koje Platforma poziva (vrednosti KapijaUlaz i Vaganje).
           Izlaz delova 2 i 3 poslati nazad.
*/

-- ============================================================
-- Deo 1: RadniNalogInterniNoviVozac
-- ============================================================
IF OBJECT_ID('dbo.RadniNalogInterniNoviVozac', 'U') IS NULL
BEGIN
    DECLARE @tipovi TABLE (Kolona sysname, Tip nvarchar(200));

    INSERT INTO @tipovi (Kolona, Tip)
    SELECT c.name,
           t.name +
           CASE
               WHEN t.name IN ('char', 'varchar', 'binary', 'varbinary')
                   THEN '(' + CASE WHEN c.max_length = -1 THEN 'max' ELSE CAST(c.max_length AS varchar(10)) END + ')'
               WHEN t.name IN ('nchar', 'nvarchar')
                   THEN '(' + CASE WHEN c.max_length = -1 THEN 'max' ELSE CAST(c.max_length / 2 AS varchar(10)) END + ')'
               WHEN t.name IN ('decimal', 'numeric')
                   THEN '(' + CAST(c.precision AS varchar(10)) + ',' + CAST(c.scale AS varchar(10)) + ')'
               ELSE ''
           END
    FROM sys.columns c
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID('dbo.IzvozKonacna')
      AND c.name IN ('Vozac', 'Vozilo', 'BrojLK', 'BrojTelefona');

    -- Izmenio: tekstualni tip kolone Korisnici.Korisnik, promenljive dužine (char -> varchar, nchar -> nvarchar)
    DECLARE @tipKorisnika nvarchar(200) = N'nvarchar(100)';
    SELECT @tipKorisnika =
           CASE t.name WHEN 'char' THEN 'varchar' WHEN 'nchar' THEN 'nvarchar' ELSE t.name END +
           '(' + CASE WHEN c.max_length = -1 THEN 'max'
                      WHEN t.name IN ('nchar', 'nvarchar') THEN CAST(c.max_length / 2 AS varchar(10))
                      ELSE CAST(c.max_length AS varchar(10)) END + ')'
    FROM sys.columns c
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID('dbo.Korisnici') AND c.name = 'Korisnik'
      AND t.name IN ('char', 'varchar', 'nchar', 'nvarchar');

    IF (SELECT COUNT(*) FROM @tipovi) < 4
    BEGIN
        RAISERROR('IzvozKonacna nema sve kolone Vozac, Vozilo, BrojLK, BrojTelefona. Tabela nije napravljena.', 16, 1);
    END
    ELSE
    BEGIN
        DECLARE @sql nvarchar(max) =
            N'CREATE TABLE dbo.RadniNalogInterniNoviVozac (' +
            N' ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RadniNalogInterniNoviVozac PRIMARY KEY,' +
            N' IDUsluga int NOT NULL,' +
            N' Vozac ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'Vozac') + N' NULL,' +
            N' Vozilo ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'Vozilo') + N' NULL,' +
            N' BrojLK ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'BrojLK') + N' NULL,' +
            N' BrojTelefona ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'BrojTelefona') + N' NULL,' +
            N' Izmenio ' + @tipKorisnika + N' NULL,' +
            N' DatumIzmene datetime NOT NULL CONSTRAINT DF_RadniNalogInterniNoviVozac_DatumIzmene DEFAULT (GETDATE())' +
            N')';
        EXEC sp_executesql @sql;

        CREATE INDEX IX_RadniNalogInterniNoviVozac_IDUsluga
            ON dbo.RadniNalogInterniNoviVozac (IDUsluga, ID);

        PRINT 'Napravljena tabela RadniNalogInterniNoviVozac.';
    END
END
ELSE
    PRINT 'Tabela RadniNalogInterniNoviVozac već postoji.';
GO

-- ============================================================
-- Deo 2: provera kolona (samo čitanje)
-- ============================================================
DECLARE @potrebno TABLE (Tabela sysname, Kolona sysname);
INSERT INTO @potrebno (Tabela, Kolona) VALUES
    ('IzvozKonacna', 'ID'), ('IzvozKonacna', 'Vozac'), ('IzvozKonacna', 'Vozilo'),
    ('IzvozKonacna', 'BrojLK'), ('IzvozKonacna', 'BrojTelefona'), ('IzvozKonacna', 'Cirada'),
    ('RadniNalogInterniPotvrda', 'IDNaloga'), ('RadniNalogInterniPotvrda', 'KapijaUlaz'),
    ('RadniNalogInterniPotvrda', 'Pregledac'), ('RadniNalogInterniPotvrda', 'CIR'),
    ('RadniNalogInterniPotvrda', 'DodatnaUsluga'), ('RadniNalogInterniPotvrda', 'Vaganje'),
    ('RNPrijemPlatforme', 'NalogID'), ('RNPrijemPlatforme', 'VizuelniPotreban'),
    ('RadniNalogInterniNepravilnosti', 'IDUsluga'), ('RadniNalogInterniNepravilnosti', 'Ponisten'),
    ('IzvozKonacnaVrstaManipulacije', 'ID'), ('IzvozKonacnaVrstaManipulacije', 'IDNadredjena'),
    ('IzvozKonacnaVrstaManipulacije', 'IDVrstaManipulacije'),
    ('RadniNalogInterni', 'KonkretaIDUsluge'), ('RadniNalogInterni', 'IDManipulacijaJed'),
    ('Vaganje', 'ID'), ('Vaganje', 'IzvozKonacnaID'),
    ('Korisnici', 'Korisnik'),
    ('RadniNalogInterniNoviVozac', 'IDUsluga'), ('RadniNalogInterniNoviVozac', 'Izmenio');

SELECT p.Tabela, p.Kolona,
       CASE WHEN c.name IS NULL THEN 1 ELSE 0 END AS Nedostaje,
       t.name AS Tip, c.max_length AS Duzina, c.is_nullable AS DozvoljenNULL
FROM @potrebno p
LEFT JOIN sys.columns c ON c.object_id = OBJECT_ID('dbo.' + p.Tabela) AND c.name = p.Kolona
LEFT JOIN sys.types t ON t.user_type_id = c.user_type_id
ORDER BY Nedostaje DESC, p.Tabela, p.Kolona;
GO

-- ============================================================
-- Deo 3: tekst postojećih procedura (samo čitanje)
--   PromeniStatusPrijemPotvrdioKapiju - Potvrdi kapiju (koju vrednost dobija KapijaUlaz)
--   PromeniStatusUslugeVaganje        - Potvrdi RN Vaga (koju vrednost dobija Vaganje)
--   PromeniStatusVaganje              - Završeno vaganje u formi Vaganje
--   VaganjeRpt                        - izveštaj VaganjeRpt.rdlc (šta je parametar @ID)
-- ============================================================
SELECT o.name AS Procedura, OBJECT_DEFINITION(o.object_id) AS Tekst
FROM sys.objects o
WHERE o.type = 'P'
  AND o.name IN ('PromeniStatusPrijemPotvrdioKapiju', 'PromeniStatusUslugeVaganje', 'PromeniStatusVaganje', 'VaganjeRpt')
ORDER BY o.name;
GO
