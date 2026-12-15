/*
    Lokomotive u bazi firme: broj, naziv, aktivnost i napomena u dbo.ZelLokomotive.
    U Amtegri su ova polja na sredstvu Servisa (ServisSredstva, 1:1 sa ZelLokomotive); baza firme nema modul Servis,
    pa se čuvaju u samoj tabeli lokomotiva (odluka korisnika 12.12.2026). Pravila su ista kao u Amtegri:
    broj je obavezan i jedinstven (razmaci svedeni na jedan), prazan naziv = broj lokomotive.
    Pušta se posle Zeleznicki_Sema_2026_12.sql. Skripta se može pustiti više puta.
*/
SET XACT_ABORT ON;
BEGIN TRY
    IF OBJECT_ID(N'dbo.ZelLokomotive', N'U') IS NULL
        RAISERROR(N'Tabela ZelLokomotive ne postoji. Prvo pustiti Zeleznicki_Sema_2026_12.sql.', 16, 1);
    BEGIN TRANSACTION;
    IF COL_LENGTH(N'dbo.ZelLokomotive', N'Broj') IS NULL
        ALTER TABLE dbo.ZelLokomotive ADD Broj nvarchar(30) NULL;
    IF COL_LENGTH(N'dbo.ZelLokomotive', N'Naziv') IS NULL
        ALTER TABLE dbo.ZelLokomotive ADD Naziv nvarchar(100) NULL;
    IF COL_LENGTH(N'dbo.ZelLokomotive', N'isActive') IS NULL
        ALTER TABLE dbo.ZelLokomotive ADD isActive bit NOT NULL CONSTRAINT DF_ZelLokomotive_isActive DEFAULT 1;
    IF COL_LENGTH(N'dbo.ZelLokomotive', N'Napomena') IS NULL
        ALTER TABLE dbo.ZelLokomotive ADD Napomena nvarchar(500) NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ZelLokomotive') AND name = N'UX_ZelLokomotive_Broj')
        EXEC(N'CREATE UNIQUE INDEX UX_ZelLokomotive_Broj ON dbo.ZelLokomotive(Broj) WHERE Broj IS NOT NULL;');
    COMMIT TRANSACTION;
    PRINT N'ZelLokomotive: Broj, Naziv, isActive, Napomena.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @greska nvarchar(4000) = ERROR_MESSAGE();
    RAISERROR(N'Zeleznicki_Lokomotive: %s', 16, 1, @greska);
END CATCH;
GO
