/* =============================================================================================
   Nalog za prijem: kolona Izvor na naimenovanjima (27.12.2026)

   Izvor je pošiljka: kontejner, vagon ili kamion sa naloga iz kog naimenovanje stiže (isto kao kolona Izvor na
   stavkama prijemnice, skripta Carina_PrijemnicaIzvor_2026_12.sql). Program upisuje broj (tekst), ne ID, jer nalog
   pri Snimi ponovo upisuje kontejnere (RNCarinskoKontejner.ID se menja).

   Šta radi: RNCarinskoStavke dobija kolonu Izvor nvarchar(50) NULL. Ništa drugo se ne menja.
   Procedure InsertCarinskoStavke i UpdateCarinskoStavke upisuju sa spiskom kolona, pa rade i dalje; Izvor program
   upisuje posebnim UPDATE-om posle njih (frmNalogPrijem.Izvor.cs).

   Dok skripta nije puštena, polje i kolona Izvor se na nalogu ne prikazuju i ne snimaju.
   Skripta se može pustiti više puta. Pušta se za svaku firmu koja koristi carinsko skladište.
   ============================================================================================= */
SET NOCOUNT ON;
GO

IF OBJECT_ID('dbo.RNCarinskoStavke', 'U') IS NULL
    RAISERROR('Tabela dbo.RNCarinskoStavke ne postoji u ovoj bazi.', 16, 1);
ELSE IF COL_LENGTH('dbo.RNCarinskoStavke', 'Izvor') IS NULL
BEGIN
    ALTER TABLE dbo.RNCarinskoStavke ADD Izvor nvarchar(50) NULL;
    PRINT 'Dodata kolona RNCarinskoStavke.Izvor.';
END
ELSE
    PRINT 'Kolona RNCarinskoStavke.Izvor već postoji.';
GO
