/* Carina – podaci za izveštaje Saglasnost za carinu i Carinsko obeležje (dbo.rpt_CarinskoObelezje)
   14.12.2026. Ekran: Carinsko skladište (pregled naloga) > Štampaj.

   1. Štampa je padala sa „Ambiguous column name 'SmestajniDokument'“: kolona postoji i na nalogu (RadniNalogSkladista)
      i na prijemnici (RNCarinskoSkladistePrijemnica). Broj C7 se upisuje na prijemnici (na nalogu je prazan), pa se uzima p.
   2. Vlasnik robe se traži u VlasniciRobe (RAZ-06), a ne u Partnerji: ista šifra u Partnerji je drugi partner.
      Vlasnik i nalogodavac su LEFT JOIN: nalog bez vlasnika ranije nije vraćao red, pa je izveštaj bio prazan.
   3. Magacinski broj je oznaka broj/godina (npr. 29/2026), kao u carinskoj knjizi i na nalogu (dbo.fnMagacinskiBrojOznaka).
   4. Nalog bez prijemnice sa stavkama (saglasnost se izdaje pre prijema) vraća jedan red sa podacima naloga: magacinski broj,
      vlasnik, nalogodavac, carinsko skladište; C7 sa magacinskog predmeta, inače sa naloga; datum, koleta i bruto su prazni.
   Ostalo je isto: jedan red po prijemnici naloga, koleta i bruto su zbir stavki prijemnice.

   Pre ove skripte mora biti puštena Carina_MagacinskiBrojGodina_2026_11.sql. Skripta se može pustiti više puta.
   Prethodna verzija procedure je na kraju fajla. */

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.fnMagacinskiBrojOznaka') IS NULL
BEGIN
    RAISERROR(N'GREŠKA: prvo pustiti Carina_MagacinskiBrojGodina_2026_11.sql; ova skripta se ne izvršava.', 16, 1);
    SET NOEXEC ON;   -- ostatak skripte se ne izvršava (isključuje se na kraju)
END
GO

CREATE OR ALTER PROCEDURE dbo.rpt_CarinskoObelezje
    @ID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.SmestajniDokument AS SmestajniDokument,
           p.Datum AS DatumSmestaja,
           SUM(ps.Koleta) AS Kolicina,
           SUM(ISNULL(ps.Bruto, 0)) AS BrutoMasa,
           dbo.fnMagacinskiBrojOznaka(rn.MagacinskiBroj) AS MagacinskiBroj,
           RTRIM(v.Naziv) AS VlasnikRobe,
           RTRIM(p2.PaNaziv) AS Nalogodavac,
           rn.CarinskoSkladiste AS BrojCS,
           ISNULL(rn.VrstaRobe, 0) AS VrstaRobe
    FROM dbo.RadniNalogSkladista AS rn
    INNER JOIN dbo.RNCarinskoSkladistePrijemnica p ON rn.ID = p.RN
    INNER JOIN dbo.RNCarinskoPrijemnicaStavke ps ON p.ID = ps.IDNadredjena
    LEFT JOIN dbo.VlasniciRobe v ON rn.VlasnikRobe = v.ID
    LEFT JOIN dbo.Partnerji p2 ON rn.Nalogodavac = p2.PaSifra
    WHERE rn.ID = @ID
    GROUP BY p.SmestajniDokument,
             p.Datum,
             rn.MagacinskiBroj,
             RTRIM(v.Naziv),
             RTRIM(p2.PaNaziv),
             rn.CarinskoSkladiste,
             ISNULL(rn.VrstaRobe, 0)

    UNION ALL

    -- nalog još nema prijemnicu sa stavkama: podaci sa naloga
    SELECT COALESCE((SELECT TOP 1 NULLIF(RTRIM(mp.BrojJCI), N'') FROM dbo.MagacinskiPredmet mp WHERE mp.RN = rn.ID ORDER BY mp.ID),
                    NULLIF(RTRIM(rn.SmestajniDokument), N'')),
           NULL, NULL, NULL,
           dbo.fnMagacinskiBrojOznaka(rn.MagacinskiBroj),
           RTRIM(v.Naziv),
           RTRIM(p2.PaNaziv),
           rn.CarinskoSkladiste,
           ISNULL(rn.VrstaRobe, 0)
    FROM dbo.RadniNalogSkladista AS rn
    LEFT JOIN dbo.VlasniciRobe v ON rn.VlasnikRobe = v.ID
    LEFT JOIN dbo.Partnerji p2 ON rn.Nalogodavac = p2.PaSifra
    WHERE rn.ID = @ID
      AND NOT EXISTS (SELECT 1
                      FROM dbo.RNCarinskoSkladistePrijemnica p
                      INNER JOIN dbo.RNCarinskoPrijemnicaStavke ps ON p.ID = ps.IDNadredjena
                      WHERE p.RN = rn.ID);
END
GO

PRINT 'Procedura dbo.rpt_CarinskoObelezje izmenjena.';
GO
SET NOEXEC OFF;
GO

/* Prethodna verzija (pre 14.12.2026):

CREATE PROCEDURE [dbo].[rpt_CarinskoObelezje]
    @ID INT
AS
BEGIN
    SET NOCOUNT ON;

   select SmestajniDokument as SmestajniDokument,p.Datum as DatumSmestaja,SUM(Koleta) as Kolicina,SUM(ISNULL(Bruto,0))as BrutoMasa,MagacinskiBroj as MagacinskiBroj,
	RTRIM(p1.PaNaziv) as VlasnikRobe,RTRIM(p2.PaNaziv) as Nalogodavac,CarinskoSkladiste as BrojCS,ISNULL(VrstaRobe,0) as VrstaRobe
	From RadniNalogSkladista as rn
	inner join RNCarinskoSkladistePrijemnica p on rn.ID=p.RN
	inner join RNCarinskoPrijemnicaStavke ps on p.ID=ps.IDNadredjena
	inner join Partnerji p1 on rn.VlasnikRobe=p1.PaSifra
	inner join Partnerji p2 on rn.Nalogodavac=p2.PaSifra
	where rn.ID=@ID
	GROUP BY    SmestajniDokument,
				p.Datum,
				MagacinskiBroj,
				RTRIM(p1.PaNaziv),
				RTRIM(p2.PaNaziv),
				CarinskoSkladiste,
				ISNULL(VrstaRobe, 0);
END
*/
