/*  Pregled prava po korisniku za Leget+ (NewMain)

    Samo čitanje: svi upiti su SELECT, ništa se ne upisuje i ne briše.
    Pokreće se ručno u SSMS-u, nad bazom TESTIRANJE (ili produkcijom, samo radi pregleda).
    Uz docs/MENI-KATALOG.md (faza 0 plana PLAN-LEGET-PLUS-NOVI-DIZAJN.md).

    Tabele (kako ih koristi kod):
      MainNovi         ID, Naziv                 modul; Naziv = tekst dugmeta u levom meniju (poređenje lower/trim)
      mainNoviKartice  ID, MainID, Parent, Naziv kartica; Parent NULL = prvi nivo ispod modula
      MainNoviPrava    Korisnik, MainID, KarticaID
                       KarticaID = 0  -> pravo na modul (čvor modula čekiran u AdministracijaPravoPristupa)
                       KarticaID > 0  -> pravo na karticu

    Kako kod danas odlučuje (NewMain.cs):
      - modul se vidi ako korisnik ima BILO KOJI red u MainNoviPrava za taj MainID (PravaMain)
      - pločica sa proverom (OtvoriFormuSaPravom) traži karticu po nazivu pod karticom iz koje se došlo
        i proverava samo tu karticu (ProveraPrava); do nje se ionako stiže samo kroz kartice iznad nje
      - u novom meniju sa pretragom (faza 3) forma se otvara samo uz pravo na karticu I sve kartice iznad nje;
        kolona "Dostupna" u upitu 1 pokazuje baš to

    Promenljiva @Korisnik: korisničko ime kao u tabeli Korisnici; NULL = svi korisnici.
*/

SET NOCOUNT ON;

DECLARE @Korisnik nvarchar(50) = N'test';


/* 1. Prava po korisniku: jedan red po kartici
      PravoNaKarticu  = postoji red u MainNoviPrava za tu karticu (isti MainID, kao u ProveraPrava)
      Dostupna        = pravo na karticu i na sve kartice iznad nje                                  */
WITH Stablo AS (
    SELECT  k.ID, k.MainID, k.Parent, 1 AS Nivo,
            CAST(RTRIM(k.Naziv) AS nvarchar(2000))            AS Putanja,
            CAST(',' + CAST(k.ID AS varchar(12)) + ',' AS varchar(2000)) AS Lanac   -- ID-jevi od prvog nivoa do kartice
    FROM    mainNoviKartice k
    WHERE   k.Parent IS NULL
    UNION ALL
    SELECT  d.ID, d.MainID, d.Parent, s.Nivo + 1,
            CAST(s.Putanja + N' › ' + RTRIM(d.Naziv) AS nvarchar(2000)),
            CAST(s.Lanac + CAST(d.ID AS varchar(12)) + ',' AS varchar(2000))
    FROM    mainNoviKartice d
    INNER JOIN Stablo s ON s.ID = d.Parent
),
Kor AS (
    SELECT DISTINCT RTRIM(k.Korisnik) AS Korisnik
    FROM   Korisnici k
    WHERE  @Korisnik IS NULL OR RTRIM(k.Korisnik) = @Korisnik
)
SELECT  kor.Korisnik,
        m.ID                AS MainID,
        RTRIM(m.Naziv)      AS Modul,
        CASE WHEN EXISTS (SELECT 1 FROM MainNoviPrava p
                          WHERE p.Korisnik = kor.Korisnik AND p.MainID = m.ID)
             THEN 'da' ELSE 'ne' END                     AS ModulVidljiv,
        s.ID                AS KarticaID,
        s.Nivo,
        s.Putanja,
        CASE WHEN EXISTS (SELECT 1 FROM MainNoviPrava p
                          WHERE p.Korisnik = kor.Korisnik AND p.MainID = s.MainID AND p.KarticaID = s.ID)
             THEN 'da' ELSE 'ne' END                     AS PravoNaKarticu,
        CASE WHEN NOT EXISTS (
                    SELECT 1
                    FROM   mainNoviKartice pr
                    WHERE  s.Lanac LIKE '%,' + CAST(pr.ID AS varchar(12)) + ',%'
                      AND  NOT EXISTS (SELECT 1 FROM MainNoviPrava p
                                       WHERE p.Korisnik = kor.Korisnik AND p.MainID = pr.MainID AND p.KarticaID = pr.ID))
             THEN 'da' ELSE 'ne' END                     AS Dostupna
FROM    Kor kor
CROSS JOIN Stablo s
INNER JOIN MainNovi m ON m.ID = s.MainID
ORDER BY kor.Korisnik, m.ID, s.Putanja
OPTION (MAXRECURSION 50);


/* 2. Sažetak po korisniku i modulu */
WITH Kor AS (
    SELECT DISTINCT RTRIM(k.Korisnik) AS Korisnik
    FROM   Korisnici k
    WHERE  @Korisnik IS NULL OR RTRIM(k.Korisnik) = @Korisnik
)
SELECT  kor.Korisnik,
        m.ID            AS MainID,
        RTRIM(m.Naziv)  AS Modul,
        (SELECT COUNT(*) FROM mainNoviKartice k WHERE k.MainID = m.ID)                       AS KarticaUModulu,
        (SELECT COUNT(DISTINCT p.KarticaID) FROM MainNoviPrava p
         WHERE p.Korisnik = kor.Korisnik AND p.MainID = m.ID AND p.KarticaID > 0)            AS KarticaSaPravom,
        CASE WHEN EXISTS (SELECT 1 FROM MainNoviPrava p
                          WHERE p.Korisnik = kor.Korisnik AND p.MainID = m.ID AND p.KarticaID = 0)
             THEN 'da' ELSE 'ne' END                                                        AS PravoNaModul,
        CASE WHEN EXISTS (SELECT 1 FROM MainNoviPrava p
                          WHERE p.Korisnik = kor.Korisnik AND p.MainID = m.ID)
             THEN 'da' ELSE 'ne' END                                                        AS ModulVidljiv
FROM    Kor kor
CROSS JOIN MainNovi m
ORDER BY kor.Korisnik, m.ID;


/* 3. Neobični redovi u pravima (nijedan ne bi trebalo da postoji, osim ako je namerno) */

-- 3a. pravo na karticu koja ne postoji, ili kartica pripada drugom modulu (kod je tada ne priznaje)
SELECT  p.Korisnik, p.MainID, p.KarticaID, k.MainID AS MainIDKartice, RTRIM(k.Naziv) AS Kartica,
        CASE WHEN k.ID IS NULL THEN 'kartica ne postoji' ELSE 'drugi MainID' END AS Problem
FROM    MainNoviPrava p
LEFT JOIN mainNoviKartice k ON k.ID = p.KarticaID
WHERE   p.KarticaID <> 0
  AND   (k.ID IS NULL OR k.MainID <> p.MainID)
  AND   (@Korisnik IS NULL OR RTRIM(p.Korisnik) = @Korisnik)
ORDER BY p.Korisnik, p.MainID, p.KarticaID;

-- 3b. pravo na karticu bez prava na karticu iznad nje (kroz današnji meni do nje se ne stiže)
SELECT  RTRIM(p.Korisnik) AS Korisnik, k.MainID, k.ID AS KarticaID, RTRIM(k.Naziv) AS Kartica,
        r.ID AS RoditeljID, RTRIM(r.Naziv) AS Roditelj
FROM    MainNoviPrava p
INNER JOIN mainNoviKartice k ON k.ID = p.KarticaID AND k.MainID = p.MainID
INNER JOIN mainNoviKartice r ON r.ID = k.Parent
WHERE   NOT EXISTS (SELECT 1 FROM MainNoviPrava p2
                    WHERE p2.Korisnik = p.Korisnik AND p2.MainID = r.MainID AND p2.KarticaID = r.ID)
  AND   (@Korisnik IS NULL OR RTRIM(p.Korisnik) = @Korisnik)
ORDER BY p.Korisnik, k.MainID, k.ID;

-- 3c. dupli red prava (isti korisnik, modul i kartica)
SELECT  RTRIM(p.Korisnik) AS Korisnik, p.MainID, p.KarticaID, COUNT(*) AS Puta
FROM    MainNoviPrava p
WHERE   (@Korisnik IS NULL OR RTRIM(p.Korisnik) = @Korisnik)
GROUP BY RTRIM(p.Korisnik), p.MainID, p.KarticaID
HAVING  COUNT(*) > 1
ORDER BY Korisnik, p.MainID, p.KarticaID;

-- 3d. korisnik u pravima koga nema u tabeli Korisnici
SELECT DISTINCT RTRIM(p.Korisnik) AS Korisnik
FROM   MainNoviPrava p
WHERE  NOT EXISTS (SELECT 1 FROM Korisnici k WHERE RTRIM(k.Korisnik) = RTRIM(p.Korisnik));


/* 4. Kartice sa istim nazivom pod istim roditeljem
      GetKarticaId poredi naziv bez razlike velikih/malih slova i sa sabijenim razmacima i prelomima reda,
      pa vraća prvu nađenu; druga kartica istog naziva se nikad ne proverava.
      Ovde je poređenje približno: prelomi reda i tab postaju razmak, višestruki razmaci se ne sabijaju.   */
SELECT  k.MainID, RTRIM(m.Naziv) AS Modul, k.Parent, RTRIM(r.Naziv) AS Roditelj,
        LOWER(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(k.Naziv, CHAR(13), ' '), CHAR(10), ' '), CHAR(9), ' ')))) AS NazivZaPoredjenje,
        COUNT(*) AS Kartica,
        MIN(k.ID) AS PrvaID, MAX(k.ID) AS PoslednjaID
FROM    mainNoviKartice k
INNER JOIN MainNovi m ON m.ID = k.MainID
LEFT JOIN mainNoviKartice r ON r.ID = k.Parent
GROUP BY k.MainID, m.Naziv, k.Parent, r.Naziv,
         LOWER(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(k.Naziv, CHAR(13), ' '), CHAR(10), ' '), CHAR(9), ' '))))
HAVING  COUNT(*) > 1
ORDER BY k.MainID, k.Parent;


/* 5. Celo stablo kartica bez korisnika (za poređenje sa katalogom: svaka pločica sa proverom prava
      mora imati karticu na istoj putanji)                                                          */
WITH Stablo AS (
    SELECT  k.ID, k.MainID, k.Parent, 1 AS Nivo,
            CAST(RTRIM(k.Naziv) AS nvarchar(2000)) AS Putanja
    FROM    mainNoviKartice k
    WHERE   k.Parent IS NULL
    UNION ALL
    SELECT  d.ID, d.MainID, d.Parent, s.Nivo + 1,
            CAST(s.Putanja + N' › ' + RTRIM(d.Naziv) AS nvarchar(2000))
    FROM    mainNoviKartice d
    INNER JOIN Stablo s ON s.ID = d.Parent
)
SELECT  m.ID AS MainID, RTRIM(m.Naziv) AS Modul, s.ID AS KarticaID, s.Parent, s.Nivo, s.Putanja,
        (SELECT COUNT(DISTINCT p.Korisnik) FROM MainNoviPrava p
         WHERE p.MainID = s.MainID AND p.KarticaID = s.ID) AS Korisnika
FROM    Stablo s
INNER JOIN MainNovi m ON m.ID = s.MainID
ORDER BY m.ID, s.Putanja
OPTION (MAXRECURSION 50);

-- kartice čiji roditelj ne postoji (ne vide se ni u stablu iznad, ni u ekranu za dodelu prava)
SELECT k.ID, k.MainID, k.Parent, RTRIM(k.Naziv) AS Kartica
FROM   mainNoviKartice k
WHERE  k.Parent IS NOT NULL
  AND  NOT EXISTS (SELECT 1 FROM mainNoviKartice r WHERE r.ID = k.Parent);
