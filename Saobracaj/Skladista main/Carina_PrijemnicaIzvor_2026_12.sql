/* =============================================================================================
   Prijemnica: kolona Izvor na stavkama (27.12.2026)

   Izvor je kontejner, vagon ili kamion sa naloga za prijem iz kog je roba stigla (do sada se upisivao u Napomenu).
   Program upisuje broj (tekst), ne ID, jer nalog pri Snimi ponovo upisuje kontejnere (RNCarinskoKontejner.ID se menja).

   Šta radi: RNCarinskoPrijemnicaStavke dobija kolonu Izvor nvarchar(50) NULL. Ništa drugo se ne menja.
   Procedure InsertRNCarinskoPrijemnicaStavke i sp_PrijemnicaStavka_Snimi upisuju sa spiskom kolona, pa rade i dalje;
   Izvor program upisuje posebnim UPDATE-om u istoj transakciji (Prijemnica.Izvor.cs).

   Dok skripta nije puštena, kolona Izvor se na prijemnici ne prikazuje i ne snima.
   Skripta se može pustiti više puta. Pušta se za svaku firmu koja koristi carinsko skladište.
   ============================================================================================= */
SET NOCOUNT ON;
GO

IF OBJECT_ID('dbo.RNCarinskoPrijemnicaStavke', 'U') IS NULL
    RAISERROR('Tabela dbo.RNCarinskoPrijemnicaStavke ne postoji u ovoj bazi.', 16, 1);
ELSE IF COL_LENGTH('dbo.RNCarinskoPrijemnicaStavke', 'Izvor') IS NULL
BEGIN
    ALTER TABLE dbo.RNCarinskoPrijemnicaStavke ADD Izvor nvarchar(50) NULL;
    PRINT 'Dodata kolona RNCarinskoPrijemnicaStavke.Izvor.';
END
ELSE
    PRINT 'Kolona RNCarinskoPrijemnicaStavke.Izvor već postoji.';
GO
