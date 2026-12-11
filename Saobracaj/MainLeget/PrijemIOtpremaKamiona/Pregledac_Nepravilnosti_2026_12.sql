/*
    Pregledač: evidencija nepravilnosti, dodatne usluge i potvrda (Pregledac-zahtevi.md, zadaci 1-3)
    Pušta se jednom, pre instalacije nove verzije. Skripta se može pustiti više puta.

    Deo 1: nova tabela RadniNalogInterniNepravilnosti.
           Tipovi kolona BrojKontejnera, VrstaKontejnera, BrodskaPlomba i OstalePlombe preuzimaju se iz IzvozKonacna.
    Deo 2: samo čitanje. Kolone tabela koje Pregledač koristi, da se proveri da postoje.
           Izlaz dela 2 poslati nazad ako neka kolona fali (kolona Nedostaje = 1).
*/

-- ============================================================
-- Deo 1: RadniNalogInterniNepravilnosti
-- ============================================================
IF OBJECT_ID('dbo.RadniNalogInterniNepravilnosti', 'U') IS NULL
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
      AND c.name IN ('BrojKontejnera', 'VrstaKontejnera', 'BrodskaPlomba', 'OstalePlombe');

    IF (SELECT COUNT(*) FROM @tipovi) < 4
    BEGIN
        RAISERROR('IzvozKonacna nema sve kolone BrojKontejnera, VrstaKontejnera, BrodskaPlomba, OstalePlombe. Tabela nije napravljena.', 16, 1);
    END
    ELSE
    BEGIN
        DECLARE @sql nvarchar(max) =
            N'CREATE TABLE dbo.RadniNalogInterniNepravilnosti (' +
            N' ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RadniNalogInterniNepravilnosti PRIMARY KEY,' +
            N' IDUsluga int NOT NULL,' +
            N' BrojKontejnera ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'BrojKontejnera') + N' NULL,' +
            N' VrstaKontejnera ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'VrstaKontejnera') + N' NULL,' +
            N' BrodskaPlomba ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'BrodskaPlomba') + N' NULL,' +
            N' OstalePlombe ' + (SELECT Tip FROM @tipovi WHERE Kolona = 'OstalePlombe') + N' NULL,' +
            N' Napomena nvarchar(500) NULL,' +
            N' Izmenio nvarchar(100) NULL,' +
            N' DatumIzmene datetime NOT NULL CONSTRAINT DF_RadniNalogInterniNepravilnosti_DatumIzmene DEFAULT (GETDATE()),' +
            N' Ponisten bit NOT NULL CONSTRAINT DF_RadniNalogInterniNepravilnosti_Ponisten DEFAULT (0)' +
            N')';
        EXEC sp_executesql @sql;

        CREATE INDEX IX_RadniNalogInterniNepravilnosti_IDUsluga
            ON dbo.RadniNalogInterniNepravilnosti (IDUsluga, Ponisten, ID);

        PRINT 'Napravljena tabela RadniNalogInterniNepravilnosti.';
    END
END
ELSE
    PRINT 'Tabela RadniNalogInterniNepravilnosti već postoji.';
GO

-- ============================================================
-- Deo 1b: RadniNalogInterniPotvrda.DodatnaUslugaUradjena
--         1 = dodatna usluga urađena (upis iz Pregledača), kasnije potvrda postavlja 2
-- ============================================================
IF COL_LENGTH('dbo.RadniNalogInterniPotvrda', 'DodatnaUslugaUradjena') IS NULL
BEGIN
    ALTER TABLE dbo.RadniNalogInterniPotvrda ADD DodatnaUslugaUradjena int NULL
        CONSTRAINT DF_RadniNalogInterniPotvrda_DodatnaUslugaUradjena DEFAULT (0);
    PRINT 'Dodata kolona RadniNalogInterniPotvrda.DodatnaUslugaUradjena.';
END
ELSE
    PRINT 'Kolona RadniNalogInterniPotvrda.DodatnaUslugaUradjena već postoji.';
GO

-- ============================================================
-- Deo 2: provera kolona (samo čitanje)
-- ============================================================
DECLARE @potrebno TABLE (Tabela sysname, Kolona sysname);
INSERT INTO @potrebno (Tabela, Kolona) VALUES
    ('IzvozKonacna', 'ID'), ('IzvozKonacna', 'BrojKontejnera'), ('IzvozKonacna', 'VrstaKontejnera'),
    ('IzvozKonacna', 'BrodskaPlomba'), ('IzvozKonacna', 'OstalePlombe'),
    ('TipKontenjera', 'ID'), ('TipKontenjera', 'SkNaziv'),
    ('RNPrijemPlatforme', 'NalogID'), ('RNPrijemPlatforme', 'BrojKontejnera'), ('RNPrijemPlatforme', 'VrstaKontejnera'),
    ('RNPrijemPlatforme', 'BrojPlombe'), ('RNPrijemPlatforme', 'PotrebanCiR'),
    ('IzvozKonacnaVrstaManipulacije', 'ID'), ('IzvozKonacnaVrstaManipulacije', 'IDNadredjena'),
    ('IzvozKonacnaVrstaManipulacije', 'IDVrstaManipulacije'), ('IzvozKonacnaVrstaManipulacije', 'Kolicina'),
    ('IzvozKonacnaVrstaManipulacije', 'NapomenaDodUsluge'), ('IzvozKonacnaVrstaManipulacije', 'PotvrdiUradjen'),
    ('IzvozKonacnaVrstaManipulacije', 'Cena'), ('IzvozKonacnaVrstaManipulacije', 'OrgJed'), ('IzvozKonacnaVrstaManipulacije', 'Platilac'),
    ('IzvozKonacnaVrstaManipulacije', 'SaPDV'), ('IzvozKonacnaVrstaManipulacije', 'Pokret'), ('IzvozKonacnaVrstaManipulacije', 'StatusKontejnera'),
    ('IzvozKonacnaVrstaManipulacije', 'Forma'),
    ('RadniNalogInterni', 'ID'), ('RadniNalogInterni', 'BrojOsnov'),
    ('RadniNalogInterni', 'IDManipulacijaJed'), ('RadniNalogInterni', 'KonkretaIDUsluge'),
    ('RadniNalogInterni', 'OJIzdavanja'), ('RadniNalogInterni', 'OJRealizacije'), ('RadniNalogInterni', 'DatumIzdavanja'),
    ('RadniNalogInterni', 'Uradjen'), ('RadniNalogInterni', 'DatumRealizacije'), ('RadniNalogInterni', 'KorisnikIzdao'),
    ('RadniNalogInterni', 'KorisnikZavrsio'), ('RadniNalogInterni', 'Napomena'), ('RadniNalogInterni', 'Osnov'),
    ('RadniNalogInterni', 'PlanID'), ('RadniNalogInterni', 'StatusIzdavanja'), ('RadniNalogInterni', 'Pokret'),
    ('RadniNalogInterni', 'StatusKontejnera'),
    ('RadniNalogInterniPotvrda', 'IDNaloga'), ('RadniNalogInterniPotvrda', 'DodatnaUsluga'),
    ('RadniNalogInterniPotvrda', 'DodatnaUslugaUradjena'), ('RadniNalogInterniPotvrda', 'Pregledac'),
    ('RadniNalogInterniPotvrda', 'CIR'),
    ('CIR', 'ID'), ('CIR', 'NalogID'), ('CIR', 'BrKontejnera'), ('CIR', 'Datum'), ('CIR', 'Korisnik'),
    ('VrstaManipulacije', 'ID'), ('VrstaManipulacije', 'Naziv'), ('VrstaManipulacije', 'Dodatna');

-- 2.1 Kolone koje Pregledač koristi (Nedostaje = 1 znači da kolona ne postoji)
SELECT p.Tabela, p.Kolona,
       CASE WHEN c.name IS NULL THEN 1 ELSE 0 END AS Nedostaje,
       t.name AS Tip, c.max_length AS Duzina, c.is_nullable AS DozvoljenNULL, c.is_identity AS JeIdentity
FROM @potrebno p
LEFT JOIN sys.columns c ON c.object_id = OBJECT_ID('dbo.' + p.Tabela) AND c.name = p.Kolona
LEFT JOIN sys.types t ON t.user_type_id = c.user_type_id
ORDER BY Nedostaje DESC, p.Tabela, p.Kolona;

-- 2.2 Obavezne kolone bez podrazumevane vrednosti koje Pregledač ne upisuje
--     (ako ih ima, upis dodatne usluge pada; poslati izlaz).
--     U RadniNalogInterniPotvrda Pregledač sve brojčane kolone upisuje kao 0, pa se ovde vide samo ostale.
SELECT OBJECT_NAME(c.object_id) AS Tabela, c.name AS Kolona, t.name AS Tip
FROM sys.columns c
JOIN sys.types t ON t.user_type_id = c.user_type_id
WHERE c.object_id IN (OBJECT_ID('dbo.IzvozKonacnaVrstaManipulacije'), OBJECT_ID('dbo.RadniNalogInterni'), OBJECT_ID('dbo.RadniNalogInterniPotvrda'))
  AND c.is_nullable = 0 AND c.is_identity = 0 AND c.is_computed = 0 AND c.default_object_id = 0
  AND NOT (c.object_id = OBJECT_ID('dbo.RadniNalogInterniPotvrda')
           AND t.name IN ('bit', 'tinyint', 'smallint', 'int', 'bigint', 'decimal', 'numeric', 'money', 'smallmoney', 'float', 'real'))
  AND c.name NOT IN ('IDNaloga','ID', 'IDNadredjena', 'IDVrstaManipulacije', 'Kolicina', 'NapomenaDodUsluge', 'PotvrdiUradjen',
                     'Cena', 'OrgJed', 'Platilac', 'SaPDV', 'Pokret', 'StatusKontejnera', 'Forma',
                     'BrojOsnov', 'IDManipulacijaJed', 'KonkretaIDUsluge', 'OJIzdavanja', 'OJRealizacije',
                     'DatumIzdavanja', 'Uradjen', 'DatumRealizacije', 'KorisnikIzdao', 'KorisnikZavrsio',
                     'Napomena', 'Osnov', 'PlanID', 'StatusIzdavanja')
ORDER BY Tabela, Kolona;

-- 2.3 Okidači na tabelama u koje Pregledač piše
SELECT OBJECT_NAME(parent_id) AS Tabela, name AS Okidac, is_disabled AS Iskljucen
FROM sys.triggers
WHERE parent_id IN (OBJECT_ID('dbo.IzvozKonacna'), OBJECT_ID('dbo.RNPrijemPlatforme'), OBJECT_ID('dbo.IzvozKonacnaVrstaManipulacije'),
                    OBJECT_ID('dbo.RadniNalogInterni'), OBJECT_ID('dbo.RadniNalogInterniPotvrda'));
GO
