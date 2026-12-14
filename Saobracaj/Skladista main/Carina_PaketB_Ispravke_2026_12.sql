/* =============================================================================================
   Carinsko skladište, paket B (decembar 2026): ispravke iz testa SC1–SC5 (Carina-Test-Izmena-Izvestaj-10.md).

   1. Nalaz 14: kolona C7 u razduženju je bila prazna. sp_Razduzenje_Naimenovanja je čitala broj C7 sa naloga
      (RadniNalogSkladista.SmestajniDokument), a on je na magacinskom predmetu (MagacinskiPredmet.BrojJCI).
      Sada: broj sa predmeta, inače sa naloga. Ostalo u proceduri je isto.
   2. Nalaz 4: naimenovanja bez RB dobijaju sledeći RB u svom magacinskom predmetu (jednokratno; nova dobija program).

   Pušta se posle Carina_Izlaz_2026_11.sql. Skripta se može pustiti više puta.
   ============================================================================================= */
SET NOCOUNT ON;
GO
CREATE OR ALTER PROCEDURE dbo.sp_Razduzenje_Naimenovanja
    @MagacinskiBroj int = NULL,
    @IDRazduzenja   int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT n.ID AS IDNaimenovanja, rns.MagacinskiBroj, mp.ID AS MagacinskiPredmet,
           RTRIM(CONVERT(nvarchar(100), COALESCE(NULLIF(RTRIM(CONVERT(nvarchar(100), mp.BrojJCI)), N''), rns.SmestajniDokument, N''))) AS C7,   -- nalaz 14
           n.RB, RTRIM(CONVERT(nvarchar(500), n.Naimenovanje)) AS Naimenovanje,
           RTRIM(CONVERT(nvarchar(20), n.NHM)) AS NHM,
           RTRIM(CONVERT(nvarchar(20), n.Valuta)) AS Valuta,
           ISNULL(n.Koleta, 0) AS PrijavljenoKoleta, ISNULL(n.Neto, 0) AS PrijavljenoNeto,
           ISNULL(n.Bruto, 0) AS PrijavljenoBruto, ISNULL(n.Vrednost, 0) AS PrijavljenoVrednost,
           ISNULL(d.Koleta, 0) AS RazduzenoKoleta, ISNULL(d.Neto, 0) AS RazduzenoNeto,
           ISNULL(d.Bruto, 0) AS RazduzenoBruto, ISNULL(d.Vrednost, 0) AS RazduzenoVrednost,
           ISNULL(o.Koleta, 0) AS Koleta, ISNULL(o.Neto, 0) AS Neto, ISNULL(o.Bruto, 0) AS Bruto, ISNULL(o.Vrednost, 0) AS Vrednost
    FROM dbo.RNCarinskoStavke n
    JOIN dbo.MagacinskiPredmet mp ON mp.ID = n.IDNadredjena
    JOIN dbo.RadniNalogSkladista rns ON rns.ID = mp.RN
    OUTER APPLY (SELECT SUM(rs.Koleta) AS Koleta, SUM(rs.Neto) AS Neto, SUM(rs.Bruto) AS Bruto, SUM(rs.Vrednost) AS Vrednost
                 FROM dbo.RNCarinskoRazduzenjeStavka rs
                 WHERE rs.IDNaimenovanja = n.ID AND rs.IDRazduzenja <> ISNULL(@IDRazduzenja, -1)) d
    OUTER APPLY (SELECT rs.Koleta, rs.Neto, rs.Bruto, rs.Vrednost
                 FROM dbo.RNCarinskoRazduzenjeStavka rs
                 WHERE rs.IDNaimenovanja = n.ID AND rs.IDRazduzenja = @IDRazduzenja) o
    WHERE (@MagacinskiBroj IS NOT NULL AND rns.MagacinskiBroj = @MagacinskiBroj)
       OR (@IDRazduzenja IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.RNCarinskoRazduzenjeStavka rs
                                                  WHERE rs.IDRazduzenja = @IDRazduzenja AND rs.IDNaimenovanja = n.ID))
    ORDER BY rns.MagacinskiBroj, n.RB;
END
GO

-- Nalaz 4: RB za naimenovanja bez RB (posle najvećeg RB u istom predmetu, po ID-u)
;WITH bez AS (
    SELECT n.ID, n.IDNadredjena,
           ROW_NUMBER() OVER (PARTITION BY n.IDNadredjena ORDER BY n.ID) AS rbBez,
           (SELECT ISNULL(MAX(x.RB), 0) FROM dbo.RNCarinskoStavke x WHERE x.IDNadredjena = n.IDNadredjena) AS najveci
    FROM dbo.RNCarinskoStavke n
    WHERE n.RB IS NULL)
UPDATE n SET RB = b.najveci + b.rbBez
FROM dbo.RNCarinskoStavke n JOIN bez b ON b.ID = n.ID;
PRINT 'Naimenovanja kojima je dodeljen RB: ' + CONVERT(varchar(10), @@ROWCOUNT);
GO
PRINT 'Paket B: sp_Razduzenje_Naimenovanja je spremna.';
GO
