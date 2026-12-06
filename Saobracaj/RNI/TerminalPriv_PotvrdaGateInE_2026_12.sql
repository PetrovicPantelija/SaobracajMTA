-- PRODUKCIJA (decembar 2026): Terminal privremeni - vreme potvrde GATE IN E u izveštaju brodaru.
-- Kontejner se spušta privremeno (GATE_IN/_GATE_OUT = PRIVREMENO) dok brodar ne odobri prijem; kad odobrenje stigne,
-- operater menja PRIVREMENO u GATE IN E. Do sada je pokret u izveštaju brodaru dobijao vreme iz GATE_IN_E/F (stvarni
-- dolazak, vreme spuštanja). Sada:
--   - GATE_IN_E/F ostaje stvarno vreme dolaska (naša evidencija), ne menja se,
--   - nova kolona [POTVRDA_GATE_IN_E] dobija datum i vreme izmene PRIVREMENO -> GATE IN E (odobrenje brodara),
--   - pokret GATE IN E koji ta izmena upisuje u izveštaj brodaru (Maersk, MSC, CMA, OOCL, HMM, HAPAG, FLEXBOX, COSCO)
--     dobija vreme potvrde umesto GATE_IN_E/F.
-- Važi samo za GATE IN E. Prelaz PRIVREMENO -> GATE IN F i dalje šalje GATE_IN_E/F. Potvrda se upisuje kad je
-- GATE_IN_E/F već unet ili se unosi u istoj izmeni (samo tada izmena upisuje pokret, isto kao do sada).
-- Već upisani pokreti se ne menjaju.
-- Skripta dopunjuje tekst postojećih objekata (koja god verzija je puštena), kao TerminalPriv_Rowcount_2026_12.sql:
--   1. kolona [POTVRDA_GATE_IN_E] datetime NULL u TerminalPriv i TerminalPrivArhiv,
--   2. updTerminalPriv: upis potvrde i vreme potvrde u pokretima brodaru,
--   3. InsertTerminalPrivArhiv: prenosi potvrdu u arhivu,
--   4. trg_TerminalPriv_Log: beleži potvrdu u logu (kao poslednje polje),
--   5. VratiTerminalPrivIzArhive i PonistiIzmenuTerminalPriv: pokret upisan vremenom potvrde nalaze po potvrdi i brišu
--      ga, a potvrdu vraćaju na staru vrednost (prazno). Za izmene od pre ove skripte nalaze ga po GATE_IN_E/F, kao do sada.
-- Pre izmene proverava da su sva mesta u tekstu objekata nađena tačno koliko treba; ako nisu, ništa se ne menja.
-- Sve izmene idu u jednoj transakciji.
-- Pustiti POSLE TerminalPriv_PonistiIzmenu_2026_12.sql. Ako se neka od ranijih skripti (VozacTekst_Vracanje,
-- Vracanje_Ponisti, PonistiIzmenu) pusti ponovo, posle nje ponovo pustiti i ovu.
-- Forma se ne menja: kolona se ne prikazuje u gridu, a i stara i nova verzija programa rade isto.
-- Može se pustiti više puta. Pre pokretanja izabrati produkcionu bazu.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Provera: moraju postojati objekti iz ranijih skripti
IF OBJECT_ID('dbo.updTerminalPriv', 'P') IS NULL OR OBJECT_ID('dbo.InsertTerminalPrivArhiv', 'P') IS NULL
   OR OBJECT_ID('dbo.trg_TerminalPriv_Log', 'TR') IS NULL OR OBJECT_ID('dbo.VratiTerminalPrivIzArhive', 'P') IS NULL
   OR OBJECT_ID('dbo.PonistiIzmenuTerminalPriv', 'P') IS NULL OR OBJECT_ID('dbo.TerminalPrivArhiv', 'U') IS NULL
BEGIN
    RAISERROR(N'Baza nema sve procedure Terminala privremenog. Prvo izvršiti TerminalPriv_PonistiIzmenu_2026_12.sql. Skripta je prekinuta.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Nl nvarchar(2) = NCHAR(13) + NCHAR(10);

-- izmene teksta: Staro = mesto u tekstu objekta, Novo = čime se menja, Broj = koliko puta Staro mora da se nađe
DECLARE @Izmene TABLE
(
    RB        int            NOT NULL PRIMARY KEY,
    Objekat   sysname        NOT NULL,
    Staro     nvarchar(max)  NOT NULL,
    Novo      nvarchar(max)  NOT NULL,
    Broj      int            NOT NULL
);

-- 2. updTerminalPriv
INSERT INTO @Izmene (RB, Objekat, Staro, Novo, Broj) VALUES
(1, N'updTerminalPriv',
    N'SET @StariGateInEF = NULL;',
    N'SET @StariGateInEF = NULL;' + @Nl
    + @Nl + N'    -- POTVRDA_GATE_IN_E: prelaz PRIVREMENO -> GATE IN E je odobrenje brodara. Vreme tog prelaza se čuva u POTVRDA_GATE_IN_E'
    + @Nl + N'    -- i ide u izveštaj brodaru umesto GATE_IN_E/F, koji ostaje stvarno vreme dolaska. GATE IN F šalje GATE_IN_E/F kao ranije.'
    + @Nl + N'    DECLARE @PotvrdaGateInE datetime = NULL, @GateInPokret datetime = @GATE_IN_E_F;'
    + @Nl + N'    IF @StariGate = N''PRIVREMENO'' AND @GATE_IN_GATE_OUT = N''GATE IN E'' AND @GATE_IN_E_F IS NOT NULL'
    + @Nl + N'    BEGIN'
    + @Nl + N'        SET @PotvrdaGateInE = CONVERT(datetime, CONVERT(nvarchar(19), GETDATE(), 120), 120);   -- bez milisekundi'
    + @Nl + N'        SET @GateInPokret = @PotvrdaGateInE;'
    + @Nl + N'    END',
    1),
(2, N'updTerminalPriv',
    N'@GATE_IN_E_F = @GATE_IN_E_F,',
    N'@GATE_IN_E_F = @GateInPokret,',
    8),   -- poziv procedure pokreta za svakog od 8 brodara
(3, N'updTerminalPriv',
    N'[GATE_IN_E/F] = @GATE_IN_E_F,',
    N'[GATE_IN_E/F] = @GATE_IN_E_F,' + @Nl
    + N'        [POTVRDA_GATE_IN_E] = ISNULL(@PotvrdaGateInE, [POTVRDA_GATE_IN_E]),',
    1);

-- 3. InsertTerminalPrivArhiv
INSERT INTO @Izmene (RB, Objekat, Staro, Novo, Broj) VALUES
(11, N'InsertTerminalPrivArhiv',
    N'deleted.[VOZAČ]',
    N'deleted.[VOZAČ], deleted.[POTVRDA_GATE_IN_E]',
    1),
(12, N'InsertTerminalPrivArhiv',
    N'[BELEŠKA], [VOZAČ])',
    N'[BELEŠKA], [VOZAČ], [POTVRDA_GATE_IN_E])',
    1);

-- 4. trg_TerminalPriv_Log: potvrda je poslednje polje u opisu izmene (RB 34 u VratiTerminalPrivIzArhive i PonistiIzmenuTerminalPriv)
INSERT INTO @Izmene (RB, Objekat, Staro, Novo, Broj) VALUES
(21, N'trg_TerminalPriv_Log',
    N'ISNULL(i.[VOZAČ], N''(prazno)'') + N''; '' ELSE N'''' END',
    N'ISNULL(i.[VOZAČ], N''(prazno)'') + N''; '' ELSE N'''' END,' + @Nl
    + N'            CASE WHEN EXISTS (SELECT d.[POTVRDA_GATE_IN_E] EXCEPT SELECT i.[POTVRDA_GATE_IN_E]) THEN N''POTVRDA_GATE_IN_E: '' + ISNULL(CONVERT(nvarchar(20), d.[POTVRDA_GATE_IN_E], 120), N''(prazno)'') + N'' -> '' + ISNULL(CONVERT(nvarchar(20), i.[POTVRDA_GATE_IN_E], 120), N''(prazno)'') + N''; '' ELSE N'''' END',
    1);

-- 5a. VratiTerminalPrivIzArhive
INSERT INTO @Izmene (RB, Objekat, Staro, Novo, Broj) VALUES
(31, N'VratiTerminalPrivIzArhive',
    N'NULL, a.[VOZAČ])',
    N'NULL, a.[VOZAČ]),' + @Nl
    + N'        (34, N''POTVRDA_GATE_IN_E'',           ''U'',  CONVERT(nvarchar(20), a.[POTVRDA_GATE_IN_E], 120))',
    1),
(32, N'VratiTerminalPrivIzArhive',   -- prelaz PRIVREMENO -> GATE IN E sa potvrdom: pokret je upisan vremenom potvrde, ne GATE_IN_E/F
    N'u.Polje = N''GATE_IN_E/F'');',
    N'u.Polje = N''GATE_IN_E/F'')' + @Nl
    + N'      AND NOT EXISTS (SELECT 1 FROM @Upisi u WHERE u.LogID = r.LogID AND u.Polje = N''POTVRDA_GATE_IN_E'');',
    1),
(33, N'VratiTerminalPrivIzArhive',   -- INSERT INTO dbo.TerminalPriv (...) SELECT ... FROM dbo.TerminalPrivArhiv
    N'[BELEŠKA], [VOZAČ]',
    N'[BELEŠKA], [VOZAČ], [POTVRDA_GATE_IN_E]',
    2);

-- 5b. PonistiIzmenuTerminalPriv
INSERT INTO @Izmene (RB, Objekat, Staro, Novo, Broj) VALUES
(41, N'PonistiIzmenuTerminalPriv',
    N'NULL, a.[VOZAČ])',
    N'NULL, a.[VOZAČ]),' + @Nl
    + N'        (34, N''POTVRDA_GATE_IN_E'',           ''U'',  CONVERT(nvarchar(20), a.[POTVRDA_GATE_IN_E], 120))',
    1),
(42, N'PonistiIzmenuTerminalPriv',
    N'u.Polje = N''GATE_IN_E/F'');',
    N'u.Polje = N''GATE_IN_E/F'')' + @Nl
    + N'      AND NOT EXISTS (SELECT 1 FROM @Upisi u WHERE u.Polje = N''POTVRDA_GATE_IN_E'');',
    1),
(43, N'PonistiIzmenuTerminalPriv',
    N'ELSE t.[VOZAČ] END',
    N'ELSE t.[VOZAČ] END,' + @Nl
    + N'                [POTVRDA_GATE_IN_E] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 34) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 34) ELSE t.[POTVRDA_GATE_IN_E] END',
    1);

-- objekti: tekst sada i posle izmene; objekat koji već ima POTVRDA_GATE_IN_E se preskače (skripta je već puštena)
DECLARE @Objekti TABLE
(
    Redosled  int            NOT NULL PRIMARY KEY,
    Objekat   sysname        NOT NULL,
    Vrsta     nvarchar(20)   NOT NULL,   -- PROCEDURE ili TRIGGER
    Def       nvarchar(max)  NULL,
    Gotovo    bit            NOT NULL DEFAULT (0)
);
INSERT INTO @Objekti (Redosled, Objekat, Vrsta) VALUES
    (1, N'updTerminalPriv', N'PROCEDURE'),
    (2, N'InsertTerminalPrivArhiv', N'PROCEDURE'),
    (3, N'trg_TerminalPriv_Log', N'TRIGGER'),
    (4, N'VratiTerminalPrivIzArhive', N'PROCEDURE'),
    (5, N'PonistiIzmenuTerminalPriv', N'PROCEDURE');
UPDATE @Objekti SET Def = OBJECT_DEFINITION(OBJECT_ID(N'dbo.' + Objekat));
UPDATE @Objekti SET Gotovo = 1 WHERE CHARINDEX(N'POTVRDA_GATE_IN_E', Def) > 0;

-- provera: svako mesto je nađeno tačno Broj puta, i tekst počinje sa CREATE PROCEDURE / CREATE TRIGGER
DECLARE @Greske nvarchar(max) = N'';
SELECT @Greske = @Greske + N'  ' + i.Objekat + N' (izmena ' + CAST(i.RB AS nvarchar(10)) + N'): nađeno '
       + CAST((DATALENGTH(o.Def) - DATALENGTH(REPLACE(o.Def, i.Staro, N''))) / DATALENGTH(i.Staro) AS nvarchar(10))
       + N' puta, treba ' + CAST(i.Broj AS nvarchar(10)) + N'.' + @Nl
FROM @Izmene i
INNER JOIN @Objekti o ON o.Objekat = i.Objekat
WHERE o.Gotovo = 0
  AND (DATALENGTH(o.Def) - DATALENGTH(REPLACE(o.Def, i.Staro, N''))) / DATALENGTH(i.Staro) <> i.Broj;
SELECT @Greske = @Greske + N'  ' + Objekat + N': tekst nema CREATE ' + Vrsta + N'.' + @Nl
FROM @Objekti
WHERE Gotovo = 0 AND CHARINDEX(N'CREATE ' + Vrsta, Def) = 0;

IF LEN(@Greske) > 0
BEGIN
    PRINT N'Tekst objekata nije očekivan, ništa nije menjano:' + @Nl + @Greske;
    RAISERROR(N'Tekst objekata Terminala privremenog nije očekivan (vidi poruke). Ništa nije menjano.', 16, 1);
    RETURN;
END

-- nov tekst: izmene redom, pa CREATE -> ALTER
DECLARE @RB int, @Objekat sysname, @Staro nvarchar(max), @Novo nvarchar(max);
DECLARE izmene CURSOR LOCAL FAST_FORWARD FOR
    SELECT i.RB, i.Objekat, i.Staro, i.Novo
    FROM @Izmene i INNER JOIN @Objekti o ON o.Objekat = i.Objekat
    WHERE o.Gotovo = 0
    ORDER BY i.RB;
OPEN izmene;
FETCH NEXT FROM izmene INTO @RB, @Objekat, @Staro, @Novo;
WHILE @@FETCH_STATUS = 0
BEGIN
    UPDATE @Objekti SET Def = REPLACE(Def, @Staro, @Novo) WHERE Objekat = @Objekat;
    FETCH NEXT FROM izmene INTO @RB, @Objekat, @Staro, @Novo;
END
CLOSE izmene;
DEALLOCATE izmene;

UPDATE @Objekti
SET Def = STUFF(Def, CHARINDEX(N'CREATE ' + Vrsta, Def), LEN(N'CREATE ' + Vrsta), N'ALTER ' + Vrsta)
WHERE Gotovo = 0;

DECLARE @Def nvarchar(max), @Redosled int;
BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. kolona POTVRDA_GATE_IN_E: datum i vreme izmene PRIVREMENO -> GATE IN E (odobrenje brodara)
    IF COL_LENGTH('dbo.TerminalPriv', 'POTVRDA_GATE_IN_E') IS NULL
        ALTER TABLE dbo.TerminalPriv ADD [POTVRDA_GATE_IN_E] datetime NULL;
    IF COL_LENGTH('dbo.TerminalPrivArhiv', 'POTVRDA_GATE_IN_E') IS NULL
        ALTER TABLE dbo.TerminalPrivArhiv ADD [POTVRDA_GATE_IN_E] datetime NULL;

    -- 2-5. objekti
    SELECT @Redosled = MIN(Redosled) FROM @Objekti WHERE Gotovo = 0;
    WHILE @Redosled IS NOT NULL
    BEGIN
        SELECT @Objekat = Objekat, @Def = Def FROM @Objekti WHERE Redosled = @Redosled;
        EXEC sp_executesql @Def;
        PRINT N'Dopunjeno: dbo.' + @Objekat;
        SELECT @Redosled = MIN(Redosled) FROM @Objekti WHERE Gotovo = 0 AND Redosled > @Redosled;
    END

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH

SELECT N'dbo.' + Objekat AS Objekat,
       CASE WHEN Gotovo = 1 THEN N'već dopunjen ranije' ELSE N'dopunjen' END AS Stanje
FROM @Objekti
ORDER BY Redosled;
GO

SET NOEXEC OFF;
GO
