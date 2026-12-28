/* Podešavanja sistema: grupe šifarnika koji su se do sada održavali samo iz starog menija
   (SifarniciGrupa.cs, pločice u Podesavanje1.Sifarnici.cs; Testiranje-Leget-2026-12-27.md, odeljak 3.1).
   28.12.2026.

   - Grupe (Carina, Usluge i scenariji, Kontejneri i roba, Transport, Skladište, CIR) su kartice prvog nivoa modula
     Podešavanja sistema (Parent NULL), a šifarnici su kartice u grupi (Parent = ID grupe). Nazivi moraju biti isti kao
     tekst pločica: NewMain.OtvoriFormuSaPravom traži karticu po tekstu pod karticom ekrana koji se vidi.
   - Prava: svaki korisnik koji ima neko pravo u modulu Podešavanja sistema dobija i sve nove kartice;
     ostalima prava dodeljuje administrator na ekranu za prava.
   Skripta se može pustiti više puta. Pušta se na bazu svake firme koja koristi NewMain (Leget, VSD). */

SET NOCOUNT ON;
GO

IF OBJECT_ID('dbo.MainNovi', 'U') IS NULL OR OBJECT_ID('dbo.mainNoviKartice', 'U') IS NULL OR OBJECT_ID('dbo.MainNoviPrava', 'U') IS NULL
BEGIN
    RAISERROR(N'Tabele MainNovi, mainNoviKartice i MainNoviPrava ne postoje u ovoj bazi. Skripta je prekinuta.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Main int = (SELECT TOP (1) ID FROM dbo.MainNovi
                     WHERE LOWER(LTRIM(RTRIM(Naziv))) IN (N'podesavanja sistema', N'podešavanja sistema',
                                                          N'podesavanje sistema', N'podešavanje sistema')
                     ORDER BY ID);
IF @Main IS NULL
BEGIN
    RAISERROR(N'Modul Podešavanja sistema nije pronađen u MainNovi. Skripta je prekinuta.', 16, 1);
    RETURN;
END

-- Grupa NULL = kartica prvog nivoa (pločica u Podesavanje1); redosled kao u SifarniciGrupa.Grupe
DECLARE @kartice TABLE (Rb int IDENTITY(1,1), Grupa nvarchar(100) NULL, Naziv nvarchar(100) NOT NULL);
INSERT INTO @kartice (Grupa, Naziv) VALUES
    (NULL, N'Carina'), (NULL, N'Usluge i scenariji'), (NULL, N'Kontejneri i roba'),
    (NULL, N'Transport'), (NULL, N'Skladište'), (NULL, N'CIR'),
    (N'Carina', N'Carinarnice'), (N'Carina', N'Vrste carinskih postupaka'), (N'Carina', N'Vrste postupaka uvoza'),
    (N'Carina', N'Inspekcijski tretman'), (N'Carina', N'Tipovi komercijalnih dokumenata'),
    (N'Usluge i scenariji', N'Vrste manipulacija'), (N'Usluge i scenariji', N'Grupe manipulacija'),
    (N'Usluge i scenariji', N'Scenariji'), (N'Usluge i scenariji', N'Organizacione jedinice'),
    (N'Kontejneri i roba', N'Kvalitet kontejnera'), (N'Kontejneri i roba', N'Statusi kontejnera'),
    (N'Kontejneri i roba', N'Načini pakovanja'), (N'Kontejneri i roba', N'Vrste robe ADR'),
    (N'Kontejneri i roba', N'Vrste robe HS'), (N'Kontejneri i roba', N'Dirigacija kontejnera'),
    (N'Kontejneri i roba', N'Napomene za pozicioniranje'), (N'Kontejneri i roba', N'Predefinisane poruke'),
    (N'Transport', N'Vrste vozila'), (N'Transport', N'Statusi vozila'), (N'Transport', N'Kontejnerski terminali'),
    (N'Transport', N'Brodovi'), (N'Transport', N'Krajnje destinacije'), (N'Transport', N'Stanice'),
    (N'Transport', N'Serije kola'),
    (N'Skladište', N'Tipovi zona'), (N'Skladište', N'Tipovi skladišta'), (N'Skladište', N'Matični podaci'),
    (N'CIR', N'Greške'), (N'CIR', N'Delovi');

-- 1. Kartice grupa, pa kartice šifarnika pod svojom grupom
INSERT INTO dbo.mainNoviKartice (MainID, Parent, Naziv)
SELECT @Main, NULL, k.Naziv
FROM @kartice k
WHERE k.Grupa IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.mainNoviKartice x WHERE x.MainID = @Main AND x.Parent IS NULL AND LTRIM(RTRIM(x.Naziv)) = k.Naziv)
ORDER BY k.Rb;
PRINT N'Dodato kartica grupa: ' + CAST(@@ROWCOUNT AS nvarchar(10));

INSERT INTO dbo.mainNoviKartice (MainID, Parent, Naziv)
SELECT @Main, g.ID, k.Naziv
FROM @kartice k
CROSS APPLY (SELECT TOP (1) ID FROM dbo.mainNoviKartice
             WHERE MainID = @Main AND Parent IS NULL AND LTRIM(RTRIM(Naziv)) = k.Grupa ORDER BY ID) g
WHERE k.Grupa IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.mainNoviKartice x WHERE x.MainID = @Main AND x.Parent = g.ID AND LTRIM(RTRIM(x.Naziv)) = k.Naziv)
ORDER BY k.Rb;
PRINT N'Dodato kartica šifarnika: ' + CAST(@@ROWCOUNT AS nvarchar(10));

-- 2. Prava: korisnici koji već imaju neko pravo u modulu
DECLARE @nove TABLE (ID int NOT NULL);
INSERT INTO @nove (ID)
SELECT mk.ID
FROM dbo.mainNoviKartice mk
JOIN @kartice k ON LTRIM(RTRIM(mk.Naziv)) = k.Naziv
WHERE mk.MainID = @Main
  AND ((k.Grupa IS NULL AND mk.Parent IS NULL)
       OR mk.Parent = (SELECT TOP (1) ID FROM dbo.mainNoviKartice
                       WHERE MainID = @Main AND Parent IS NULL AND LTRIM(RTRIM(Naziv)) = k.Grupa ORDER BY ID));

INSERT INTO dbo.MainNoviPrava (MainID, KarticaID, Korisnik)
SELECT @Main, n.ID, u.Korisnik
FROM @nove n
CROSS JOIN (SELECT DISTINCT Korisnik FROM dbo.MainNoviPrava WHERE MainID = @Main) u
WHERE NOT EXISTS (SELECT 1 FROM dbo.MainNoviPrava x WHERE x.MainID = @Main AND x.KarticaID = n.ID AND x.Korisnik = u.Korisnik);
PRINT N'Dodato prava: ' + CAST(@@ROWCOUNT AS nvarchar(10));
DECLARE @uSkripti int = (SELECT COUNT(*) FROM @kartice), @uBazi int = (SELECT COUNT(*) FROM @nove);
PRINT N'Kartica u skripti: ' + CAST(@uSkripti AS nvarchar(10)) + N', pronađeno u bazi: ' + CAST(@uBazi AS nvarchar(10));
GO
SET NOEXEC OFF;
GO
