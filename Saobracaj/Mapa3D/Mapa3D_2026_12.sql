/* =============================================================================================
   Skladište – 3D mapa polja (decembar 2026), faze 0–2 specifikacije „Skladište – 3D mapa polja“ v0.1.

   1. Tabele Mapa3DTip (izgled po tipu), Mapa3DPlan (plan terminala ili unutrašnjosti hale) i
      Mapa3DElement (jedan pravougaonik na planu, veza sa poljem ili objektom po ID-u).
   2. Pogledi: vw_Mapa3D_ElementPolje, vw_Mapa3D_Kontejneri, vw_Mapa3D_Palete, vw_Mapa3D_Roba (stanje lagera po polju).
   3. Procedure: sp_Mapa3D_Scena (sve za jedan plan), sp_Mapa3D_ElementPovezi (ručno uparivanje),
      sp_Mapa3D_Uparivanje (kontrolni pregled posle uvoza).

   Postojeće tabele (Skladista, SkladisteObjekat, SkladistaGrupa, KontejnerTekuce, RNCarinskoPaleta…)
   se samo čitaju: bez stranih ključeva ka njima i bez izmena (M3D-07). Elementi se pune iz programa:
   forma 3D mapa → „Početni uvoz“ (CSV sa slike terminala).

   Skripta se može pustiti više puta; drugo pokretanje ništa ne menja.
   ============================================================================================= */
SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------------------------------
   1. Tabele
   --------------------------------------------------------------------------------------------- */
IF OBJECT_ID('dbo.Mapa3DTip', 'U') IS NULL
CREATE TABLE dbo.Mapa3DTip (
    ID        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Mapa3DTip PRIMARY KEY,
    Oznaka    nvarchar(20)  NOT NULL CONSTRAINT UQ_Mapa3DTip UNIQUE,
    Naziv     nvarchar(60)  NOT NULL,
    Oblik     nvarchar(12)  NOT NULL CONSTRAINT CK_Mapa3DTip_Oblik
              CHECK (Oblik IN (N'PLOCA', N'HALA', N'SATOR', N'NADSTRESNICA', N'ZONA', N'LINIJA', N'MODEL')),
    VisinaM   decimal(6,2)  NOT NULL,
    BojaHex   char(7)       NOT NULL,
    ModelGLB  nvarchar(100) NULL,
    Aktivan   bit           NOT NULL CONSTRAINT DF_Mapa3DTip_Aktivan DEFAULT (1));
GO
IF OBJECT_ID('dbo.Mapa3DPlan', 'U') IS NULL
CREATE TABLE dbo.Mapa3DPlan (
    ID                int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Mapa3DPlan PRIMARY KEY,
    Oznaka            nvarchar(30)   NOT NULL CONSTRAINT UQ_Mapa3DPlan UNIQUE,
    Naziv             nvarchar(100)  NOT NULL,
    SkladistaGrupaID  int            NULL,             -- lokacija (SkladistaGrupa.ID), samo podatak
    RoditeljElementID int            NULL,             -- popunjeno = plan unutrašnjosti te hale (Mapa3DElement.ID)
    Pozadina          varbinary(max) NULL,             -- PNG, jedna slika za sve korisnike
    SirinaPx          int            NOT NULL,
    VisinaPx          int            NOT NULL,
    MetaraPoPx        decimal(9,5)   NOT NULL CONSTRAINT DF_Mapa3DPlan_M DEFAULT (0.30),
    Aktivan           bit            NOT NULL CONSTRAINT DF_Mapa3DPlan_Aktivan DEFAULT (1),
    Datum             datetime       NULL,
    Korisnik          nvarchar(50)   NULL);
GO
IF OBJECT_ID('dbo.Mapa3DElement', 'U') IS NULL
CREATE TABLE dbo.Mapa3DElement (
    ID                 int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Mapa3DElement PRIMARY KEY,
    PlanID             int           NOT NULL CONSTRAINT FK_Mapa3DElement_Plan REFERENCES dbo.Mapa3DPlan (ID),
    TipID              int           NOT NULL CONSTRAINT FK_Mapa3DElement_Tip  REFERENCES dbo.Mapa3DTip (ID),
    SkladistaID        int           NULL,             -- Skladista.ID (polje), bez FK
    SkladisteObjekatID int           NULL,             -- SkladisteObjekat.ID (hala, šator…), bez FK
    Oznaka             nvarchar(40)  NOT NULL,         -- natpis na sceni; veza je samo po ID-u (M3D-02)
    X decimal(9,2) NOT NULL, Y decimal(9,2) NOT NULL,
    W decimal(9,2) NOT NULL, H decimal(9,2) NOT NULL,
    Rotacija           decimal(6,2)  NOT NULL CONSTRAINT DF_Mapa3DElement_Rot DEFAULT (0),
    Tacke              nvarchar(max) NULL,             -- JSON tačke za liniju (kolosek)
    Sloj               tinyint       NOT NULL CONSTRAINT DF_Mapa3DElement_Sloj DEFAULT (1),   -- 0 podloga
    VisinaM            decimal(6,2)  NULL,             -- NULL = iz tipa
    Redova             tinyint       NULL,             -- NULL = automatska mreža
    Mesta              tinyint       NULL,
    MaxNivo            tinyint       NULL,
    Napomena           nvarchar(200) NULL,
    Datum              datetime      NULL,
    Korisnik           nvarchar(50)  NULL,
    CONSTRAINT CK_Mapa3DElement_Veza CHECK (SkladistaID IS NULL OR SkladisteObjekatID IS NULL),
    CONSTRAINT CK_Mapa3DElement_Mere CHECK (W > 0 AND H > 0));
GO
-- M3D-01: polje i objekat imaju najviše jedan element
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Mapa3DElement_Polje' AND object_id = OBJECT_ID('dbo.Mapa3DElement'))
    CREATE UNIQUE INDEX UX_Mapa3DElement_Polje ON dbo.Mapa3DElement (SkladistaID) WHERE SkladistaID IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Mapa3DElement_Objekat' AND object_id = OBJECT_ID('dbo.Mapa3DElement'))
    CREATE UNIQUE INDEX UX_Mapa3DElement_Objekat ON dbo.Mapa3DElement (SkladisteObjekatID) WHERE SkladisteObjekatID IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Mapa3DElement_Plan' AND object_id = OBJECT_ID('dbo.Mapa3DElement'))
    CREATE INDEX IX_Mapa3DElement_Plan ON dbo.Mapa3DElement (PlanID);
GO

INSERT dbo.Mapa3DTip (Oznaka, Naziv, Oblik, VisinaM, BojaHex)
SELECT v.o, v.n, v.s, v.h, v.b FROM (VALUES
    (N'POLJE',        N'Otvoreno polje',   N'PLOCA',        0.15, '#E9EDF0'),
    (N'REEFER',       N'Reefer polje',     N'PLOCA',        0.15, '#BFE3F2'),
    (N'HALA',         N'Hala / skladište', N'HALA',         8,    '#44546A'),
    (N'HALA_ADR',     N'ADR skladište',    N'HALA',         8,    '#C96A1B'),
    (N'SATOR',        N'Šator / balon',    N'SATOR',        5,    '#538135'),
    (N'NADSTRESNICA', N'Nadstrešnica',     N'NADSTRESNICA', 5,    '#6B8F4E'),
    (N'ZONA',         N'Radna zona',       N'ZONA',         0.05, '#92D050'),
    (N'DEKOR',        N'Zgrada (dekor)',   N'HALA',         4,    '#D9D9D9'),
    (N'KOLOSEK',      N'Kolosek',          N'LINIJA',       0.2,  '#333333')) v (o, n, s, h, b)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Mapa3DTip t WHERE t.Oznaka = v.o);
PRINT 'Tabele Mapa3DTip, Mapa3DPlan i Mapa3DElement su spremne.';
GO

/* ---------------------------------------------------------------------------------------------
   2. Pogledi
   --------------------------------------------------------------------------------------------- */
-- Element → polja čiji se sadržaj crta na njemu: polje direktno, ili sva polja objekta (hala).
-- Polje objekta koje na istom planu ima svoj element ne broji se dva puta.
CREATE OR ALTER VIEW dbo.vw_Mapa3D_ElementPolje AS
    SELECT e.ID AS ElementID, e.PlanID, e.SkladistaID
    FROM dbo.Mapa3DElement e
    WHERE e.SkladistaID IS NOT NULL
    UNION ALL
    SELECT e.ID, e.PlanID, s.ID
    FROM dbo.Mapa3DElement e
    JOIN dbo.Skladista s ON s.SkladisteObjekatID = e.SkladisteObjekatID
    WHERE e.SkladisteObjekatID IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e2 WHERE e2.SkladistaID = s.ID AND e2.PlanID = e.PlanID);
GO

-- Kontejneri na poljima; LEFT JOIN da kontejner bez pozicije, brodara ili kvaliteta ne nestane (nalaz 1.1)
CREATE OR ALTER VIEW dbo.vw_Mapa3D_Kontejneri AS
    SELECT k.Skladiste AS skladistaId,
           RTRIM(k.Kontejner) AS kontejner,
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

-- Carinske palete na poljima: preostala koleta po paleti (M3D-05: izdate se ne prikazuju).
-- Magacinski broj kao „broj/godina“ kad postoji dbo.fnMagacinskiBrojOznaka (Carina_MagacinskiBrojGodina_2026_11.sql).
DECLARE @mb nvarchar(200) =
    CASE WHEN OBJECT_ID('dbo.fnMagacinskiBrojOznaka', 'FN') IS NOT NULL
         THEN N'dbo.fnMagacinskiBrojOznaka(rn.MagacinskiBroj)'
         ELSE N'CONVERT(nvarchar(20), rn.MagacinskiBroj)' END;
DECLARE @sql nvarchar(max) = N'
CREATE OR ALTER VIEW dbo.vw_Mapa3D_Palete AS
    SELECT p.IDSkladista AS skladistaId,
           p.ID AS paletaId,
           CONVERT(varchar(13), p.BrojPalete) AS brojPalete,
           p.BrojKontejnera AS kontejner,
           rn.MagacinskiBroj AS mbId,
           ' + @mb + N' AS mb,
           pr.ID AS prijemnicaId,
           CASE WHEN RTRIM(pr.Status) = N''ZA'' THEN 0 ELSE 1 END AS uPrijemu,
           SUM(ps.Koleta - ISNULL(i.Izdato, 0)) AS koleta,
           SUM(ISNULL(i.Rezervisano, 0)) AS rezervisano
    FROM dbo.RNCarinskoPaleta p
    JOIN dbo.RNCarinskoPaletaStavka ps        ON ps.IDPalete = p.ID
    JOIN dbo.RNCarinskoSkladistePrijemnica pr ON pr.ID = p.IDPrijemnice
    JOIN dbo.RadniNalogSkladista rn           ON rn.ID = pr.RN
    OUTER APPLY (SELECT SUM(CASE WHEN x.Status = 2 THEN x.Koleta ELSE 0 END) AS Izdato,
                        SUM(CASE WHEN x.Status = 1 AND r.ID IS NOT NULL THEN x.Koleta ELSE 0 END) AS Rezervisano
                 FROM dbo.RNCarinskoPaletaIzlaz x
                 LEFT JOIN dbo.RadniNalogSkladista r ON r.ID = x.RN
                 WHERE x.IDPalete = p.ID AND x.IDStavke = ps.IDStavke) i
    WHERE p.IDSkladista IS NOT NULL AND p.Status <> 3
    GROUP BY p.IDSkladista, p.ID, p.BrojPalete, p.BrojKontejnera, rn.MagacinskiBroj, pr.ID, pr.Status
    HAVING SUM(ps.Koleta - ISNULL(i.Izdato, 0)) > 0;';
IF OBJECT_ID('dbo.RNCarinskoPaleta', 'U') IS NOT NULL AND OBJECT_ID('dbo.RNCarinskoPaletaIzlaz', 'U') IS NOT NULL
    EXEC (@sql);
ELSE
    -- baza bez carinskih paleta (druga firma): prazan pogled istog oblika
    EXEC (N'CREATE OR ALTER VIEW dbo.vw_Mapa3D_Palete AS
        SELECT CAST(NULL AS int) AS skladistaId, CAST(NULL AS int) AS paletaId, CAST(NULL AS varchar(13)) AS brojPalete,
               CAST(NULL AS nvarchar(30)) AS kontejner, CAST(NULL AS int) AS mbId, CAST(NULL AS nvarchar(20)) AS mb,
               CAST(NULL AS int) AS prijemnicaId, 0 AS uPrijemu, 0 AS koleta, 0 AS rezervisano
        WHERE 1 = 0;');
GO

-- Roba po polju iz stanja lagera (isti obračun kao forma Stanje lagera, PregledLagera.cs): stavke potvrđenih
-- prijemnica (status ZA) sa prometom; preostalo = primljeno po prometu − izdato (veće od prometa i izlaza po paletama).
--   A) stavka na paletama sa poljem: preostala koleta po polju palete (jedna stavka može biti na više polja);
--   B) ostale stavke: polje iz pozicije stavke (Skladista.Naziv, kao kolona Pozicija u Stanju lagera),
--      inače Promet.SkladisteU; bez polja → skladistaId NULL (lista „Roba van mape“).
DECLARE @mb2 nvarchar(200) =
    CASE WHEN OBJECT_ID('dbo.fnMagacinskiBrojOznaka', 'FN') IS NOT NULL
         THEN N'dbo.fnMagacinskiBrojOznaka(rn.MagacinskiBroj)'
         ELSE N'CONVERT(nvarchar(20), rn.MagacinskiBroj)' END;
DECLARE @vlasnik nvarchar(300) =
    CASE WHEN OBJECT_ID('dbo.VlasniciRobe', 'U') IS NOT NULL
         THEN N'(SELECT TOP 1 RTRIM(v.Naziv) FROM dbo.VlasniciRobe v WHERE v.id = rn.VlasnikRobe)'
         ELSE N'CAST(NULL AS nvarchar(100))' END;
DECLARE @palete bit =
    CASE WHEN OBJECT_ID('dbo.RNCarinskoPaleta', 'U') IS NOT NULL AND OBJECT_ID('dbo.RNCarinskoPaletaIzlaz', 'U') IS NOT NULL
         THEN 1 ELSE 0 END;
DECLARE @izdatoPalete nvarchar(300) = CASE WHEN @palete = 1
    THEN N'(SELECT SUM(x.Koleta) FROM dbo.RNCarinskoPaletaIzlaz x WHERE x.IDStavke = s.ID AND x.Status = 2)'
    ELSE N'CAST(0 AS int)' END;
DECLARE @naPaletama nvarchar(300) = CASE WHEN @palete = 1
    THEN N'EXISTS (SELECT 1 FROM dbo.RNCarinskoPaletaStavka ps JOIN dbo.RNCarinskoPaleta p ON p.ID = ps.IDPalete
                   WHERE ps.IDStavke = s.ID AND p.IDSkladista IS NOT NULL AND p.Status <> 3)'
    ELSE N'1 = 0' END;
DECLARE @sql2 nvarchar(max) = N'
CREATE OR ALTER VIEW dbo.vw_Mapa3D_Roba AS
    WITH Stavke AS (
        SELECT s.ID AS stavkaId, s.IDNadredjena AS prijemnica, s.RB AS rb,
               rn.MagacinskiBroj AS mbId, ' + @mb2 + N' AS mb, ' + @vlasnik + N' AS vlasnik,
               RTRIM(CONVERT(nvarchar(500), s.Naziv)) AS naziv, RTRIM(CONVERT(nvarchar(50), s.JM)) AS jm,
               RTRIM(CONVERT(nvarchar(200), s.Pozicija)) AS pozicija,
               pm.Prim - CASE WHEN ISNULL(ip.Izdato, 0) > ISNULL(pm.Izd, 0) THEN ISNULL(ip.Izdato, 0) ELSE ISNULL(pm.Izd, 0) END AS koleta,
               pm.SkladisteU,
               CASE WHEN ' + @naPaletama + N' THEN 1 ELSE 0 END AS naPaletama
        FROM dbo.RNCarinskoPrijemnicaStavke s
        JOIN dbo.RNCarinskoSkladistePrijemnica pr ON pr.ID = s.IDNadredjena
        JOIN dbo.RadniNalogSkladista rn           ON rn.ID = pr.RN
        CROSS APPLY (SELECT SUM(p.PrPrimKol) AS Prim, SUM(p.PrIzdKol) AS Izd, MAX(p.SkladisteU) AS SkladisteU
                     FROM dbo.Promet p
                     WHERE p.IDSaDokumenta = s.ID AND p.MagacinskiBroj = rn.MagacinskiBroj) pm
        OUTER APPLY (SELECT ' + @izdatoPalete + N' AS Izdato) ip
        WHERE RTRIM(pr.Status) = N''ZA'' AND pm.Prim IS NOT NULL
    )
    -- B) stavke bez paleta na poljima
    SELECT COALESCE(poz.ID, sk.ID) AS skladistaId, st.stavkaId, st.prijemnica, st.rb, st.mbId, st.mb, st.vlasnik,
           st.naziv, st.jm, st.pozicija, st.koleta
    FROM Stavke st
    OUTER APPLY (SELECT TOP 1 x.ID FROM dbo.Skladista x
                 WHERE st.pozicija <> N'''' AND RTRIM(x.Naziv) = st.pozicija ORDER BY x.ID) poz
    LEFT JOIN dbo.Skladista sk ON sk.ID = st.SkladisteU
    WHERE st.naPaletama = 0 AND st.koleta > 0';
IF @palete = 1
    SET @sql2 += N'
    UNION ALL
    -- A) stavke na paletama: preostalo po polju palete
    SELECT p.IDSkladista, st.stavkaId, st.prijemnica, st.rb, st.mbId, st.mb, st.vlasnik, st.naziv, st.jm, st.pozicija,
           SUM(ps.Koleta - ISNULL(i.Izdato, 0))
    FROM Stavke st
    JOIN dbo.RNCarinskoPaletaStavka ps ON ps.IDStavke = st.stavkaId
    JOIN dbo.RNCarinskoPaleta p        ON p.ID = ps.IDPalete AND p.IDSkladista IS NOT NULL AND p.Status <> 3
    OUTER APPLY (SELECT SUM(x.Koleta) AS Izdato FROM dbo.RNCarinskoPaletaIzlaz x
                 WHERE x.IDPalete = p.ID AND x.IDStavke = ps.IDStavke AND x.Status = 2) i
    WHERE st.naPaletama = 1
    GROUP BY p.IDSkladista, st.stavkaId, st.prijemnica, st.rb, st.mbId, st.mb, st.vlasnik, st.naziv, st.jm, st.pozicija
    HAVING SUM(ps.Koleta - ISNULL(i.Izdato, 0)) > 0';
IF OBJECT_ID('dbo.RNCarinskoPrijemnicaStavke', 'U') IS NOT NULL AND OBJECT_ID('dbo.Promet', 'U') IS NOT NULL
    EXEC (@sql2);
ELSE
    -- baza bez skladišnih prijemnica (druga firma): prazan pogled istog oblika
    EXEC (N'CREATE OR ALTER VIEW dbo.vw_Mapa3D_Roba AS
        SELECT CAST(NULL AS int) AS skladistaId, CAST(NULL AS int) AS stavkaId, CAST(NULL AS int) AS prijemnica,
               CAST(NULL AS int) AS rb, CAST(NULL AS int) AS mbId, CAST(NULL AS nvarchar(20)) AS mb,
               CAST(NULL AS nvarchar(100)) AS vlasnik, CAST(NULL AS nvarchar(500)) AS naziv, CAST(NULL AS nvarchar(50)) AS jm,
               CAST(NULL AS nvarchar(200)) AS pozicija, CAST(0 AS decimal(18,3)) AS koleta
        WHERE 1 = 0;');
PRINT 'Pogledi vw_Mapa3D_* su spremni.';
GO

/* ---------------------------------------------------------------------------------------------
   3. Procedure
   --------------------------------------------------------------------------------------------- */
-- Sve za jedan plan, pet skupova: plan, elementi, kontejneri, palete, roba van mape (M3D-06)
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

    -- 3. kontejneri
    SELECT ep.ElementID AS elementId, k.skladistaId, RTRIM(sk.SkNaziv) AS polje, k.kontejner, k.pozicija, k.tip,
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

    -- 5. roba na poljima bez elementa ni na jednom planu (M3D-06), samo za glavni plan;
    --    poslednji red „(bez polja)“: stavke lagera kojima se polje ne može odrediti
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
END
GO

-- Ručno uparivanje elementa sa poljem ili objektom (oba NULL = element ostaje bez veze).
-- Menja samo Mapa3DElement; polje i objekat se ne diraju (M3D-03, M3D-07).
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_ElementPovezi
    @ElementID          int,
    @SkladistaID        int = NULL,
    @SkladisteObjekatID int = NULL,
    @Korisnik           nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @SkladistaID IS NOT NULL AND @SkladisteObjekatID IS NOT NULL
        THROW 50001, N'Element se vezuje za polje ili za objekat, ne za oba.', 1;
    IF @SkladistaID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Skladista WHERE ID = @SkladistaID)
        THROW 50002, N'Polje ne postoji.', 1;
    IF @SkladisteObjekatID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.SkladisteObjekat WHERE ID = @SkladisteObjekatID)
        THROW 50003, N'Objekat ne postoji.', 1;

    DECLARE @zauzeto nvarchar(40) =
        (SELECT TOP 1 Oznaka FROM dbo.Mapa3DElement
         WHERE ID <> @ElementID
           AND ((@SkladistaID IS NOT NULL AND SkladistaID = @SkladistaID)
             OR (@SkladisteObjekatID IS NOT NULL AND SkladisteObjekatID = @SkladisteObjekatID)));
    IF @zauzeto IS NOT NULL
    BEGIN
        DECLARE @poruka nvarchar(200) = N'Izabrano polje ili objekat već ima element na mapi: ' + @zauzeto + N'.';
        THROW 50004, @poruka, 1;
    END

    UPDATE dbo.Mapa3DElement
    SET SkladistaID = @SkladistaID, SkladisteObjekatID = @SkladisteObjekatID, Datum = GETDATE(), Korisnik = @Korisnik
    WHERE ID = @ElementID;
    IF @@ROWCOUNT = 0
        THROW 50005, N'Element ne postoji.', 1;
END
GO

-- Kontrolni pregled posle uvoza: aktivna polja koja nemaju element ni preko objekta (faza 1 je gotova kad je prazno)
CREATE OR ALTER PROCEDURE dbo.sp_Mapa3D_Uparivanje
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.ID AS [ID polja], RTRIM(s.SkNaziv) AS [Polje], RTRIM(s.Naziv) AS [Naziv],
           RTRIM(o.Oznaka) AS [Objekat], RTRIM(g.Oznaka) AS [Lokacija]
    FROM dbo.Skladista s
    LEFT JOIN dbo.SkladisteObjekat o ON o.ID = s.SkladisteObjekatID
    LEFT JOIN dbo.SkladistaGrupa g   ON g.ID = ISNULL(o.SkladistaGrupaID, s.GrupaPoljaID)
    WHERE ISNULL(s.Aktivan, 0) = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e
                      WHERE e.SkladistaID = s.ID
                         OR (e.SkladisteObjekatID IS NOT NULL AND e.SkladisteObjekatID = s.SkladisteObjekatID))
    ORDER BY g.Oznaka, s.SkNaziv;
END
GO
PRINT 'Procedure sp_Mapa3D_* su spremne.';
GO
