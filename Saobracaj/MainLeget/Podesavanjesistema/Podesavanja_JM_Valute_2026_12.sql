/* Podešavanja sistema: šifarnici Jedinice mere i Valute (pločice u Podesavanje1, Podesavanje1.Sifarnici.cs)
   14.12.2026.

   - Kartice "Jedinice mere" i "Valute" u modulu Podešavanja sistema (prvi nivo, kao Partneri). Naziv kartice mora biti isti
     kao tekst pločice: NewMain.OtvoriFormuSaPravom traži karticu po tekstu.
   - Prava: svaki korisnik koji ima neko pravo u modulu Podešavanja sistema dobija i ove dve kartice;
     ostalima prava dodeljuje administrator na ekranu za prava.
   Skripta se može pustiti više puta. */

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

DECLARE @kartice TABLE (Naziv nvarchar(50) NOT NULL);
INSERT INTO @kartice (Naziv) VALUES (N'Jedinice mere'), (N'Valute');

INSERT INTO dbo.mainNoviKartice (MainID, Parent, Naziv)
SELECT @Main, NULL, k.Naziv
FROM @kartice k
WHERE NOT EXISTS (SELECT 1 FROM dbo.mainNoviKartice x WHERE x.MainID = @Main AND x.Parent IS NULL AND LTRIM(RTRIM(x.Naziv)) = k.Naziv);
PRINT N'Dodato kartica: ' + CAST(@@ROWCOUNT AS nvarchar(10));

INSERT INTO dbo.MainNoviPrava (MainID, KarticaID, Korisnik)
SELECT @Main, mk.ID, u.Korisnik
FROM dbo.mainNoviKartice mk
JOIN @kartice k ON LTRIM(RTRIM(mk.Naziv)) = k.Naziv
CROSS JOIN (SELECT DISTINCT Korisnik FROM dbo.MainNoviPrava WHERE MainID = @Main) u
WHERE mk.MainID = @Main AND mk.Parent IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.MainNoviPrava x WHERE x.MainID = @Main AND x.KarticaID = mk.ID AND x.Korisnik = u.Korisnik);
PRINT N'Dodato prava: ' + CAST(@@ROWCOUNT AS nvarchar(10));
GO
SET NOEXEC OFF;
GO
