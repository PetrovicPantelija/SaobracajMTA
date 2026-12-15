/* =============================================================================================
   Skladište – 3D mapa polja, faze 3–5 specifikacije „Skladište – 3D mapa polja“ v0.1 (decembar 2026).
   Pušta se POSLE Mapa3D_2026_12.sql (faze 0–2).

   Faza 3 – uređivač u 2D mapi (TerminalMapFRM): elementi se snimaju po ID-u u Mapa3DElement
            (sp_Mapa3D_ElementSnimi, sp_Mapa3D_ElementObrisi, sp_Mapa3D_ElementiPlana).
   Faza 4 – izbor polja sa Prijemnice i prikaz rezervisanih paleta sa Otpreme: sp_Mapa3D_PlanPolja
            (na kom planu je element polja).
   Faza 5 – planovi unutrašnjosti hala (sp_Mapa3D_PlanHale) i raspored pozicija polja
            (tabela Mapa3DPozicija: red, mesto, nivo za Pozicija.ID). Raspored je samo prikaz:
            palete i dalje znaju samo polje; kontejner se crta na svojoj poziciji (KontejnerTekuce.Pozicija).

   Postojeće tabele (Skladista, SkladisteObjekat, Pozicija, KontejnerTekuce, RNCarinskoPaleta…) se samo čitaju (M3D-07).
   Skripta se može pustiti više puta; drugo pokretanje ništa ne menja.
   ============================================================================================= */
SET NOCOUNT ON;
GO
IF OBJECT_ID('dbo.Mapa3DElement', 'U') IS NULL OR OBJECT_ID('dbo.sp_Mapa3D_Scena', 'P') IS NULL
BEGIN
    RAISERROR(N'Prvo pustite Mapa3D_2026_12.sql (faze 0–2). Skripta je prekinuta.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------------------------------------------------------------------------------------------
   1. Tabela: raspored pozicija u polju (faza 5)
   --------------------------------------------------------------------------------------------- */
IF OBJECT_ID('dbo.Mapa3DPozicija', 'U') IS NULL
CREATE TABLE dbo.Mapa3DPozicija (
    PozicijaID int          NOT NULL CONSTRAINT PK_Mapa3DPozicija PRIMARY KEY,   -- Pozicija.ID, bez FK
    Red        tinyint      NOT NULL,                                            -- 1..n, od gornje ivice polja na planu
    Mesto      tinyint      NOT NULL,                                            -- 1..n, od leve ivice
    Nivo       tinyint      NOT NULL CONSTRAINT DF_Mapa3DPozicija_Nivo DEFAULT (1),
    Datum      datetime     NULL,
    Korisnik   nvarchar(50) NULL,
    CONSTRAINT CK_Mapa3DPozicija CHECK (Red >= 1 AND Mesto >= 1 AND Nivo >= 1));
PRINT 'Tabela Mapa3DPozicija je spremna.';
GO

/* ---------------------------------------------------------------------------------------------
   2. Pogled kontejnera: dodata kolona pozicijaId (faza 5)
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER VIEW dbo.vw_Mapa3D_Kontejneri AS
    SELECT k.Skladiste AS skladistaId,
           RTRIM(k.Kontejner) AS kontejner,
           k.Pozicija AS pozicijaId,
           poz.Opis AS pozicija,
           RTRIM(tk.SkNaziv) AS tip,
           ks.Naziv AS status,
           p.PaNaziv AS brodar,
           q.Naziv AS kvalitet,
           k.Pokret AS pokret
    FROM dbo.KontejnerTekuce k
    LEFT JOIN dbo.Pozicija poz           ON poz.ID = k.Pozicija
    LEFT JOIN dbo.TipKontenjera tk       ON tk.ID = k.TipKontejnera
    LEFT JOIN dbo.KontejnerStatus ks     ON ks.ID = k.StatusKontejnera
    LEFT JOIN dbo.Partnerji p            ON p.PaSifra = k.Brodar
    LEFT JOIN dbo.uvKvalitetKontejnera q ON q.ID = k.Kvalitet
    WHERE k.Skladiste IS NOT NULL;
GO

/* ---------------------------------------------------------------------------------------------
   3. Scena: sedam skupova (sedmi = raspored pozicija polja na planu)
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_Scena
    @PlanID int
AS
BEGIN
    SET NOCOUNT ON;
    -- 1. plan
    SELECT p.ID AS id, p.Oznaka AS oznaka, p.Naziv AS naziv, p.SirinaPx AS sirinaPx, p.VisinaPx AS visinaPx,
           p.MetaraPoPx AS metaraPoPx, p.RoditeljElementID AS roditeljElementId,
           (SELECT e.PlanID FROM dbo.Mapa3DElement e WHERE e.ID = p.RoditeljElementID) AS roditeljPlanId,
           CAST(CASE WHEN p.Pozadina IS NULL THEN 0 ELSE 1 END AS bit) AS imaPozadinu
    FROM dbo.Mapa3DPlan p
    WHERE p.ID = @PlanID;

    -- 2. elementi
    SELECT e.ID AS id, e.Oznaka AS oznaka, t.Oznaka AS tip, t.Naziv AS tipNaziv, t.Oblik AS oblik, t.BojaHex AS boja,
           ISNULL(e.VisinaM, t.VisinaM) AS visina, e.X AS x, e.Y AS y, e.W AS w, e.H AS h,
           e.Rotacija AS rotacija, e.Tacke AS tacke, e.Sloj AS sloj,
           e.Redova AS redova, e.Mesta AS mesta, e.MaxNivo AS maxNivo, e.Napomena AS napomena,
           e.SkladistaID AS skladistaId, e.SkladisteObjekatID AS objekatId,
           RTRIM(s.SkNaziv) AS polje, RTRIM(s.Naziv) AS poljeNaziv,
           RTRIM(ISNULL(o.Oznaka, o2.Oznaka)) AS objekat, RTRIM(ISNULL(o.Naziv, o2.Naziv)) AS objekatNaziv,
           RTRIM(g.Oznaka) AS lokacija,
           CASE WHEN e.SkladistaID IS NOT NULL THEN CAST(ISNULL(s.Aktivan, 0) AS int)
                WHEN e.SkladisteObjekatID IS NOT NULL THEN CAST(ISNULL(o.Aktivan, 0) AS int)
                ELSE 1 END AS aktivan,
           CAST(ISNULL(s.Prazno, 0) AS int) AS prazno, CAST(ISNULL(s.PuniSe, 0) AS int) AS puniSe,
           s.Kapacitet AS kapacitet, s.VrstaPozicija AS vrstaPozicija,
           (SELECT COUNT(*) FROM dbo.Skladista s3 WHERE s3.SkladisteObjekatID = e.SkladisteObjekatID) AS brojPolja,
           (SELECT TOP 1 pl.ID FROM dbo.Mapa3DPlan pl WHERE pl.RoditeljElementID = e.ID AND pl.Aktivan = 1) AS detaljniPlanId,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.vw_Mapa3D_ElementPolje ep
                                  JOIN dbo.Skladista s2 ON s2.ID = ep.SkladistaID
                                  LEFT JOIN dbo.SkladisteObjekat o3 ON o3.ID = s2.SkladisteObjekatID
                                  JOIN dbo.SkladistaGrupa g2 ON g2.ID = ISNULL(o3.SkladistaGrupaID, s2.GrupaPoljaID)
                                  WHERE ep.ElementID = e.ID AND g2.CarinskoSkladiste = 1)
                     THEN 1 ELSE 0 END AS int) AS carinsko
    FROM dbo.Mapa3DElement e
    JOIN dbo.Mapa3DTip t                ON t.ID = e.TipID
    LEFT JOIN dbo.Skladista s           ON s.ID = e.SkladistaID
    LEFT JOIN dbo.SkladisteObjekat o    ON o.ID = e.SkladisteObjekatID
    LEFT JOIN dbo.SkladisteObjekat o2   ON o2.ID = s.SkladisteObjekatID
    LEFT JOIN dbo.SkladistaGrupa g      ON g.ID = COALESCE(o.SkladistaGrupaID, o2.SkladistaGrupaID, s.GrupaPoljaID)
    WHERE e.PlanID = @PlanID
    ORDER BY e.Sloj, e.ID;

    -- 3. kontejneri (sa pozicijom)
    SELECT ep.ElementID AS elementId, k.skladistaId, RTRIM(sk.SkNaziv) AS polje, k.kontejner, k.pozicijaId, k.pozicija, k.tip,
           k.status, k.brodar, k.kvalitet, k.pokret
    FROM dbo.vw_Mapa3D_ElementPolje ep
    JOIN dbo.vw_Mapa3D_Kontejneri k ON k.skladistaId = ep.SkladistaID
    LEFT JOIN dbo.Skladista sk      ON sk.ID = k.skladistaId
    WHERE ep.PlanID = @PlanID
    ORDER BY ep.ElementID, k.kontejner;

    -- 4. palete
    SELECT ep.ElementID AS elementId, p.skladistaId, RTRIM(sk.SkNaziv) AS polje, p.paletaId, p.brojPalete,
           p.kontejner, p.mbId, p.mb, p.prijemnicaId, p.uPrijemu, p.koleta, p.rezervisano
    FROM dbo.vw_Mapa3D_ElementPolje ep
    JOIN dbo.vw_Mapa3D_Palete p ON p.skladistaId = ep.SkladistaID
    LEFT JOIN dbo.Skladista sk  ON sk.ID = p.skladistaId
    WHERE ep.PlanID = @PlanID
    ORDER BY ep.ElementID, p.brojPalete;

    -- 5. roba na poljima bez elementa ni na jednom planu (M3D-06), samo za glavni plan
    IF EXISTS (SELECT 1 FROM dbo.Mapa3DPlan WHERE ID = @PlanID AND RoditeljElementID IS NULL)
        SELECT v.skladistaId, v.polje, v.naziv, v.kontejnera, v.paleta, v.koleta
        FROM (
            SELECT s.ID AS skladistaId, RTRIM(s.SkNaziv) AS polje, RTRIM(s.Naziv) AS naziv,
                   ISNULL(k.Broj, 0) AS kontejnera, ISNULL(p.Broj, 0) AS paleta, ISNULL(r.Koleta, 0) AS koleta, 0 AS red
            FROM dbo.Skladista s
            OUTER APPLY (SELECT COUNT(*) AS Broj FROM dbo.vw_Mapa3D_Kontejneri x WHERE x.skladistaId = s.ID) k
            OUTER APPLY (SELECT COUNT(*) AS Broj FROM dbo.vw_Mapa3D_Palete x WHERE x.skladistaId = s.ID) p
            OUTER APPLY (SELECT SUM(x.koleta) AS Koleta FROM dbo.vw_Mapa3D_Roba x WHERE x.skladistaId = s.ID) r
            WHERE ISNULL(k.Broj, 0) + ISNULL(p.Broj, 0) + ISNULL(r.Koleta, 0) > 0
              AND NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e
                              WHERE e.SkladistaID = s.ID
                                 OR (e.SkladisteObjekatID IS NOT NULL AND e.SkladisteObjekatID = s.SkladisteObjekatID))
            UNION ALL
            SELECT NULL, N'(bez polja)', N'Stavke lagera bez pozicije', 0, 0, SUM(x.koleta), 1
            FROM dbo.vw_Mapa3D_Roba x
            WHERE x.skladistaId IS NULL
            HAVING COUNT(*) > 0) v
        ORDER BY v.red, v.polje;
    ELSE
        SELECT CAST(NULL AS int) AS skladistaId, CAST(NULL AS nvarchar(20)) AS polje, CAST(NULL AS nvarchar(100)) AS naziv,
               0 AS kontejnera, 0 AS paleta, CAST(0 AS decimal(18,3)) AS koleta
        WHERE 1 = 0;

    -- 6. roba iz stanja lagera po elementu
    SELECT ep.ElementID AS elementId, r.skladistaId, RTRIM(sk.SkNaziv) AS polje, r.stavkaId, r.prijemnica, r.rb,
           r.mbId, r.mb, r.vlasnik, r.naziv, r.jm, r.koleta
    FROM dbo.vw_Mapa3D_ElementPolje ep
    JOIN dbo.vw_Mapa3D_Roba r  ON r.skladistaId = ep.SkladistaID
    LEFT JOIN dbo.Skladista sk ON sk.ID = r.skladistaId
    WHERE ep.PlanID = @PlanID
    ORDER BY ep.ElementID, r.prijemnica, r.rb;

    -- 7. raspored pozicija (faza 5): samo elementi vezani direktno za polje
    SELECT e.ID AS elementId, e.SkladistaID AS skladistaId, poz.ID AS pozicijaId,
           RTRIM(poz.Oznaka) AS oznaka, RTRIM(poz.Opis) AS opis, mp.Red AS red, mp.Mesto AS mesto, mp.Nivo AS nivo
    FROM dbo.Mapa3DElement e
    JOIN dbo.Pozicija poz       ON poz.Skladiste = e.SkladistaID
    JOIN dbo.Mapa3DPozicija mp  ON mp.PozicijaID = poz.ID
    WHERE e.PlanID = @PlanID AND e.SkladistaID IS NOT NULL
    ORDER BY e.ID, mp.Nivo, mp.Red, mp.Mesto;
END
GO

/* ---------------------------------------------------------------------------------------------
   4. Uređivač (faza 3)
   --------------------------------------------------------------------------------------------- */
-- Svi elementi plana za 2D uređivač (pravougaonici i linije)
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_ElementiPlana
    @PlanID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.ID, e.PlanID, e.TipID, t.Oznaka AS Tip, t.Naziv AS TipNaziv, t.Oblik, t.BojaHex,
           e.SkladistaID, e.SkladisteObjekatID, e.Oznaka, e.X, e.Y, e.W, e.H, e.Rotacija, e.Tacke, e.Sloj,
           e.VisinaM, e.Redova, e.Mesta, e.MaxNivo, e.Napomena,
           RTRIM(s.SkNaziv) AS Polje, RTRIM(o.Oznaka) AS Objekat,
           (SELECT TOP 1 pl.ID FROM dbo.Mapa3DPlan pl WHERE pl.RoditeljElementID = e.ID AND pl.Aktivan = 1) AS DetaljniPlanID
    FROM dbo.Mapa3DElement e
    JOIN dbo.Mapa3DTip t             ON t.ID = e.TipID
    LEFT JOIN dbo.Skladista s        ON s.ID = e.SkladistaID
    LEFT JOIN dbo.SkladisteObjekat o ON o.ID = e.SkladisteObjekatID
    WHERE e.PlanID = @PlanID
    ORDER BY e.Sloj, e.ID;
END
GO

-- Novi element (@ID NULL) ili izmena postojećeg. Polje i objekat imaju najviše jedan element (M3D-01).
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_ElementSnimi
    @ID                 int = NULL OUTPUT,
    @PlanID             int,
    @TipID              int,
    @SkladistaID        int = NULL,
    @SkladisteObjekatID int = NULL,
    @Oznaka             nvarchar(40),
    @X decimal(9,2), @Y decimal(9,2), @W decimal(9,2), @H decimal(9,2),
    @Rotacija           decimal(6,2) = 0,
    @Tacke              nvarchar(max) = NULL,
    @Sloj               tinyint = 1,
    @VisinaM            decimal(6,2) = NULL,
    @Redova             tinyint = NULL,
    @Mesta              tinyint = NULL,
    @MaxNivo            tinyint = NULL,
    @Napomena           nvarchar(200) = NULL,
    @Korisnik           nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @SkladistaID IS NOT NULL AND @SkladisteObjekatID IS NOT NULL
        THROW 50011, N'Element se vezuje za polje ili za objekat, ne za oba.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Mapa3DPlan WHERE ID = @PlanID)
        THROW 50012, N'Plan ne postoji.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Mapa3DTip WHERE ID = @TipID)
        THROW 50013, N'Tip elementa ne postoji.', 1;
    IF @SkladistaID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Skladista WHERE ID = @SkladistaID)
        THROW 50014, N'Polje ne postoji.', 1;
    IF @SkladisteObjekatID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.SkladisteObjekat WHERE ID = @SkladisteObjekatID)
        THROW 50015, N'Objekat ne postoji.', 1;
    IF LTRIM(RTRIM(ISNULL(@Oznaka, N''))) = N''
        THROW 50016, N'Unesite oznaku elementa (natpis na mapi).', 1;
    IF @W <= 0 OR @H <= 0
        THROW 50017, N'Širina i visina elementa moraju biti veće od nule.', 1;

    DECLARE @zauzeto nvarchar(200) =
        (SELECT TOP 1 e.Oznaka + N' (plan ' + p.Naziv + N')'
         FROM dbo.Mapa3DElement e JOIN dbo.Mapa3DPlan p ON p.ID = e.PlanID
         WHERE (@ID IS NULL OR e.ID <> @ID)
           AND ((@SkladistaID IS NOT NULL AND e.SkladistaID = @SkladistaID)
             OR (@SkladisteObjekatID IS NOT NULL AND e.SkladisteObjekatID = @SkladisteObjekatID)));
    IF @zauzeto IS NOT NULL
    BEGIN
        DECLARE @poruka nvarchar(300) = N'Izabrano polje ili objekat već ima element na mapi: ' + @zauzeto + N'.';
        THROW 50018, @poruka, 1;
    END

    IF @ID IS NULL
    BEGIN
        INSERT dbo.Mapa3DElement (PlanID, TipID, SkladistaID, SkladisteObjekatID, Oznaka, X, Y, W, H, Rotacija, Tacke, Sloj,
                                  VisinaM, Redova, Mesta, MaxNivo, Napomena, Datum, Korisnik)
        VALUES (@PlanID, @TipID, @SkladistaID, @SkladisteObjekatID, LTRIM(RTRIM(@Oznaka)), @X, @Y, @W, @H, ISNULL(@Rotacija, 0), @Tacke,
                ISNULL(@Sloj, 1), @VisinaM, @Redova, @Mesta, @MaxNivo, @Napomena, GETDATE(), @Korisnik);
        SET @ID = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.Mapa3DElement
        SET PlanID = @PlanID, TipID = @TipID, SkladistaID = @SkladistaID, SkladisteObjekatID = @SkladisteObjekatID,
            Oznaka = LTRIM(RTRIM(@Oznaka)), X = @X, Y = @Y, W = @W, H = @H, Rotacija = ISNULL(@Rotacija, 0), Tacke = @Tacke,
            Sloj = ISNULL(@Sloj, 1), VisinaM = @VisinaM, Redova = @Redova, Mesta = @Mesta, MaxNivo = @MaxNivo,
            Napomena = @Napomena, Datum = GETDATE(), Korisnik = @Korisnik
        WHERE ID = @ID;
        IF @@ROWCOUNT = 0
            THROW 50019, N'Element ne postoji (možda ga je obrisao drugi korisnik).', 1;
    END
END
GO

-- Samo položaj i veličina (Sačuvaj u uređivaču posle pomeranja)
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_ElementPomeri
    @ID int, @X decimal(9,2), @Y decimal(9,2), @W decimal(9,2), @H decimal(9,2),
    @Tacke nvarchar(max) = NULL,
    @Korisnik nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @W <= 0 OR @H <= 0
        THROW 50021, N'Širina i visina elementa moraju biti veće od nule.', 1;
    UPDATE dbo.Mapa3DElement
    SET X = @X, Y = @Y, W = @W, H = @H, Tacke = ISNULL(@Tacke, Tacke), Datum = GETDATE(), Korisnik = @Korisnik
    WHERE ID = @ID;
    IF @@ROWCOUNT = 0
        THROW 50022, N'Element ne postoji (možda ga je obrisao drugi korisnik).', 1;
END
GO

-- Brisanje elementa ne briše polje (M3D-03). Element sa planom unutrašnjosti se ne briše dok plan ima elemente.
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_ElementObrisi
    @ID int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM dbo.Mapa3DPlan pl JOIN dbo.Mapa3DElement e ON e.PlanID = pl.ID WHERE pl.RoditeljElementID = @ID)
        THROW 50031, N'Element ima plan unutrašnjosti sa elementima. Prvo obrišite elemente tog plana.', 1;
    BEGIN TRAN;
        DELETE dbo.Mapa3DPlan WHERE RoditeljElementID = @ID;
        DELETE dbo.Mapa3DElement WHERE ID = @ID;
    COMMIT;
END
GO

/* ---------------------------------------------------------------------------------------------
   5. Izbor polja i prikaz paleta (faza 4)
   --------------------------------------------------------------------------------------------- */
-- Plan i element na kome se vidi polje: direktan element polja, inače element njegovog objekta.
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_PlanPolja
    @SkladistaID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 e.PlanID, e.ID AS ElementID
    FROM dbo.Mapa3DElement e
    JOIN dbo.Mapa3DPlan p ON p.ID = e.PlanID AND p.Aktivan = 1
    WHERE e.SkladistaID = @SkladistaID
       OR e.SkladisteObjekatID = (SELECT s.SkladisteObjekatID FROM dbo.Skladista s WHERE s.ID = @SkladistaID)
    ORDER BY CASE WHEN e.SkladistaID = @SkladistaID THEN 0 ELSE 1 END;
END
GO

/* ---------------------------------------------------------------------------------------------
   6. Planovi hala i pozicije (faza 5)
   --------------------------------------------------------------------------------------------- */
-- Plan unutrašnjosti za element vezan za objekat (hala, šator…). Plan je 10 puta krupniji od elementa;
-- polja objekta koja još nemaju element dobijaju po jedan, u mreži. Postojeći plan se samo vraća.
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_PlanHale
    @ElementID int,
    @Korisnik  nvarchar(50) = NULL,
    @PlanID    int = NULL OUTPUT,
    @Dodato    int = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Dodato = 0;
    SET @PlanID = (SELECT TOP 1 ID FROM dbo.Mapa3DPlan WHERE RoditeljElementID = @ElementID ORDER BY ID);
    IF @PlanID IS NOT NULL RETURN;

    DECLARE @objekat int, @w decimal(9,2), @h decimal(9,2), @oznaka nvarchar(40), @m decimal(9,5), @grupa int;
    SELECT @objekat = e.SkladisteObjekatID, @w = e.W, @h = e.H, @oznaka = e.Oznaka, @m = p.MetaraPoPx, @grupa = p.SkladistaGrupaID
    FROM dbo.Mapa3DElement e JOIN dbo.Mapa3DPlan p ON p.ID = e.PlanID
    WHERE e.ID = @ElementID;
    IF @w IS NULL
        THROW 50041, N'Element ne postoji.', 1;
    IF @objekat IS NULL
        THROW 50042, N'Plan unutrašnjosti se pravi za element vezan za objekat (hala, šator…). Element vezan za jedno polje ima samo raspored pozicija.', 1;

    DECLARE @sirina int = CEILING(@w * 10), @visina int = CEILING(@h * 10);
    DECLARE @oznakaPlana nvarchar(30) = LEFT(N'HALA-' + CONVERT(nvarchar(10), @ElementID) + N'-' + REPLACE(@oznaka, N' ', N''), 30);
    DECLARE @tip int = (SELECT ID FROM dbo.Mapa3DTip WHERE Oznaka = N'POLJE');

    BEGIN TRAN;
        INSERT dbo.Mapa3DPlan (Oznaka, Naziv, SkladistaGrupaID, RoditeljElementID, SirinaPx, VisinaPx, MetaraPoPx, Datum, Korisnik)
        VALUES (@oznakaPlana, LEFT(N'Unutrašnjost: ' + @oznaka, 100), @grupa, @ElementID, @sirina, @visina, @m / 10, GETDATE(), @Korisnik);
        SET @PlanID = SCOPE_IDENTITY();

        -- polja objekta bez elementa, u mreži sa razmakom 4 % (red po red, po oznaci)
        DECLARE @polja TABLE (RB int IDENTITY(0,1), ID int, Oznaka nvarchar(40));
        INSERT @polja (ID, Oznaka)
        SELECT s.ID, LEFT(RTRIM(ISNULL(NULLIF(RTRIM(s.SkNaziv), N''), s.Naziv)), 40)
        FROM dbo.Skladista s
        WHERE s.SkladisteObjekatID = @objekat
          AND NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e WHERE e.SkladistaID = s.ID)
        ORDER BY s.SkNaziv, s.ID;
        DECLARE @n int = (SELECT COUNT(*) FROM @polja);
        IF @n > 0 AND @tip IS NOT NULL
        BEGIN
            DECLARE @kol int = CASE WHEN ROUND(SQRT(@n * @sirina * 1.0 / @visina), 0) < 1 THEN 1
                                    ELSE CONVERT(int, ROUND(SQRT(@n * @sirina * 1.0 / @visina), 0)) END;
            IF @kol > @n SET @kol = @n;
            DECLARE @red int = CEILING(@n * 1.0 / @kol);
            DECLARE @razmak decimal(9,2) = @sirina * 0.04;
            DECLARE @cw decimal(9,2) = (@sirina - @razmak * (@kol + 1)) / @kol,
                    @ch decimal(9,2) = (@visina - @razmak * (@red + 1)) / @red;
            INSERT dbo.Mapa3DElement (PlanID, TipID, SkladistaID, Oznaka, X, Y, W, H, Sloj, Datum, Korisnik)
            SELECT @PlanID, @tip, p.ID, p.Oznaka,
                   @razmak + (p.RB % @kol) * (@cw + @razmak), @razmak + (p.RB / @kol) * (@ch + @razmak),
                   CASE WHEN @cw > 1 THEN @cw ELSE 1 END, CASE WHEN @ch > 1 THEN @ch ELSE 1 END, 1, GETDATE(), @Korisnik
            FROM @polja p;
            SET @Dodato = @@ROWCOUNT;
        END
    COMMIT;
END
GO

-- Pozicije polja sa rasporedom (red, mesto, nivo); bez rasporeda su NULL
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_PozicijePolja
    @SkladistaID int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT poz.ID, RTRIM(poz.Oznaka) AS Oznaka, RTRIM(poz.Opis) AS Opis,
           CAST(CASE WHEN ISNULL(poz.Aktivna, 0) > 0 THEN 1 ELSE 0 END AS bit) AS Aktivna,
           CAST(mp.Red AS int) AS Red, CAST(mp.Mesto AS int) AS Mesto, CAST(mp.Nivo AS int) AS Nivo,
           (SELECT COUNT(*) FROM dbo.KontejnerTekuce k WHERE k.Pozicija = poz.ID) AS Kontejnera
    FROM dbo.Pozicija poz
    LEFT JOIN dbo.Mapa3DPozicija mp ON mp.PozicijaID = poz.ID
    WHERE poz.Skladiste = @SkladistaID
    ORDER BY poz.Oznaka, poz.ID;
END
GO

-- Raspored jedne pozicije; @Red NULL briše raspored. Dve pozicije istog polja ne mogu na isto mesto.
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_PozicijaSnimi
    @PozicijaID int,
    @Red        tinyint = NULL,
    @Mesto      tinyint = NULL,
    @Nivo       tinyint = NULL,
    @Korisnik   nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Red IS NULL OR @Mesto IS NULL
    BEGIN
        DELETE dbo.Mapa3DPozicija WHERE PozicijaID = @PozicijaID;
        RETURN;
    END
    DECLARE @polje int = (SELECT Skladiste FROM dbo.Pozicija WHERE ID = @PozicijaID);
    IF @polje IS NULL
        THROW 50051, N'Pozicija ne postoji.', 1;
    DECLARE @zauzeto nvarchar(40) =
        (SELECT TOP 1 RTRIM(poz.Oznaka) FROM dbo.Mapa3DPozicija mp JOIN dbo.Pozicija poz ON poz.ID = mp.PozicijaID
         WHERE poz.Skladiste = @polje AND mp.PozicijaID <> @PozicijaID
           AND mp.Red = @Red AND mp.Mesto = @Mesto AND mp.Nivo = ISNULL(@Nivo, 1));
    IF @zauzeto IS NOT NULL
    BEGIN
        DECLARE @poruka nvarchar(200) = N'Mesto ' + CONVERT(nvarchar(5), @Red) + N'.' + CONVERT(nvarchar(5), @Mesto)
                                      + N', nivo ' + CONVERT(nvarchar(5), ISNULL(@Nivo, 1)) + N' već ima pozicija ' + @zauzeto + N'.';
        THROW 50052, @poruka, 1;
    END
    IF EXISTS (SELECT 1 FROM dbo.Mapa3DPozicija WHERE PozicijaID = @PozicijaID)
        UPDATE dbo.Mapa3DPozicija SET Red = @Red, Mesto = @Mesto, Nivo = ISNULL(@Nivo, 1), Datum = GETDATE(), Korisnik = @Korisnik
        WHERE PozicijaID = @PozicijaID;
    ELSE
        INSERT dbo.Mapa3DPozicija (PozicijaID, Red, Mesto, Nivo, Datum, Korisnik)
        VALUES (@PozicijaID, @Red, @Mesto, ISNULL(@Nivo, 1), GETDATE(), @Korisnik);
END
GO
PRINT 'Procedure za faze 3–5 su spremne.';
GO

/* ---------------------------------------------------------------------------------------------
   7. Pravo „Mapa – Uređivanje“ (faza 3, poglavlje 8 tačka 6)
      Pregled mape već štiti postojeća kartica „Pregled skladišta“ (otvaranje 2D mape iz NewMain).
      Kartica za uređivanje je samo pravo (nema pločicu): prvi nivo u modulu Administracija. Pravo dobijaju
      korisnici koji imaju bilo koje pravo u Administraciji; ostalima ga dodeljuje administrator na ekranu za prava.
      Program traži karticu po nazivu; dok ona ne postoji, uređuju svi. Baza bez tabela prava se preskače.
   --------------------------------------------------------------------------------------------- */
IF OBJECT_ID('dbo.MainNovi', 'U') IS NOT NULL AND OBJECT_ID('dbo.mainNoviKartice', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.MainNoviPrava', 'U') IS NOT NULL
BEGIN
    DECLARE @Kartica nvarchar(50) = N'Mapa – Uređivanje';
    DECLARE @AdminMain int = (SELECT TOP (1) ID FROM dbo.MainNovi WHERE LTRIM(RTRIM(Naziv)) = N'Administracija' ORDER BY ID);
    DECLARE @Sablon int = (SELECT TOP (1) ID FROM dbo.mainNoviKartice WHERE MainID = @AdminMain AND Parent IS NULL ORDER BY ID);
    DECLARE @kolone nvarchar(max), @vrednosti nvarchar(max), @sql nvarchar(max), @KarticaID int;

    IF @AdminMain IS NULL OR @Sablon IS NULL
        PRINT N'Modul Administracija ili njegova kartica nisu pronađeni: kartica „' + @Kartica + N'“ nije dodata (uređuju svi).';
    ELSE
    BEGIN
        SET @KarticaID = (SELECT TOP (1) ID FROM dbo.mainNoviKartice WHERE MainID = @AdminMain AND LTRIM(RTRIM(Naziv)) = @Kartica ORDER BY ID);
        IF @KarticaID IS NULL
        BEGIN
            SELECT @kolone = STUFF((SELECT N', ' + QUOTENAME(c.name) FROM sys.columns c
                                    WHERE c.object_id = OBJECT_ID('dbo.mainNoviKartice') AND c.is_identity = 0 AND c.is_computed = 0
                                      AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                                    ORDER BY c.column_id FOR XML PATH('')), 1, 2, N''),
                   @vrednosti = STUFF((SELECT N', ' + CASE c.name WHEN 'Naziv' THEN N'@Kartica'
                                                                   WHEN 'MainID' THEN N'@AdminMain'
                                                                   WHEN 'Parent' THEN N'NULL'
                                                                   WHEN 'ID' THEN N'(SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.mainNoviKartice)'
                                                                   ELSE QUOTENAME(c.name) END
                                       FROM sys.columns c
                                       WHERE c.object_id = OBJECT_ID('dbo.mainNoviKartice') AND c.is_identity = 0 AND c.is_computed = 0
                                         AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                                       ORDER BY c.column_id FOR XML PATH('')), 1, 2, N'');
            SET @sql = N'INSERT INTO dbo.mainNoviKartice (' + @kolone + N') SELECT ' + @vrednosti + N' FROM dbo.mainNoviKartice WHERE ID = @Izvor';
            EXEC sp_executesql @sql, N'@Izvor int, @Kartica nvarchar(50), @AdminMain int', @Izvor = @Sablon, @Kartica = @Kartica, @AdminMain = @AdminMain;
            SET @KarticaID = (SELECT TOP (1) ID FROM dbo.mainNoviKartice WHERE MainID = @AdminMain AND LTRIM(RTRIM(Naziv)) = @Kartica ORDER BY ID);
            PRINT N'Dodata kartica ' + @Kartica + N', ID = ' + CAST(@KarticaID AS nvarchar(10));
        END

        -- po jedan red za svakog korisnika sa pravom u Administraciji (kopija njegovog prvog reda)
        SELECT @kolone = STUFF((SELECT N', ' + QUOTENAME(c.name) FROM sys.columns c
                                WHERE c.object_id = OBJECT_ID('dbo.MainNoviPrava') AND c.is_identity = 0 AND c.is_computed = 0
                                  AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                                ORDER BY c.column_id FOR XML PATH('')), 1, 2, N''),
               @vrednosti = STUFF((SELECT N', ' + CASE c.name WHEN 'KarticaID' THEN N'@KarticaID'
                                                               WHEN 'MainID' THEN N'@AdminMain'
                                                               WHEN 'ID' THEN N'(SELECT ISNULL(MAX(ID), 0) FROM dbo.MainNoviPrava) + ROW_NUMBER() OVER (ORDER BY (SELECT 1))'
                                                               ELSE N'p.' + QUOTENAME(c.name) END
                                   FROM sys.columns c
                                   WHERE c.object_id = OBJECT_ID('dbo.MainNoviPrava') AND c.is_identity = 0 AND c.is_computed = 0
                                     AND TYPE_NAME(c.system_type_id) <> 'timestamp'
                                   ORDER BY c.column_id FOR XML PATH('')), 1, 2, N'');
        SET @sql = N'INSERT INTO dbo.MainNoviPrava (' + @kolone + N') SELECT ' + @vrednosti
                 + N' FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY Korisnik ORDER BY KarticaID) AS rbKorisnika'
                 + N'       FROM dbo.MainNoviPrava WHERE MainID = @AdminMain AND KarticaID <> @KarticaID) p'
                 + N' WHERE p.rbKorisnika = 1'
                 + N'   AND NOT EXISTS (SELECT 1 FROM dbo.MainNoviPrava x WHERE x.MainID = @AdminMain AND x.KarticaID = @KarticaID AND x.Korisnik = p.Korisnik);';
        EXEC sp_executesql @sql, N'@AdminMain int, @KarticaID int', @AdminMain = @AdminMain, @KarticaID = @KarticaID;
        DECLARE @korisnika int = (SELECT COUNT(*) FROM dbo.MainNoviPrava WHERE MainID = @AdminMain AND KarticaID = @KarticaID);
        PRINT N'Pravo „' + @Kartica + N'“ ima korisnika: ' + CAST(@korisnika AS nvarchar(10));
    END
END
ELSE
    PRINT N'Tabele prava (MainNovi, mainNoviKartice, MainNoviPrava) ne postoje: kartica za uređivanje mape nije dodata.';
GO
SET NOEXEC OFF;
GO
