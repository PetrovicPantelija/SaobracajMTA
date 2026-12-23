/*
    Modul "Železnički transport" u glavnom prozoru (NewMain, dugme btnZeleznicki): modul, kartice i prava.
    Plan: plan-dodavanja-u-saobracajmta-newmain-2026-12-12.md, odeljci 4 i 5. Pušta se na Legetovu bazu (meni i prava).

    - Naziv modula mora biti isti kao tekst dugmeta: "Železnički transport" (sa dijakriticima; NewMain traži modul
      po LOWER(RTRIM(Naziv)) = tekst dugmeta). Ako postoji red bez dijakritika, preimenuje se.
    - Kartice su nazivi pločica (bez dijakritika); grupe Sifarnici, Dokumenta, Analize su kartice prvog nivoa,
      a forme su njihove podkartice (Parent = ID grupe).
    - Korisnici sa bilo kojim pravom u modulu Administracija dobijaju sva prava u ovom modulu (kao HR i Servis);
      ostalima prava dodeljuje administrator na ekranu za prava.
    - Kolone tabela se čitaju iz baze (kao HR_Modul_2026_10.sql), pa skripta ne zavisi od tačne strukture.
    Skripta se može pustiti više puta.
*/
IF OBJECT_ID('dbo.MainNovi', 'U') IS NULL OR OBJECT_ID('dbo.mainNoviKartice', 'U') IS NULL OR OBJECT_ID('dbo.MainNoviPrava', 'U') IS NULL
BEGIN
    RAISERROR(N'Tabele MainNovi, mainNoviKartice i MainNoviPrava ne postoje u ovoj bazi. Skripta je prekinuta.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Modul nvarchar(50) = N'Železnički transport';
DECLARE @AdminMain int = (SELECT TOP (1) ID FROM dbo.MainNovi WHERE LTRIM(RTRIM(Naziv)) = N'Administracija' ORDER BY ID);
DECLARE @ZelMain int = (SELECT TOP (1) ID FROM dbo.MainNovi
                        WHERE LOWER(LTRIM(RTRIM(Naziv))) IN (N'železnički transport', N'zeleznicki transport') ORDER BY ID);
DECLARE @sql nvarchar(max), @kolone nvarchar(max), @vrednosti nvarchar(max);

IF @AdminMain IS NULL
BEGIN
    RAISERROR(N'Modul Administracija nije pronađen u MainNovi (služi kao uzor reda i prava). Skripta je prekinuta.', 16, 1);
    RETURN;
END

-- 1. Modul
IF @ZelMain IS NULL
BEGIN
    SELECT @kolone = STUFF((SELECT N', ' + QUOTENAME(c.name) FROM sys.columns c
                            WHERE c.object_id = OBJECT_ID('dbo.MainNovi') AND c.is_identity = 0 AND c.is_computed = 0
                              AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                            ORDER BY c.column_id FOR XML PATH('')), 1, 2, N''),
           @vrednosti = STUFF((SELECT N', ' + CASE c.name WHEN 'Naziv' THEN N'@Modul'
                                                           WHEN 'ID' THEN N'(SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.MainNovi)'
                                                           ELSE QUOTENAME(c.name) END
                               FROM sys.columns c
                               WHERE c.object_id = OBJECT_ID('dbo.MainNovi') AND c.is_identity = 0 AND c.is_computed = 0
                                 AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                               ORDER BY c.column_id FOR XML PATH('')), 1, 2, N'');
    SET @sql = N'INSERT INTO dbo.MainNovi (' + @kolone + N') SELECT ' + @vrednosti + N' FROM dbo.MainNovi WHERE ID = @Izvor';
    EXEC sp_executesql @sql, N'@Izvor int, @Modul nvarchar(50)', @Izvor = @AdminMain, @Modul = @Modul;
    SET @ZelMain = (SELECT TOP (1) ID FROM dbo.MainNovi WHERE LTRIM(RTRIM(Naziv)) = @Modul ORDER BY ID);
    PRINT N'Dodat modul ' + @Modul + N', ID = ' + CAST(@ZelMain AS nvarchar(10));
END
ELSE IF EXISTS (SELECT 1 FROM dbo.MainNovi WHERE ID = @ZelMain AND LTRIM(RTRIM(Naziv)) COLLATE Latin1_General_CS_AS <> @Modul COLLATE Latin1_General_CS_AS)
BEGIN
    UPDATE dbo.MainNovi SET Naziv = @Modul WHERE ID = @ZelMain;
    PRINT N'Modul ID = ' + CAST(@ZelMain AS nvarchar(10)) + N' preimenovan u ' + @Modul + N' (isto kao tekst dugmeta).';
END
ELSE
    PRINT N'Modul ' + @Modul + N' već postoji, ID = ' + CAST(@ZelMain AS nvarchar(10));

-- 2. Kartice: grupa (Parent NULL) i forme u grupi
DECLARE @kartice TABLE (Rb int IDENTITY(1,1), Grupa nvarchar(50) NULL, Naziv nvarchar(50) NOT NULL);
INSERT INTO @kartice (Grupa, Naziv) VALUES
    (NULL, N'Sifarnici'), (NULL, N'Dokumenta'), (NULL, N'Analize'),
    (N'Sifarnici', N'Statusi vozova'), (N'Sifarnici', N'Tipovi prevoza'), (N'Sifarnici', N'Razlozi'),
    (N'Sifarnici', N'Tipovi telegrama'), (N'Sifarnici', N'Serije vagona'), (N'Sifarnici', N'NHM'),
    (N'Sifarnici', N'Stanice'), (N'Sifarnici', N'Veze mreze'), (N'Sifarnici', N'Serije lokomotiva'),
    (N'Sifarnici', N'Lokomotive'), (N'Sifarnici', N'Zaposleni (pregled)'), (N'Sifarnici', N'Grupe aktivnosti'),
    (N'Sifarnici', N'Vrste aktivnosti'), (N'Sifarnici', N'Cene rada'), (N'Sifarnici', N'Radna mesta'),
    (N'Dokumenta', N'Registar pruga'), (N'Dokumenta', N'Mreza i stanice'), (N'Dokumenta', N'Telegrami'),
    (N'Dokumenta', N'Trase'), (N'Dokumenta', N'Train'), (N'Dokumenta', N'Nalozi za prevoz'), (N'Dokumenta', N'TrainList'), (N'Dokumenta', N'Teretnice'),
    (N'Dokumenta', N'Prijava masinovodje'), (N'Dokumenta', N'Prijave terenaca'),
    (N'Analize', N'Analiza prijava masinovodja'), (N'Analize', N'Analiza prijava terenaca'),
    (N'Analize', N'Pregled zeleznickog saobracaja'), (N'Analize', N'Dashboard');

DECLARE @Sablon int = (SELECT TOP (1) ID FROM dbo.mainNoviKartice WHERE MainID = @AdminMain AND Parent IS NULL ORDER BY ID);
IF @Sablon IS NULL
    SET @Sablon = (SELECT TOP (1) ID FROM dbo.mainNoviKartice WHERE Parent IS NULL ORDER BY ID);
IF @Sablon IS NULL
BEGIN
    RAISERROR(N'U mainNoviKartice nema nijedne kartice prvog nivoa (uzor reda). Skripta je prekinuta.', 16, 1);
    RETURN;
END

SELECT @kolone = STUFF((SELECT N', ' + QUOTENAME(c.name) FROM sys.columns c
                        WHERE c.object_id = OBJECT_ID('dbo.mainNoviKartice') AND c.is_identity = 0 AND c.is_computed = 0
                          AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                        ORDER BY c.column_id FOR XML PATH('')), 1, 2, N''),
       @vrednosti = STUFF((SELECT N', ' + CASE c.name WHEN 'Naziv' THEN N'@Kartica'
                                                       WHEN 'MainID' THEN N'@ZelMain'
                                                       WHEN 'Parent' THEN N'@Parent'
                                                       WHEN 'ID' THEN N'(SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.mainNoviKartice)'
                                                       ELSE QUOTENAME(c.name) END
                           FROM sys.columns c
                           WHERE c.object_id = OBJECT_ID('dbo.mainNoviKartice') AND c.is_identity = 0 AND c.is_computed = 0
                             AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                           ORDER BY c.column_id FOR XML PATH('')), 1, 2, N'');
DECLARE @sqlKartica nvarchar(max) = N'INSERT INTO dbo.mainNoviKartice (' + @kolone + N') SELECT ' + @vrednosti
                                  + N' FROM dbo.mainNoviKartice WHERE ID = @Izvor';

-- prava: po jedan red za svakog korisnika koji ima pravo u Administraciji (kopija njegovog prvog reda)
SELECT @kolone = STUFF((SELECT N', ' + QUOTENAME(c.name) FROM sys.columns c
                        WHERE c.object_id = OBJECT_ID('dbo.MainNoviPrava') AND c.is_identity = 0 AND c.is_computed = 0
                          AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                        ORDER BY c.column_id FOR XML PATH('')), 1, 2, N''),
       @vrednosti = STUFF((SELECT N', ' + CASE c.name WHEN 'KarticaID' THEN N'@KarticaID'
                                                       WHEN 'MainID' THEN N'@ZelMain'
                                                       WHEN 'ID' THEN N'(SELECT ISNULL(MAX(ID), 0) FROM dbo.MainNoviPrava) + ROW_NUMBER() OVER (ORDER BY (SELECT 1))'
                                                       ELSE N'p.' + QUOTENAME(c.name) END
                           FROM sys.columns c
                           WHERE c.object_id = OBJECT_ID('dbo.MainNoviPrava') AND c.is_identity = 0 AND c.is_computed = 0
                             AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                           ORDER BY c.column_id FOR XML PATH('')), 1, 2, N'');
DECLARE @sqlPrava nvarchar(max) = N'INSERT INTO dbo.MainNoviPrava (' + @kolone + N') SELECT ' + @vrednosti
                     + N' FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY Korisnik ORDER BY KarticaID) AS rbKorisnika'
                     + N'       FROM dbo.MainNoviPrava WHERE MainID = @AdminMain) p'
                     + N' WHERE p.rbKorisnika = 1'
                     + N'   AND NOT EXISTS (SELECT 1 FROM dbo.MainNoviPrava x WHERE x.MainID = @ZelMain AND x.KarticaID = @KarticaID AND x.Korisnik = p.Korisnik);';

DECLARE @Rb int = 1, @Max int = (SELECT MAX(Rb) FROM @kartice);
DECLARE @Grupa nvarchar(50), @Kartica nvarchar(50), @Parent int, @KarticaID int;
WHILE @Rb <= @Max
BEGIN
    SELECT @Grupa = Grupa, @Kartica = Naziv FROM @kartice WHERE Rb = @Rb;
    SET @Parent = CASE WHEN @Grupa IS NULL THEN NULL
                       ELSE (SELECT TOP (1) ID FROM dbo.mainNoviKartice WHERE MainID = @ZelMain AND Parent IS NULL AND LTRIM(RTRIM(Naziv)) = @Grupa ORDER BY ID) END;

    SET @KarticaID = (SELECT TOP (1) ID FROM dbo.mainNoviKartice
                      WHERE MainID = @ZelMain AND LTRIM(RTRIM(Naziv)) = @Kartica
                        AND ((@Parent IS NULL AND Parent IS NULL) OR Parent = @Parent) ORDER BY ID);
    IF @KarticaID IS NULL
    BEGIN
        EXEC sp_executesql @sqlKartica, N'@Izvor int, @Kartica nvarchar(50), @ZelMain int, @Parent int',
             @Izvor = @Sablon, @Kartica = @Kartica, @ZelMain = @ZelMain, @Parent = @Parent;
        SET @KarticaID = (SELECT TOP (1) ID FROM dbo.mainNoviKartice
                          WHERE MainID = @ZelMain AND LTRIM(RTRIM(Naziv)) = @Kartica
                            AND ((@Parent IS NULL AND Parent IS NULL) OR Parent = @Parent) ORDER BY ID);
        PRINT N'Dodata kartica ' + ISNULL(@Grupa + N' / ', N'') + @Kartica + N', ID = ' + CAST(@KarticaID AS nvarchar(10));
    END

    EXEC sp_executesql @sqlPrava, N'@AdminMain int, @ZelMain int, @KarticaID int',
         @AdminMain = @AdminMain, @ZelMain = @ZelMain, @KarticaID = @KarticaID;

    SET @Rb = @Rb + 1;
END

-- Pregled
SELECT k.ID, g.Naziv AS Grupa, k.Naziv AS Kartica,
       (SELECT COUNT(*) FROM dbo.MainNoviPrava p WHERE p.MainID = @ZelMain AND p.KarticaID = k.ID) AS Korisnika
FROM dbo.mainNoviKartice k
LEFT JOIN dbo.mainNoviKartice g ON g.ID = k.Parent
WHERE k.MainID = @ZelMain
ORDER BY ISNULL(k.Parent, k.ID), k.Parent, k.ID;
GO

SET NOEXEC OFF;
GO
