/* =============================================================================================
   Carinsko skladište, paket D (decembar 2026): rok razduženja i zatvaranje magacinskog predmeta (C7).

   1. MagacinskiPredmet: RokRazduzenja (date), Zatvoren, DatumZatvaranja, KorisnikZatvaranja.
      Rok: privremeni smeštaj (SD) 90 dana od početka skladištenja (Carinski zakon čl. 132), predlaže ga program;
      za C7 se unosi ručno (carina može odrediti rok). Bez roka pregled koristi opšti rok iz filtera (kao do sada).
   2. sp_MagacinskiPredmet_Kontrola: po naimenovanju i meri (koleta, neto, bruto, vrednost) prijavljeno na C7 i
      primljeno na potvrđenim prijemnicama predmeta, sa statusom u toleranciji iz podešavanja
      (Carina.Prijem.TolerancijaProcenat, Carina.Prijem.TolerancijaApsolutna; isto pravilo kao kontrola na Prijemnici).
   3. sp_MagacinskiPredmet_Zatvori: CAR-P05, predmet se zatvara tek kad je za svako naimenovanje primljeno = prijavljeno
      (u toleranciji) i nema nepotvrđenih prijemnica; može se ponovo otvoriti.
   4. sp_MagacinskiPredmet_Rok: upis ili brisanje roka razduženja.
   5. sp_C7_Skladistenje (pregled nerazduženih C7) dobija kolonu RokRazduzenja. Procedura se dopunjuje iz postojećeg
      teksta; posle ponovnog puštanja Carina_SkladistenjeC7_2026_11.sql pustiti ponovo i ovu skriptu.
   Potvrda prijema na zatvoren predmet se odbija u PotvrdiPrijem (Carina_PaketA_Potvrda_Palete_2026_12.sql, pustiti posle ove).

   Skripta se može pustiti više puta.
   ============================================================================================= */
SET NOCOUNT ON;
GO

/* 1. Kolone predmeta */
IF COL_LENGTH('dbo.MagacinskiPredmet', 'RokRazduzenja') IS NULL
    ALTER TABLE dbo.MagacinskiPredmet ADD RokRazduzenja date NULL;
IF COL_LENGTH('dbo.MagacinskiPredmet', 'Zatvoren') IS NULL
    ALTER TABLE dbo.MagacinskiPredmet ADD Zatvoren bit NOT NULL CONSTRAINT DF_MagacinskiPredmet_Zatvoren DEFAULT (0);
IF COL_LENGTH('dbo.MagacinskiPredmet', 'DatumZatvaranja') IS NULL
    ALTER TABLE dbo.MagacinskiPredmet ADD DatumZatvaranja datetime NULL;
IF COL_LENGTH('dbo.MagacinskiPredmet', 'KorisnikZatvaranja') IS NULL
    ALTER TABLE dbo.MagacinskiPredmet ADD KorisnikZatvaranja nvarchar(50) NULL;
GO

/* 2. Kontrola predmeta po naimenovanju */
CREATE OR ALTER PROCEDURE dbo.sp_MagacinskiPredmet_Kontrola
    @MagacinskiPredmet int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @proc decimal(18,4) = 0, @aps decimal(18,4) = 0.05, @t nvarchar(100);
    SELECT @t = REPLACE(RTRIM(CONVERT(nvarchar(100), Vrednost)), N',', N'.') FROM dbo.Podesavanja WHERE Kljuc = N'Carina.Prijem.TolerancijaProcenat';
    IF ISNUMERIC(@t) = 1 SET @proc = CONVERT(decimal(18,4), @t);
    SET @t = NULL;
    SELECT @t = REPLACE(RTRIM(CONVERT(nvarchar(100), Vrednost)), N',', N'.') FROM dbo.Podesavanja WHERE Kljuc = N'Carina.Prijem.TolerancijaApsolutna';
    IF ISNUMERIC(@t) = 1 SET @aps = CONVERT(decimal(18,4), @t);

    DECLARE @RN int = (SELECT RN FROM dbo.MagacinskiPredmet WHERE ID = @MagacinskiPredmet);

    SELECT x.IDNaimenovanja, x.RB, x.Naimenovanje, x.Mera, x.Prijavljeno, x.Primljeno, x.Prijavljeno - x.Primljeno AS Razlika,
           CASE WHEN x.Primljeno > x.Prijavljeno + x.Dozvoljeno THEN N'Prekoračeno'
                WHEN x.Primljeno >= x.Prijavljeno - x.Dozvoljeno THEN N'Slaže se'
                ELSE N'Delimično' END AS Status,
           (SELECT COUNT(*) FROM dbo.RNCarinskoSkladistePrijemnica p
            WHERE p.RN = @RN AND RTRIM(ISNULL(p.Status, N'')) <> N'ZA'
              AND EXISTS (SELECT 1 FROM dbo.RNCarinskoPrijemnicaStavke s WHERE s.IDNadredjena = p.ID)) AS NepotvrdjenihPrijemnica
    FROM (
        SELECT n.ID AS IDNaimenovanja, n.RB, RTRIM(CONVERT(nvarchar(500), ISNULL(n.Naimenovanje, N''))) AS Naimenovanje, m.Mera, m.RbMere,
               m.Prijavljeno, ISNULL(m.Primljeno, 0) AS Primljeno,
               CASE WHEN ABS(m.Prijavljeno) * @proc / 100 > CASE WHEN m.Mera = N'Koleta' THEN 0 ELSE @aps END
                    THEN ABS(m.Prijavljeno) * @proc / 100 ELSE CASE WHEN m.Mera = N'Koleta' THEN 0 ELSE @aps END END AS Dozvoljeno
        FROM dbo.RNCarinskoStavke n
        OUTER APPLY (SELECT SUM(s.Koleta) AS Koleta, SUM(s.Neto) AS Neto, SUM(s.Bruto) AS Bruto, SUM(s.Vrednost) AS Vrednost
                     FROM dbo.RNCarinskoPrijemnicaStavke s
                     JOIN dbo.RNCarinskoSkladistePrijemnica p ON p.ID = s.IDNadredjena AND RTRIM(p.Status) = N'ZA'
                     WHERE s.IDNaimenovanja = n.ID) pr
        CROSS APPLY (VALUES (1, N'Koleta', ISNULL(n.Koleta, 0), pr.Koleta), (2, N'Neto kg', ISNULL(n.Neto, 0), pr.Neto),
                            (3, N'Bruto kg', ISNULL(n.Bruto, 0), pr.Bruto), (4, N'Vrednost', ISNULL(n.Vrednost, 0), pr.Vrednost))
                     m (RbMere, Mera, Prijavljeno, Primljeno)
        WHERE n.IDNadredjena = @MagacinskiPredmet) x
    ORDER BY x.RB, x.IDNaimenovanja, x.RbMere;
END
GO

/* 3. Zatvaranje i ponovno otvaranje (CAR-P05) */
CREATE OR ALTER PROCEDURE dbo.sp_MagacinskiPredmet_Zatvori
    @MagacinskiPredmet int,
    @Zatvori           bit,
    @Korisnik          nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.MagacinskiPredmet WHERE ID = @MagacinskiPredmet)
        THROW 51101, N'Magacinski predmet ne postoji.', 1;

    IF @Zatvori = 0
    BEGIN
        UPDATE dbo.MagacinskiPredmet SET Zatvoren = 0, DatumZatvaranja = NULL, KorisnikZatvaranja = @Korisnik WHERE ID = @MagacinskiPredmet;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.RNCarinskoStavke WHERE IDNadredjena = @MagacinskiPredmet)
        THROW 51102, N'Predmet nema naimenovanja.', 1;

    DECLARE @k TABLE (IDNaimenovanja int, RB int, Naimenovanje nvarchar(500), Mera nvarchar(20), Prijavljeno decimal(18,4),
                      Primljeno decimal(18,4), Razlika decimal(18,4), Status nvarchar(20), Nepotvrdjenih int);
    INSERT @k EXEC dbo.sp_MagacinskiPredmet_Kontrola @MagacinskiPredmet;

    DECLARE @poruka nvarchar(2000);
    IF EXISTS (SELECT 1 FROM @k WHERE Nepotvrdjenih > 0)
    BEGIN
        SET @poruka = N'Predmet ima nepotvrđenih prijemnica (' + CONVERT(nvarchar(10), (SELECT MAX(Nepotvrdjenih) FROM @k))
                    + N'). Potvrdite ih ili obrišite, pa zatvorite predmet.';
        THROW 51103, @poruka, 1;
    END
    SET @poruka = STUFF((SELECT TOP 10 N'; RB ' + CONVERT(nvarchar(10), RB) + N' ' + LEFT(Naimenovanje, 40) + N', ' + Mera + N': prijavljeno '
                                + CONVERT(nvarchar(30), CONVERT(decimal(18,2), Prijavljeno)) + N', primljeno ' + CONVERT(nvarchar(30), CONVERT(decimal(18,2), Primljeno))
                         FROM @k WHERE Status <> N'Slaže se' ORDER BY RB, Mera
                         FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'');
    IF @poruka IS NOT NULL
    BEGIN
        SET @poruka = LEFT(N'Predmet se zatvara kad je primljeno isto koliko je prijavljeno na C7 (CAR-P05). Razlike: ' + @poruka, 2000);
        THROW 51104, @poruka, 1;
    END

    UPDATE dbo.MagacinskiPredmet SET Zatvoren = 1, DatumZatvaranja = GETDATE(), KorisnikZatvaranja = @Korisnik WHERE ID = @MagacinskiPredmet;
END
GO

/* 4. Rok razduženja */
CREATE OR ALTER PROCEDURE dbo.sp_MagacinskiPredmet_Rok
    @MagacinskiPredmet int,
    @Rok               date = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.MagacinskiPredmet SET RokRazduzenja = @Rok WHERE ID = @MagacinskiPredmet;
    IF @@ROWCOUNT = 0
        THROW 51111, N'Magacinski predmet ne postoji.', 1;
END
GO

/* 5. Rok u pregledu nerazduženih C7 (dopuna postojećeg teksta procedure) */
DECLARE @def nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID('dbo.sp_C7_Skladistenje'));
IF @def IS NULL
    PRINT N'sp_C7_Skladistenje ne postoji (Carina_SkladistenjeC7_2026_11.sql nije puštena): pregled bez roka po predmetu.';
ELSE IF CHARINDEX(N'RokRazduzenja', @def) > 0
    PRINT N'sp_C7_Skladistenje već ima RokRazduzenja.';
ELSE IF CHARINDEX(N'c.Naimenovanja, c.Pocetak, k.Kraj,', @def) = 0 OR CHARINDEX(N'pr.Datum AS Pocetak,', @def) = 0
    PRINT N'UPOZORENJE: tekst sp_C7_Skladistenje nije očekivan; rok po predmetu se ne vidi u pregledu.';
ELSE
BEGIN
    SET @def = REPLACE(@def, N'c.Naimenovanja, c.Pocetak, k.Kraj,', N'c.Naimenovanja, c.Pocetak, k.Kraj, c.RokRazduzenja,');
    SET @def = REPLACE(@def, N'pr.Datum AS Pocetak,', N'pr.Datum AS Pocetak, mp.RokRazduzenja,');
    SET @def = STUFF(@def, CHARINDEX(N'CREATE', @def), LEN(N'CREATE'), N'ALTER');
    SET @def = REPLACE(@def, N'ALTER OR ALTER PROCEDURE', N'ALTER PROCEDURE');
    EXEC (@def);
    PRINT N'sp_C7_Skladistenje: dodata kolona RokRazduzenja.';
END
GO
PRINT 'Paket D: rok razduženja i zatvaranje predmeta su spremni.';
GO
