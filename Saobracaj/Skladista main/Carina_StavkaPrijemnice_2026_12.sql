/* =============================================================================================
   Carina: otprema i otpremnica čuvaju ID stavke prijemnice (OSK-05)

   Do sada su se otpremljeno (RNCarinskoSkladisteOtpremnicaStavke) i rezervisano (RNCarinskoSkladisteOtpremaStavkePom)
   oduzimali od lagera po tekstu: prijemnica, tarifni broj, naziv, naimenovanje, JM, valuta, pozicija i vrsta palete.
   Posle promene naziva ili pozicije rezervacija se više nije oduzimala, pa je druga otprema mogla da uzme istu robu.

   Šta radi:
     1. Kolona IDStavkePrijemnice (RNCarinskoPrijemnicaStavke.ID) u RNCarinskoSkladisteOtpremaStavkePom
        i RNCarinskoSkladisteOtpremnicaStavke.
     2. Postojeći redovi dobijaju ID samo kad ih tekst vezuje za tačno jednu stavku prijemnice.
        Ostali ostaju bez ID-ja i aplikacija ih vezuje po tekstu, kao do sada.
     3. Procedura sp_Otpremnica_PoveziStavkePrijemnice: posle čuvanja otpremnice (Otpremnica, „Sačuvaj“)
        stavke otpremnice dobijaju ID iz otpreme istog naloga (isti RB i tekst), a ako to ne uspe,
        iz jedine stavke prijemnice sa istim tekstom.
     4. Izveštaj: koliko redova je povezano, a koliko nije.

   Postojeće procedure (InsertRnCarinskoSkladisteOtpremaStavkePom, InsertRNCarinskoSkladisteOtpremnica,
   UpdateRNCarinskoSkladisteOtpremnica) se ne menjaju: ID upisuje aplikacija posle njihovog poziva.
   Bez ove skripte aplikacija radi kao ranije (veza po tekstu).

   Skripta se može pustiti više puta. Pre puštanja napraviti rezervnu kopiju baze.
   Rezultat (poruke i tabele) poslati nazad.
   ============================================================================================= */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID('dbo.RNCarinskoSkladisteOtpremaStavkePom', 'U') IS NULL OR OBJECT_ID('dbo.RNCarinskoSkladisteOtpremnicaStavke', 'U') IS NULL
   OR OBJECT_ID('dbo.RNCarinskoSkladisteOtpremnica', 'U') IS NULL OR OBJECT_ID('dbo.RNCarinskoPrijemnicaStavke', 'U') IS NULL
BEGIN
    RAISERROR(N'GREŠKA: nema tabela otpreme, otpremnice ili prijemnice. Skripta se ne izvršava.', 16, 1);
    SET NOEXEC ON;   -- ostatak skripte se ne izvršava (isključuje se na kraju)
END
GO

/* ---------------------------------------------------------------------------------------------
   1. Kolone
   --------------------------------------------------------------------------------------------- */
IF COL_LENGTH('dbo.RNCarinskoSkladisteOtpremaStavkePom', 'IDStavkePrijemnice') IS NULL
BEGIN
    ALTER TABLE dbo.RNCarinskoSkladisteOtpremaStavkePom ADD IDStavkePrijemnice int NULL;   -- RNCarinskoPrijemnicaStavke.ID
    PRINT 'Dodata kolona RNCarinskoSkladisteOtpremaStavkePom.IDStavkePrijemnice.';
END
IF COL_LENGTH('dbo.RNCarinskoSkladisteOtpremnicaStavke', 'IDStavkePrijemnice') IS NULL
BEGIN
    ALTER TABLE dbo.RNCarinskoSkladisteOtpremnicaStavke ADD IDStavkePrijemnice int NULL;   -- RNCarinskoPrijemnicaStavke.ID
    PRINT 'Dodata kolona RNCarinskoSkladisteOtpremnicaStavke.IDStavkePrijemnice.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RNCarinskoSkladisteOtpremaStavkePom_IDStavkePrijemnice'
               AND object_id = OBJECT_ID('dbo.RNCarinskoSkladisteOtpremaStavkePom'))
    CREATE INDEX IX_RNCarinskoSkladisteOtpremaStavkePom_IDStavkePrijemnice
        ON dbo.RNCarinskoSkladisteOtpremaStavkePom (IDStavkePrijemnice);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RNCarinskoSkladisteOtpremnicaStavke_IDStavkePrijemnice'
               AND object_id = OBJECT_ID('dbo.RNCarinskoSkladisteOtpremnicaStavke'))
    CREATE INDEX IX_RNCarinskoSkladisteOtpremnicaStavke_IDStavkePrijemnice
        ON dbo.RNCarinskoSkladisteOtpremnicaStavke (IDStavkePrijemnice);
GO

/* ---------------------------------------------------------------------------------------------
   2. Procedura: stavke otpremnice dobijaju ID stavke prijemnice
      @IDOtpremnice NULL = sve otpremnice (koristi se u delu 3).
      Pozicija stavke prijemnice je naziv skladišta (Skladista.Naziv), kao u Otpremi i Pregledu lagera.
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.sp_Otpremnica_PoveziStavkePrijemnice
    @IDOtpremnice int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- a) iz otpreme istog naloga: isti RB i tekst
    UPDATE st SET IDStavkePrijemnice = k.ID
    FROM dbo.RNCarinskoSkladisteOtpremnicaStavke st
    JOIN dbo.RNCarinskoSkladisteOtpremnica ot ON ot.ID = st.IDNadredjena
    CROSS APPLY (SELECT MIN(pom.IDStavkePrijemnice) AS ID, COUNT(DISTINCT pom.IDStavkePrijemnice) AS Broj
                 FROM dbo.RNCarinskoSkladisteOtpremaStavkePom pom
                 WHERE pom.IDNadredjena = ot.RN
                   AND pom.RB = st.RB
                   AND pom.IDStavkePrijemnice IS NOT NULL
                   AND ISNULL(CONVERT(nvarchar(50), pom.NHM), N'') = ISNULL(CONVERT(nvarchar(50), st.NHM), N'')
                   AND RTRIM(ISNULL(pom.Naziv, N'')) = RTRIM(ISNULL(st.Naziv, N''))
                   AND RTRIM(ISNULL(pom.Naimenovanje, N'')) = RTRIM(ISNULL(st.Naimenovanje, N''))
                   AND RTRIM(ISNULL(pom.Pozicija, N'')) = RTRIM(ISNULL(st.Pozicija, N''))
                   AND ISNULL(pom.VrstaPaleta, 0) = ISNULL(st.VrstaPaleta, 0)) k
    WHERE st.IDStavkePrijemnice IS NULL
      AND (@IDOtpremnice IS NULL OR st.IDNadredjena = @IDOtpremnice)
      AND k.Broj = 1;

    -- b) iz otpreme istog naloga: isti tekst, bez obzira na RB, samo kad je jedna stavka
    UPDATE st SET IDStavkePrijemnice = k.ID
    FROM dbo.RNCarinskoSkladisteOtpremnicaStavke st
    JOIN dbo.RNCarinskoSkladisteOtpremnica ot ON ot.ID = st.IDNadredjena
    CROSS APPLY (SELECT MIN(pom.IDStavkePrijemnice) AS ID, COUNT(DISTINCT pom.IDStavkePrijemnice) AS Broj
                 FROM dbo.RNCarinskoSkladisteOtpremaStavkePom pom
                 WHERE pom.IDNadredjena = ot.RN
                   AND pom.IDStavkePrijemnice IS NOT NULL
                   AND ISNULL(CONVERT(nvarchar(50), pom.NHM), N'') = ISNULL(CONVERT(nvarchar(50), st.NHM), N'')
                   AND RTRIM(ISNULL(pom.Naziv, N'')) = RTRIM(ISNULL(st.Naziv, N''))
                   AND RTRIM(ISNULL(pom.Naimenovanje, N'')) = RTRIM(ISNULL(st.Naimenovanje, N''))
                   AND RTRIM(ISNULL(pom.JM, N'')) = RTRIM(ISNULL(st.JM, N''))
                   AND RTRIM(ISNULL(pom.Valuta, N'')) = RTRIM(ISNULL(st.Valuta, N''))
                   AND RTRIM(ISNULL(pom.Pozicija, N'')) = RTRIM(ISNULL(st.Pozicija, N''))
                   AND ISNULL(pom.VrstaPaleta, 0) = ISNULL(st.VrstaPaleta, 0)) k
    WHERE st.IDStavkePrijemnice IS NULL
      AND (@IDOtpremnice IS NULL OR st.IDNadredjena = @IDOtpremnice)
      AND k.Broj = 1;

    -- c) iz prijemnice otpremnice: jedina stavka sa istim tekstom
    UPDATE st SET IDStavkePrijemnice = k.ID
    FROM dbo.RNCarinskoSkladisteOtpremnicaStavke st
    JOIN dbo.RNCarinskoSkladisteOtpremnica ot ON ot.ID = st.IDNadredjena
    CROSS APPLY (SELECT MIN(s.ID) AS ID, COUNT(DISTINCT s.ID) AS Broj
                 FROM dbo.RNCarinskoPrijemnicaStavke s
                 LEFT JOIN dbo.Skladista skl ON s.Pozicija = skl.Naziv
                 WHERE s.IDNadredjena = ot.Prijemnica
                   AND ISNULL(CONVERT(nvarchar(50), s.NHM), N'') = ISNULL(CONVERT(nvarchar(50), st.NHM), N'')
                   AND RTRIM(ISNULL(s.Naziv, N'')) = RTRIM(ISNULL(st.Naziv, N''))
                   AND RTRIM(ISNULL(s.Naimenovanje, N'')) = RTRIM(ISNULL(st.Naimenovanje, N''))
                   AND RTRIM(ISNULL(s.JM, N'')) = RTRIM(ISNULL(st.JM, N''))
                   AND RTRIM(ISNULL(s.Valuta, N'')) = RTRIM(ISNULL(st.Valuta, N''))
                   AND RTRIM(ISNULL(ISNULL(skl.Naziv, s.Pozicija), N'')) = RTRIM(ISNULL(st.Pozicija, N''))
                   AND ISNULL(s.VrstaPaleta, 0) = ISNULL(st.VrstaPaleta, 0)) k
    WHERE st.IDStavkePrijemnice IS NULL
      AND (@IDOtpremnice IS NULL OR st.IDNadredjena = @IDOtpremnice)
      AND k.Broj = 1;
END
GO

/* ---------------------------------------------------------------------------------------------
   3. Postojeći redovi: otprema (jedina stavka prijemnice sa istim tekstom), pa sve otpremnice
   --------------------------------------------------------------------------------------------- */
UPDATE pom SET IDStavkePrijemnice = k.ID
FROM dbo.RNCarinskoSkladisteOtpremaStavkePom pom
CROSS APPLY (SELECT MIN(s.ID) AS ID, COUNT(DISTINCT s.ID) AS Broj
             FROM dbo.RNCarinskoPrijemnicaStavke s
             LEFT JOIN dbo.Skladista skl ON s.Pozicija = skl.Naziv
             WHERE s.IDNadredjena = pom.Prijemnica
               AND ISNULL(CONVERT(nvarchar(50), s.NHM), N'') = ISNULL(CONVERT(nvarchar(50), pom.NHM), N'')
               AND RTRIM(ISNULL(s.Naziv, N'')) = RTRIM(ISNULL(pom.Naziv, N''))
               AND RTRIM(ISNULL(s.Naimenovanje, N'')) = RTRIM(ISNULL(pom.Naimenovanje, N''))
               AND RTRIM(ISNULL(s.JM, N'')) = RTRIM(ISNULL(pom.JM, N''))
               AND RTRIM(ISNULL(s.Valuta, N'')) = RTRIM(ISNULL(pom.Valuta, N''))
               AND RTRIM(ISNULL(ISNULL(skl.Naziv, s.Pozicija), N'')) = RTRIM(ISNULL(pom.Pozicija, N''))
               AND ISNULL(s.VrstaPaleta, 0) = ISNULL(pom.VrstaPaleta, 0)) k
WHERE pom.IDStavkePrijemnice IS NULL
  AND k.Broj = 1;
PRINT 'Otprema: povezano redova ' + CONVERT(varchar(20), @@ROWCOUNT) + '.';
GO

EXEC dbo.sp_Otpremnica_PoveziStavkePrijemnice @IDOtpremnice = NULL;
PRINT 'Otpremnice: povezivanje završeno.';
GO

/* ---------------------------------------------------------------------------------------------
   4. IZVEŠTAJ: povezani i nepovezani redovi. Nepovezani se i dalje vezuju po tekstu.
   --------------------------------------------------------------------------------------------- */
SELECT N'Otprema (RNCarinskoSkladisteOtpremaStavkePom)' AS Tabela,
       SUM(CASE WHEN IDStavkePrijemnice IS NOT NULL THEN 1 ELSE 0 END) AS Povezano,
       SUM(CASE WHEN IDStavkePrijemnice IS NULL THEN 1 ELSE 0 END) AS [Bez veze]
FROM dbo.RNCarinskoSkladisteOtpremaStavkePom
UNION ALL
SELECT N'Otpremnica (RNCarinskoSkladisteOtpremnicaStavke)',
       SUM(CASE WHEN IDStavkePrijemnice IS NOT NULL THEN 1 ELSE 0 END),
       SUM(CASE WHEN IDStavkePrijemnice IS NULL THEN 1 ELSE 0 END)
FROM dbo.RNCarinskoSkladisteOtpremnicaStavke;
GO

PRINT 'Carina_StavkaPrijemnice_2026_12.sql: završeno.';
GO
SET NOEXEC OFF;
GO
