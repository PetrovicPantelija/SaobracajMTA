-- PRODUKCIJA (decembar 2026): Terminal privremeni - dugme 'Poništi poslednju izmenu' za zapis koji je još u terminalu.
-- Isto kao 'Vrati iz arhive', ali za zapis u TerminalPriv i samo za poslednju izmenu: polja koja je ta izmena promenila
-- vraćaju se na vrednost pre nje, iz izveštaja brodaru brišu se pokreti koje je ona upisala, a ona se briše iz loga.
-- Red loga PONIŠTENO beleži šta je vraćeno. Svaki sledeći klik poništava izmenu pre toga. Unos novog zapisa i vraćanje iz
-- arhive se ne poništavaju (za novi zapis ostaje 'Obriši').
-- Pravi samo novu proceduru PonistiIzmenuTerminalPriv; ništa postojeće ne menja.
-- Pustiti POSLE TerminalPriv_Vracanje_Ponisti_2026_11.sql, pre instalacije nove verzije programa (stara verzija radi i posle
-- ove skripte, samo nema dugme). Može se pustiti više puta. Pre pokretanja izabrati produkcionu bazu.

-- procedura koristi XML, za koji je QUOTED_IDENTIFIER obavezan, i kad se skripta pusti iz sqlcmd
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Provera: moraju biti puštene ranije skripte (VOZAČ kao tekst, log trigger, OOCL MAIL)
IF OBJECT_ID('dbo.TerminalPriv', 'U') IS NULL OR OBJECT_ID('dbo.TerminalPrivremeniLog', 'U') IS NULL
   OR OBJECT_ID('dbo.trg_TerminalPriv_Log', 'TR') IS NULL OR OBJECT_ID('dbo.VratiTerminalPrivIzArhive', 'P') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.TerminalPriv') AND name = N'VOZAČ' AND TYPE_NAME(system_type_id) = N'nvarchar')
   OR COL_LENGTH('dbo.TerminalPrivOOCL', 'ActiveMail') IS NULL
BEGIN
    RAISERROR(N'Baza nema kolonu VOZAČ kao tekst ili log Terminala privremenog. Prvo izvršiti TerminalPriv_VozacTekst_Vracanje_2026_11.sql i TerminalPriv_Vracanje_Ponisti_2026_11.sql. Skripta je prekinuta.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Poništavanje poslednje izmene zapisa (dugme 'Poništi poslednju izmenu' u formi Terminal privremeni).
--   - izmena koja se poništava je poslednji UPDATE u logu posle unosa ili vraćanja zapisa (INSERT, VRAĆANJE) u kome se menja
--     nešto osim POSLATE SLIKE (broj slika u folderu; slike se ne brišu, pa se taj deo ne poništava),
--   - polja koja je ta izmena promenila vraćaju se na vrednost pre nje (vrednosti se čitaju iz loga, 'Polje: staro -> novo; ',
--     isto kao u VratiTerminalPrivIzArhive),
--   - iz izveštaja brodaru brišu se pokreti koje je ta izmena upisala: datum koji je prešao iz praznog u popunjen (Maersk, MSC,
--     CMA i OOCL dan i sat, ostali samo dan) i smer, ulaz ili izlaz, po polju; prelaz GATE_IN/_GATE_OUT PRIVREMENO -> GATE IN E/F
--     upisuje pokret za GATE_IN_E/F. Od kraja izveštaja brišu se uzastopni pokreti te izmene, najviše jedan po datumu,
--   - izmena se briše iz loga (ostaje samo deo za POSLATE SLIKE, ako ga ima); red loga PONIŠTENO beleži šta je vraćeno.
-- Red loga PONIŠTENO nije UPDATE, pa ga ni sledeće poništavanje ni VratiTerminalPrivIzArhive ne čitaju kao izmenu.
-- @Proveri = 1: ništa se ne menja; vraća tri skupa za poruku pre poništavanja: (1) Kontejner, LogID, DatumIzmene, Racunar
-- (LogID NULL = nema izmene za poništavanje), Neprocitano (1 = izmena nije mogla da se pročita iz loga); (2) pokreti koji se
-- brišu (Izvestaj, Pokret, DatumPokreta, Poslat, DatumIzvoza, Polje = datum koji ga je upisao); (3) polja koja se vraćaju
-- (Polje, JeDatum, Sada, Postaje; datum u obliku 2026-11-23 12:51:00, NULL = prazno).
IF OBJECT_ID('dbo.PonistiIzmenuTerminalPriv', 'P') IS NOT NULL DROP PROCEDURE dbo.PonistiIzmenuTerminalPriv;
GO
CREATE PROCEDURE dbo.PonistiIzmenuTerminalPriv
    @ID int,
    @Proveri bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Kontejner nvarchar(30);
    SELECT @Kontejner = [KONTEJNER] FROM dbo.TerminalPriv WHERE ID = @ID;

    IF @Kontejner IS NULL   -- KONTEJNER nije NULL ni u jednom zapisu, pa NULL znači da zapisa nema
    BEGIN
        RAISERROR(N'Zapis %d više ne postoji u Terminal privremeni (arhiviran ili obrisan u međuvremenu). Osvežite podatke.', 16, 1, @ID);
        RETURN;
    END

    DECLARE @ObrazacDatuma nvarchar(100) = N'[12][0-9][0-9][0-9]-[01][0-9]-[0-3][0-9] [0-2][0-9]:[0-5][0-9]:[0-5][0-9]';

    -- polja zapisa redom kao u logu (trg_TerminalPriv_Log), smer pokreta koji datum upisuje (U = ulaz, I = izlaz; NULL = polje
    -- nije datum) i sadašnja vrednost kao tekst iz loga (datum stilom 120, NULL = prazno)
    DECLARE @Polja TABLE
    (
        RB      int           NOT NULL PRIMARY KEY,
        Polje   nvarchar(40)  NOT NULL UNIQUE,
        Smer    char(1)       NULL,
        Sada    nvarchar(max) NULL,
        Tekst   nvarchar(max) NULL   -- vrednost u prolazu kroz log, od poslednje izmene ka prvoj
    );
    INSERT INTO @Polja (RB, Polje, Smer, Sada)
    SELECT v.RB, v.Polje, v.Smer, v.Sada
    FROM dbo.TerminalPriv a
    CROSS APPLY (VALUES
        (1,  N'KONTEJNER',                   NULL, CAST(a.[KONTEJNER] AS nvarchar(max))),
        (2,  N'STATUS',                      NULL, a.[STATUS]),
        (3,  N'POZICIJA',                    NULL, a.[POZICIJA]),
        (4,  N'VRSTA',                       NULL, a.[VRSTA]),
        (5,  N'BRODAR',                      NULL, a.[BRODAR]),
        (6,  N'NALOGODAVAC/UVOZ',            NULL, a.[NALOGODAVAC/UVOZ]),
        (7,  N'POSTUPAK/UVOZ',               NULL, a.[POSTUPAK/UVOZ]),
        (8,  N'UVOZNIK',                     NULL, a.[UVOZNIK]),
        (9,  N'BL/UVOZ',                     NULL, a.[BL/UVOZ]),
        (10, N'PLOMBA_UVOZ',                 NULL, a.[PLOMBA_UVOZ]),
        (11, N'VOZ/kamion',                  NULL, a.[VOZ/kamion]),
        (12, N'STANJE',                      NULL, a.[STANJE]),
        (13, N'GATE_IN_E/F',                 'U',  CONVERT(nvarchar(20), a.[GATE_IN_E/F], 120)),
        (14, N'PREUZIMANJE_PUNOG/Razvoz',    'I',  CONVERT(nvarchar(20), a.[PREUZIMANJE_PUNOG/Razvoz], 120)),
        (15, N'VRAĆANJE_PRAZNOG/iz_Razvoza', 'U',  CONVERT(nvarchar(20), a.[VRAĆANJE_PRAZNOG/iz_Razvoza], 120)),
        (16, N'Konačni_GATE_OUT',            'I',  CONVERT(nvarchar(20), a.[Konačni_GATE_OUT], 120)),
        (17, N'BOOKING/IZVOZ',               NULL, a.[BOOKING/IZVOZ]),
        (18, N'KLIJENT/IZVOZ',               NULL, a.[KLIJENT/IZVOZ]),
        (19, N'GATE_OUT_EMPTY/Utovar',       'I',  CONVERT(nvarchar(20), a.[GATE_OUT_EMPTY/Utovar], 120)),
        (20, N'GATE_IN_FULL/sa_Utovara',     'U',  CONVERT(nvarchar(20), a.[GATE_IN_FULL/sa_Utovara], 120)),
        (21, N'GATE_IN/_GATE_OUT',           NULL, a.[GATE_IN/_GATE_OUT]),
        (22, N'L/R',                         NULL, a.[L/R]),
        (23, N'TARA',                        NULL, a.[TARA]),
        (24, N'MAX_NOSIVOST_CNT',            NULL, a.[MAX_NOSIVOST_CNT]),
        (25, N'VOZILO/PREUZIMANJE',          NULL, a.[VOZILO/PREUZIMANJE]),
        (26, N'PLOMBA/IZVOZ',                NULL, a.[PLOMBA/IZVOZ]),
        (27, N'NAPOMENA',                    NULL, a.[NAPOMENA]),
        (28, N'OPIS',                        NULL, a.[OPIS]),
        (29, N'OTPREMA',                     NULL, a.[OTPREMA]),
        (30, N'POSLATE SLIKE',               NULL, a.[POSLATE SLIKE]),
        (31, N'Prevoznik',                   NULL, a.[Prevoznik]),
        (32, N'BELEŠKA',                     NULL, a.[BELEŠKA]),
        (33, N'VOZAČ',                       NULL, a.[VOZAČ])
    ) v (RB, Polje, Smer, Sada)
    WHERE a.ID = @ID;
    UPDATE @Polja SET Tekst = Sada;

    -- izmene zapisa od poslednjeg unosa ili vraćanja iz arhive; GateInEF = GATE_IN_E/F posle izmene
    DECLARE @Granica int;
    SELECT @Granica = ISNULL(MAX(LogID), 0) FROM dbo.TerminalPrivremeniLog
    WHERE TerminalPrivID = @ID AND Akcija IN (N'INSERT', N'VRAĆANJE');

    DECLARE @Redovi TABLE
    (
        LogID     int           NOT NULL PRIMARY KEY,
        Opis      nvarchar(max) NULL,
        GateInEF  nvarchar(max) NULL,
        Ostatak   nvarchar(max) NULL   -- deo opisa koji nije pročitan (ostaje u logu)
    );
    INSERT INTO @Redovi (LogID, Opis)
    SELECT LogID, Opis FROM dbo.TerminalPrivremeniLog
    WHERE TerminalPrivID = @ID AND Akcija = N'UPDATE' AND LogID > @Granica;

    -- delovi izmena: staro i novo po polju (NULL = prazno)
    DECLARE @Deli TABLE
    (
        LogID  int           NOT NULL,
        RB     int           NOT NULL,
        Staro  nvarchar(max) NULL,
        Novo   nvarchar(max) NULL,
        PRIMARY KEY (LogID, RB)
    );

    -- Čitanje izmena od poslednje ka prvoj, isto kao u VratiTerminalPrivIzArhive. Deo izmene je 'Polje: staro -> novo; ', polja
    -- su uvek istim redom, a novo je vrednost posle izmene (Tekst), pa se kraj dela traži kao ' -> novo; ' iza kog je kraj opisa
    -- ili sledeće polje; tako vrednost sme da sadrži ' -> ' i '; '. Ako se novo ne poklapa, deo se deli na prvom ' -> ' i na '; '
    -- iza kog je kraj ili sledeće polje.
    DECLARE @LogID int, @Opis nvarchar(max), @Duz int, @Poz int, @RB int, @Polje nvarchar(40), @Tekst nvarchar(max),
            @Pocetak int, @Trazi nvarchar(max), @Nadjeno int, @Kraj int, @Strelica int, @Pokusaj int,
            @Staro nvarchar(max), @Novo nvarchar(max);

    SELECT @LogID = MAX(LogID) FROM @Redovi;
    WHILE @LogID IS NOT NULL
    BEGIN
        SELECT @Opis = ISNULL(Opis, N'') FROM @Redovi WHERE LogID = @LogID;
        SET @Duz = DATALENGTH(@Opis) / 2;
        SET @Poz = 1;
        SET @RB = 0;
        UPDATE @Redovi SET GateInEF = (SELECT Tekst FROM @Polja WHERE Polje = N'GATE_IN_E/F') WHERE LogID = @LogID;

        WHILE @Poz <= @Duz
        BEGIN
            SET @Polje = NULL;
            SELECT TOP 1 @RB = RB, @Polje = Polje, @Tekst = Tekst
            FROM @Polja
            WHERE RB > @RB AND SUBSTRING(@Opis, @Poz, DATALENGTH(Polje) / 2 + 2) = Polje + N': '
            ORDER BY RB;
            IF @Polje IS NULL
                BREAK;

            SET @Pocetak = @Poz + DATALENGTH(@Polje) / 2 + 2;   -- početak stare vrednosti
            SET @Kraj = 0;
            SET @Strelica = 0;
            SET @Pokusaj = 1;
            WHILE @Pokusaj <= 2 AND @Kraj = 0
            BEGIN
                IF @Pokusaj = 1
                BEGIN
                    SET @Trazi = N' -> ' + ISNULL(@Tekst, N'(prazno)') + N'; ';
                    SET @Nadjeno = CHARINDEX(@Trazi, @Opis, @Pocetak);
                END
                ELSE
                BEGIN
                    SET @Strelica = CHARINDEX(N' -> ', @Opis, @Pocetak);
                    SET @Trazi = N'; ';
                    SET @Nadjeno = CASE WHEN @Strelica > 0 THEN CHARINDEX(@Trazi, @Opis, @Strelica + 4) ELSE 0 END;
                END

                WHILE @Nadjeno > 0 AND @Kraj = 0
                BEGIN
                    IF @Nadjeno + DATALENGTH(@Trazi) / 2 > @Duz
                       OR EXISTS (SELECT 1 FROM @Polja
                                  WHERE RB > @RB
                                    AND SUBSTRING(@Opis, @Nadjeno + DATALENGTH(@Trazi) / 2, DATALENGTH(Polje) / 2 + 2) = Polje + N': ')
                        SET @Kraj = @Nadjeno + DATALENGTH(@Trazi) / 2;
                    ELSE
                        SET @Nadjeno = CHARINDEX(@Trazi, @Opis, @Nadjeno + 1);
                END
                SET @Pokusaj = @Pokusaj + 1;
            END
            IF @Kraj = 0
                BREAK;

            IF @Strelica = 0
            BEGIN
                SET @Staro = SUBSTRING(@Opis, @Pocetak, @Nadjeno - @Pocetak);
                SET @Novo = @Tekst;
            END
            ELSE
            BEGIN
                SET @Staro = SUBSTRING(@Opis, @Pocetak, @Strelica - @Pocetak);
                SET @Novo = SUBSTRING(@Opis, @Strelica + 4, @Nadjeno - @Strelica - 4);
                IF @Novo = N'(prazno)' SET @Novo = NULL;
            END
            IF @Staro = N'(prazno)' SET @Staro = NULL;

            INSERT INTO @Deli (LogID, RB, Staro, Novo) VALUES (@LogID, @RB, @Staro, @Novo);
            UPDATE @Polja SET Tekst = @Staro WHERE RB = @RB;
            SET @Poz = @Kraj;
        END

        IF @Poz <= @Duz
            UPDATE @Redovi SET Ostatak = SUBSTRING(@Opis, @Poz, @Duz) WHERE LogID = @LogID;

        SELECT @LogID = MAX(LogID) FROM @Redovi WHERE LogID < @LogID;
    END

    -- izmena koja se poništava: poslednja u kojoj se menja nešto osim POSLATE SLIKE. Ako ona nije cela pročitana (Ostatak:
    -- deo opisa koji nije prepoznat može da sadrži i druga polja), vrednosti se ne mogu pouzdano vratiti, pa se ništa ne menja.
    DECLARE @Od int, @Neprocitano bit = 0;
    SELECT @Od = MAX(r.LogID)
    FROM @Redovi r
    WHERE r.Ostatak IS NOT NULL
       OR EXISTS (SELECT 1 FROM @Deli d WHERE d.LogID = r.LogID AND d.RB <> 30);
    IF EXISTS (SELECT 1 FROM @Redovi WHERE LogID = @Od AND Ostatak IS NOT NULL)
        SET @Neprocitano = 1;

    -- upisi datuma iz praznog u popunjen te izmene (svaki je mogao da upiše pokret) i prelaz PRIVREMENO -> GATE IN E/F
    -- (updTerminalPriv tada upisuje pokret za GATE_IN_E/F kao da je datum tek popunjen)
    DECLARE @Upisi TABLE
    (
        Polje     nvarchar(40)  NOT NULL PRIMARY KEY,
        Smer      char(1)       NOT NULL,
        Vrednost  datetime      NOT NULL,
        DanSat    nvarchar(16)  NULL,   -- 23.11.2026 12:51
        Dan       nvarchar(10)  NULL    -- 23.11.2026
    );
    INSERT INTO @Upisi (Polje, Smer, Vrednost)
    -- CASE: pretvara se samo tekst u obliku datuma (TRY_CONVERT ne postoji u bazi sa nivoom kompatibilnosti 100)
    SELECT p.Polje, p.Smer, CASE WHEN d.Novo LIKE @ObrazacDatuma THEN CONVERT(datetime, d.Novo, 120) END
    FROM @Deli d
    INNER JOIN @Polja p ON p.RB = d.RB
    WHERE d.LogID = @Od AND p.Smer IS NOT NULL AND d.Staro IS NULL AND d.Novo LIKE @ObrazacDatuma;

    INSERT INTO @Upisi (Polje, Smer, Vrednost)
    SELECT N'GATE_IN_E/F', 'U', CASE WHEN r.GateInEF LIKE @ObrazacDatuma THEN CONVERT(datetime, r.GateInEF, 120) END
    FROM @Redovi r
    INNER JOIN @Deli g ON g.LogID = r.LogID
    INNER JOIN @Polja p ON p.RB = g.RB AND p.Polje = N'GATE_IN/_GATE_OUT'
    WHERE r.LogID = @Od AND g.Staro = N'PRIVREMENO' AND g.Novo IN (N'GATE IN E', N'GATE IN F') AND r.GateInEF LIKE @ObrazacDatuma
      AND NOT EXISTS (SELECT 1 FROM @Upisi u WHERE u.Polje = N'GATE_IN_E/F');

    UPDATE @Upisi
    SET DanSat = CONVERT(nvarchar(10), Vrednost, 104) + N' ' + LEFT(CONVERT(nvarchar(8), Vrednost, 108), 5),
        Dan = CONVERT(nvarchar(10), Vrednost, 104);

    -- pokreti zapisa u izveštajima brodaru; Vreme je u obliku DanSat (izveštaj sa satom) ili Dan (izveštaj bez sata)
    DECLARE @Pokreti TABLE
    (
        Izvestaj      nvarchar(20)  NOT NULL,
        Kljuc         int           NOT NULL,
        Smer          char(1)       NOT NULL,
        Vreme         nvarchar(30)  NULL,
        SaSatom       bit           NOT NULL,
        Pokret        nvarchar(100) NULL,
        DatumPokreta  nvarchar(30)  NULL,
        Poslat        bit           NOT NULL,
        DatumIzvoza   datetime      NULL,
        Polje         nvarchar(40)  NULL,   -- popunjeno = pokret se briše; datum koji ga je upisao
        PRIMARY KEY (Izvestaj, Kljuc)
    );

    IF EXISTS (SELECT 1 FROM @Upisi)
    BEGIN
        -- Maersk: Date 23.11.2026., Time 12:51
        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'Maersk', MaerskID, CASE WHEN Move = N'GATE OUT' THEN 'I' ELSE 'U' END,
               LEFT([Date], 10) + N' ' + [Time], 1,
               Move + ISNULL(N' ' + [FULL/EMPTY], N''), [Date] + N' ' + [Time],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivMaersk WHERE ID = @ID;

        -- MSC: 23.11.2026 12:51; izlaz su ELR, ICO, MPO i MSH
        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'MSC', MSKID, CASE WHEN [Container Status] IN (N'ELR', N'ICO', N'MPO', N'MSH') THEN 'I' ELSE 'U' END,
               [Move Date/Time], 1,
               [Container Status] + ISNULL(N' ' + [Full/Empty], N''), [Move Date/Time],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivMSC WHERE ID = @ID;

        -- CMA: 23.11.2026. 12:51
        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'CMA', CMAID, CASE WHEN [MOVE TYPE] = N'GATE OUT' THEN 'I' ELSE 'U' END,
               REPLACE([MOVE DATE/TIME], N'. ', N' '), 1,
               [MOVE TYPE] + ISNULL(N' ' + [CONTAINER STATUS], N''), [MOVE DATE/TIME],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivCMA WHERE ID = @ID;

        -- OOCL: kao CMA; isti pokreti idu u izveštaj OOCL EDI (Active) i OOCL MAIL (ActiveMail)
        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'OOCL', OOCLID, CASE WHEN [MOVE TYPE] = N'GATE OUT' THEN 'I' ELSE 'U' END,
               REPLACE([MOVE DATE/TIME], N'. ', N' '), 1,
               [MOVE TYPE] + ISNULL(N' ' + [CONTAINER STATUS], N''), [MOVE DATE/TIME],
               CASE WHEN Active = 1 OR ActiveMail = 1 THEN 1 ELSE 0 END, COALESCE(DatumIzvoza, DatumIzvozaMail)
        FROM dbo.TerminalPrivOOCL WHERE ID = @ID;

        -- HMM, HAPAG, FLEXBOX i COSCO: samo dan, 23.11.2026.
        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'HMM', HMMID, CASE WHEN [1st MOVE] = N'GATE OUT' THEN 'I' ELSE 'U' END,
               LEFT([DATE OF THE MOVE], 10), 0,
               [1st MOVE] + ISNULL(N' ' + [Full/Empty], N''), [DATE OF THE MOVE],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivHMM WHERE ID = @ID;

        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'HAPAG', HAPAGID, CASE WHEN [1st MOVE] = N'GATE OUT' THEN 'I' ELSE 'U' END,
               LEFT([DATE OF THE MOVE], 10), 0,
               [1st MOVE] + ISNULL(N' ' + [Full/Empty], N''), [DATE OF THE MOVE],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivHAPAG WHERE ID = @ID;

        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'FLEXBOX', FLEXBOXID, CASE WHEN [1st MOVE] = N'GATE OUT' THEN 'I' ELSE 'U' END,
               LEFT([DATE OF THE MOVE], 10), 0,
               [1st MOVE] + ISNULL(N' ' + [Full/Empty], N''), [DATE OF THE MOVE],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivFLEXBOX WHERE ID = @ID;

        INSERT INTO @Pokreti (Izvestaj, Kljuc, Smer, Vreme, SaSatom, Pokret, DatumPokreta, Poslat, DatumIzvoza)
        SELECT N'COSCO', COSCOID, CASE WHEN [1st MOVE] IN (N'GATE OUT', N'LOADED ON TRAIN FROM DEPOT') THEN 'I' ELSE 'U' END,
               LEFT([DATE OF THE MOVE], 10), 0,
               [1st MOVE] + ISNULL(N' ' + [Full/Empty], N''), [DATE OF THE MOVE],
               CASE WHEN Active = 1 THEN 1 ELSE 0 END, DatumIzvoza
        FROM dbo.TerminalPrivCOSCO WHERE ID = @ID;

        -- pokreti koji se brišu: od kraja svakog izveštaja, dok pokret odgovara nekom upisu datuma poništene izmene (svaki
        -- upis jednom po izveštaju)
        DECLARE @Izvestaj nvarchar(20), @Kljuc int, @PoljePokreta nvarchar(40);
        DECLARE izvestaji CURSOR LOCAL FAST_FORWARD FOR SELECT DISTINCT Izvestaj FROM @Pokreti;
        OPEN izvestaji;
        FETCH NEXT FROM izvestaji INTO @Izvestaj;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            SELECT @Kljuc = MAX(Kljuc) FROM @Pokreti WHERE Izvestaj = @Izvestaj;
            WHILE @Kljuc IS NOT NULL
            BEGIN
                SET @PoljePokreta = NULL;
                SELECT TOP 1 @PoljePokreta = u.Polje
                FROM @Pokreti p
                INNER JOIN @Upisi u ON u.Smer = p.Smer
                                   AND p.Vreme = CASE WHEN p.SaSatom = 1 THEN u.DanSat ELSE u.Dan END
                WHERE p.Izvestaj = @Izvestaj AND p.Kljuc = @Kljuc
                  AND NOT EXISTS (SELECT 1 FROM @Pokreti z WHERE z.Izvestaj = @Izvestaj AND z.Polje = u.Polje)
                ORDER BY u.Vrednost DESC;
                IF @PoljePokreta IS NULL
                    BREAK;

                UPDATE @Pokreti SET Polje = @PoljePokreta WHERE Izvestaj = @Izvestaj AND Kljuc = @Kljuc;
                SELECT @Kljuc = MAX(Kljuc) FROM @Pokreti WHERE Izvestaj = @Izvestaj AND Kljuc < @Kljuc;
            END
            FETCH NEXT FROM izvestaji INTO @Izvestaj;
        END
        CLOSE izvestaji;
        DEALLOCATE izvestaji;
    END

    -- polja koja se vraćaju: Sada = sadašnja vrednost, Postaje = vrednost pre poništene izmene (POSLATE SLIKE se ne vraća)
    DECLARE @Promene TABLE
    (
        RB       int           NOT NULL PRIMARY KEY,
        Polje    nvarchar(40)  NOT NULL,
        JeDatum  bit           NOT NULL,
        Sada     nvarchar(max) NULL,
        Postaje  nvarchar(max) NULL
    );
    INSERT INTO @Promene (RB, Polje, JeDatum, Sada, Postaje)
    SELECT p.RB, p.Polje, CASE WHEN p.Smer IS NULL THEN 0 ELSE 1 END, p.Sada, d.Staro
    FROM @Polja p
    INNER JOIN @Deli d ON d.RB = p.RB AND d.LogID = @Od
    WHERE p.Polje <> N'POSLATE SLIKE';

    -- ne menja se: polje koje je već na staroj vrednosti, prazan KONTEJNER i datum koji nije u obliku datuma
    DELETE FROM @Promene
    WHERE NOT EXISTS (SELECT Sada EXCEPT SELECT Postaje)
       OR (Polje = N'KONTEJNER' AND Postaje IS NULL)
       OR (JeDatum = 1 AND Postaje IS NOT NULL AND Postaje NOT LIKE @ObrazacDatuma);

    DECLARE @DatumIzmene datetime, @Racunar nvarchar(100);
    SELECT @DatumIzmene = Datum, @Racunar = CAST(Racunar AS nvarchar(100)) FROM dbo.TerminalPrivremeniLog WHERE LogID = @Od;

    IF @Proveri = 1
    BEGIN
        SELECT @Kontejner AS Kontejner,
               @Od AS LogID,
               @DatumIzmene AS DatumIzmene,
               @Racunar AS Racunar,
               @Neprocitano AS Neprocitano;
        SELECT Izvestaj, Pokret, DatumPokreta, Poslat, DatumIzvoza, Polje
        FROM @Pokreti WHERE Polje IS NOT NULL ORDER BY Izvestaj, Kljuc;
        SELECT Polje, JeDatum, Sada, Postaje
        FROM @Promene ORDER BY RB;
        RETURN;
    END

    IF @Od IS NULL
    BEGIN
        RAISERROR(N'Zapis %d nema izmenu koja može da se poništi (posle unosa ili vraćanja iz arhive nije menjan).', 16, 1, @ID);
        RETURN;
    END
    IF @Neprocitano = 1
    BEGIN
        RAISERROR(N'Poslednja izmena zapisa %d ne može da se pročita iz loga, pa se ne poništava.', 16, 1, @ID);
        RETURN;
    END

    -- opis za red loga PONIŠTENO, u obliku loga: 'Polje: sadašnja vrednost -> vraćena vrednost; '
    DECLARE @OpisPonistavanja nvarchar(max) = N'Poništena izmena od '
        + CONVERT(nvarchar(10), @DatumIzmene, 104) + N' ' + LEFT(CONVERT(nvarchar(8), @DatumIzmene, 108), 5) + N'.'
        + ISNULL(RTRIM(N' Vraćeno: '
                 + (SELECT z.Polje + N': ' + ISNULL(z.Sada, N'(prazno)') + N' -> ' + ISNULL(z.Postaje, N'(prazno)') + N'; '
                    FROM @Promene z ORDER BY z.RB
                    FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)')), N'')
        + ISNULL(N' Obrisano iz izveštaja brodaru: '
                 + STUFF((SELECT N', ' + p.Izvestaj + N' ' + ISNULL(p.Pokret, N'') + N' ' + ISNULL(p.DatumPokreta, N'')
                                 + CASE WHEN p.Poslat = 1 THEN N' (već poslat)' ELSE N'' END
                          FROM @Pokreti p WHERE p.Polje IS NOT NULL ORDER BY p.Izvestaj, p.Kljuc
                          FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'') + N'.', N'');

    DECLARE @PoslednjiLog int;

    BEGIN TRY
        BEGIN TRANSACTION;

        DELETE t FROM dbo.TerminalPrivMaersk t INNER JOIN @Pokreti p ON p.Izvestaj = N'Maersk' AND p.Kljuc = t.MaerskID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivMSC t INNER JOIN @Pokreti p ON p.Izvestaj = N'MSC' AND p.Kljuc = t.MSKID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivCMA t INNER JOIN @Pokreti p ON p.Izvestaj = N'CMA' AND p.Kljuc = t.CMAID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivOOCL t INNER JOIN @Pokreti p ON p.Izvestaj = N'OOCL' AND p.Kljuc = t.OOCLID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivHMM t INNER JOIN @Pokreti p ON p.Izvestaj = N'HMM' AND p.Kljuc = t.HMMID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivHAPAG t INNER JOIN @Pokreti p ON p.Izvestaj = N'HAPAG' AND p.Kljuc = t.HAPAGID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivFLEXBOX t INNER JOIN @Pokreti p ON p.Izvestaj = N'FLEXBOX' AND p.Kljuc = t.FLEXBOXID WHERE p.Polje IS NOT NULL;
        DELETE t FROM dbo.TerminalPrivCOSCO t INNER JOIN @Pokreti p ON p.Izvestaj = N'COSCO' AND p.Kljuc = t.COSCOID WHERE p.Polje IS NOT NULL;

        -- RB (redni broj u sledećem fajlu) neizvezenih CMA i OOCL pokreta ostaje 1, 2, 3... bez preskakanja
        IF EXISTS (SELECT 1 FROM @Pokreti WHERE Izvestaj = N'CMA' AND Polje IS NOT NULL)
        BEGIN
            WITH x AS (SELECT [RB], ROW_NUMBER() OVER (ORDER BY CMAID) AS Novi FROM dbo.TerminalPrivCMA WHERE Active <> 1)
            UPDATE x SET [RB] = Novi;
        END
        IF EXISTS (SELECT 1 FROM @Pokreti WHERE Izvestaj = N'OOCL' AND Polje IS NOT NULL)
        BEGIN
            WITH x AS (SELECT [RB], ROW_NUMBER() OVER (ORDER BY OOCLID) AS Novi FROM dbo.TerminalPrivOOCL WHERE Active <> 1)
            UPDATE x SET [RB] = Novi;
        END

        SELECT @PoslednjiLog = ISNULL(MAX(LogID), 0) FROM dbo.TerminalPrivremeniLog WHERE TerminalPrivID = @ID;

        -- vraćene vrednosti, jednim UPDATE-om (trigger upisuje jedan red loga, koji zatim postaje PONIŠTENO)
        IF EXISTS (SELECT 1 FROM @Promene)
            UPDATE t SET
                [KONTEJNER] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 1) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 1) ELSE t.[KONTEJNER] END,
                [STATUS] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 2) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 2) ELSE t.[STATUS] END,
                [POZICIJA] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 3) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 3) ELSE t.[POZICIJA] END,
                [VRSTA] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 4) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 4) ELSE t.[VRSTA] END,
                [BRODAR] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 5) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 5) ELSE t.[BRODAR] END,
                [NALOGODAVAC/UVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 6) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 6) ELSE t.[NALOGODAVAC/UVOZ] END,
                [POSTUPAK/UVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 7) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 7) ELSE t.[POSTUPAK/UVOZ] END,
                [UVOZNIK] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 8) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 8) ELSE t.[UVOZNIK] END,
                [BL/UVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 9) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 9) ELSE t.[BL/UVOZ] END,
                [PLOMBA_UVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 10) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 10) ELSE t.[PLOMBA_UVOZ] END,
                [VOZ/kamion] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 11) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 11) ELSE t.[VOZ/kamion] END,
                [STANJE] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 12) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 12) ELSE t.[STANJE] END,
                [GATE_IN_E/F] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 13) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 13) ELSE t.[GATE_IN_E/F] END,
                [PREUZIMANJE_PUNOG/Razvoz] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 14) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 14) ELSE t.[PREUZIMANJE_PUNOG/Razvoz] END,
                [VRAĆANJE_PRAZNOG/iz_Razvoza] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 15) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 15) ELSE t.[VRAĆANJE_PRAZNOG/iz_Razvoza] END,
                [Konačni_GATE_OUT] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 16) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 16) ELSE t.[Konačni_GATE_OUT] END,
                [BOOKING/IZVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 17) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 17) ELSE t.[BOOKING/IZVOZ] END,
                [KLIJENT/IZVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 18) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 18) ELSE t.[KLIJENT/IZVOZ] END,
                [GATE_OUT_EMPTY/Utovar] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 19) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 19) ELSE t.[GATE_OUT_EMPTY/Utovar] END,
                [GATE_IN_FULL/sa_Utovara] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 20) THEN (SELECT CONVERT(datetime, z.Postaje, 120) FROM @Promene z WHERE z.RB = 20) ELSE t.[GATE_IN_FULL/sa_Utovara] END,
                [GATE_IN/_GATE_OUT] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 21) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 21) ELSE t.[GATE_IN/_GATE_OUT] END,
                [L/R] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 22) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 22) ELSE t.[L/R] END,
                [TARA] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 23) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 23) ELSE t.[TARA] END,
                [MAX_NOSIVOST_CNT] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 24) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 24) ELSE t.[MAX_NOSIVOST_CNT] END,
                [VOZILO/PREUZIMANJE] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 25) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 25) ELSE t.[VOZILO/PREUZIMANJE] END,
                [PLOMBA/IZVOZ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 26) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 26) ELSE t.[PLOMBA/IZVOZ] END,
                [NAPOMENA] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 27) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 27) ELSE t.[NAPOMENA] END,
                [OPIS] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 28) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 28) ELSE t.[OPIS] END,
                [OTPREMA] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 29) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 29) ELSE t.[OTPREMA] END,
                [Prevoznik] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 31) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 31) ELSE t.[Prevoznik] END,
                [BELEŠKA] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 32) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 32) ELSE t.[BELEŠKA] END,
                [VOZAČ] = CASE WHEN EXISTS (SELECT 1 FROM @Promene z WHERE z.RB = 33) THEN (SELECT z.Postaje FROM @Promene z WHERE z.RB = 33) ELSE t.[VOZAČ] END
            FROM dbo.TerminalPriv t
            WHERE t.ID = @ID;

        -- red loga koji je upisao trigger postaje PONIŠTENO; ako se nijedno polje nije menjalo (brišu se samo pokreti), red se
        -- dodaje
        IF EXISTS (SELECT 1 FROM dbo.TerminalPrivremeniLog WHERE TerminalPrivID = @ID AND LogID > @PoslednjiLog AND Akcija = N'UPDATE')
            UPDATE dbo.TerminalPrivremeniLog SET Akcija = N'PONIŠTENO', Opis = @OpisPonistavanja
            WHERE LogID = (SELECT MAX(LogID) FROM dbo.TerminalPrivremeniLog WHERE TerminalPrivID = @ID AND LogID > @PoslednjiLog AND Akcija = N'UPDATE');
        ELSE
            INSERT INTO dbo.TerminalPrivremeniLog (TerminalPrivID, Akcija, Kontejner, Opis)
            VALUES (@ID, N'PONIŠTENO', @Kontejner, @OpisPonistavanja);

        -- poništena izmena se briše iz loga; ostaje samo deo za POSLATE SLIKE
        UPDATE l
        SET Opis = ISNULL((SELECT N'POSLATE SLIKE: ' + ISNULL(d.Staro, N'(prazno)') + N' -> ' + ISNULL(d.Novo, N'(prazno)') + N'; '
                           FROM @Deli d WHERE d.LogID = @Od AND d.RB = 30), N'')
        FROM dbo.TerminalPrivremeniLog l
        WHERE l.LogID = @Od;

        DELETE FROM dbo.TerminalPrivremeniLog WHERE LogID = @Od AND LEN(ISNULL(Opis, N'')) = 0;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

SET NOEXEC OFF;
GO
