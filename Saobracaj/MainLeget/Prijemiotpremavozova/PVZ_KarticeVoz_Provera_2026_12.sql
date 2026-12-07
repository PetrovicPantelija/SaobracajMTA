/* =============================================================================================
   Prijem i otprema vozova: provera kartica i prava (PVZ-22). Skripta samo čita, ništa ne menja.

   Do sada su dugmad proveravala pravo na pogrešnu karticu:
     PrijemIOtpremaVozova1:   „Prijem“       je proveravao „Zadaci intermodalni dispećer“
                              „Otprema“      je proveravao „Depo cnt“
     frmPrijemIOtpremaVozova4: „Gate out voz“ je proveravao „Gate in voz“
   Sada svako dugme proverava svoju karticu. Ako kartica „Prijem“, „Otprema“ ili „Gate out voz“ ne postoji
   pod istom nadređenom karticom kao pogrešna, dugme javlja „Kartica ... nije pronađena u bazi za ovaj modul“.
   Korisnik koji je imao samo pogrešno pravo dobija „Nemate pravo pristupa“, dok mu se pravo ne dodeli
   u Administraciji prava pristupa.

   Rezultat (obe tabele) poslati nazad.
   ============================================================================================= */
SET NOCOUNT ON;

-- 1. Kartice sa tim nazivima, sa nadređenom karticom i brojem korisnika koji imaju pravo
SELECT k.MainID, k.ID, k.Naziv, k.Parent, p.Naziv AS Nadredjena,
       (SELECT COUNT(DISTINCT pr.Korisnik) FROM dbo.MainNoviPrava pr
        WHERE pr.MainID = k.MainID AND pr.KarticaID = k.ID) AS [Korisnika sa pravom]
FROM dbo.mainNoviKartice k
LEFT JOIN dbo.mainNoviKartice p ON p.ID = k.Parent
WHERE LTRIM(RTRIM(k.Naziv)) IN (N'Prijem', N'Otprema', N'Zadaci intermodalni dispećer', N'Depo cnt', N'Gate in voz', N'Gate out voz')
ORDER BY k.MainID, k.Parent, k.Naziv;

-- 2. Korisnici koji imaju staro (pogrešno) pravo, a nemaju pravo na karticu koju dugme sada proverava
;WITH Par AS
(
    SELECT * FROM (VALUES (N'Zadaci intermodalni dispećer', N'Prijem'),
                          (N'Depo cnt', N'Otprema'),
                          (N'Gate in voz', N'Gate out voz')) v (Staro, Novo)
)
SELECT DISTINCT pr.Korisnik, ks.MainID, ks.Naziv AS [Imao pravo kroz], kn.Naziv AS [Treba pravo na], kn.ID AS [ID kartice],
       CASE WHEN kn.ID IS NULL THEN N'kartica ne postoji' ELSE N'nema pravo' END AS Stanje
FROM Par
JOIN dbo.mainNoviKartice ks ON LTRIM(RTRIM(ks.Naziv)) = Par.Staro
JOIN dbo.MainNoviPrava pr ON pr.MainID = ks.MainID AND pr.KarticaID = ks.ID
LEFT JOIN dbo.mainNoviKartice kn ON kn.MainID = ks.MainID AND ISNULL(kn.Parent, 0) = ISNULL(ks.Parent, 0)
                                AND LTRIM(RTRIM(kn.Naziv)) = Par.Novo
WHERE kn.ID IS NULL
   OR NOT EXISTS (SELECT 1 FROM dbo.MainNoviPrava x WHERE x.Korisnik = pr.Korisnik AND x.MainID = kn.MainID AND x.KarticaID = kn.ID)
ORDER BY ks.MainID, pr.Korisnik;
