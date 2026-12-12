/*
    Železnički transport: tabele dbo.Zel* u Leget bazi, iste kao u Amtegri (DB 084, 093, 085, 086, 099-105).
    Program pristupa nalogom korisnika; nema posebne veze sa Amtegra bazom.
    Generisano iz Amtegra skripti (12.12.2026). Tabele, kolone, ograničenja, okidači i početni šifarnici su isti, osim veza ka Leget tabelama:
      - CreatedBy, ModifiedBy, PotvrdioID i ostale kolone korisnika: nvarchar(50) sa Leget korisničkim imenom (Amtegra: int -> Users)
      - Drzava: char(3) -> Drzave(DrSifra);  Partneri -> Partnerji(PaSifra);  Zaposleni -> Delavci(DeSifra);  NHM -> NHM(ID)
      - bez stranog ključa (tabele ne postoje ili nemaju primarni ključ): ServisSredstvoID (nullable, bez UNIQUE), TipKontejneraID,
        VrstaRobeADRID, ZelTeretnice.Status
      - procedura početnih podataka: dbo.Zel_PocetniPodaci, autor 'sistem'; ne menja postojeće Leget tabele (NHM.RID ostaje kakav jeste),
        bez Servis vrste sredstva „Lokomotiva“ i vrste dokumenta ZTR (te tabele nisu u Leget bazi)
    Svaki deo je u svojoj transakciji i može se pustiti više puta (ne briše i ne menja postojeće podatke). sqlcmd sa -I.
*/
-- ===================== iz Amtegra 084_Zeleznicki_Sifarnici.sql =====================
-- Amtegra 084: Železnički saobraćaj, faza 1A — šifarnici (spec-faza-1AB-Operater.md, §2).
-- ZelStatusiVozova, ZelTipoviPrevoza, ZelRazlozi (tip PRIMARNI / SEKUNDARNI / SOPSTVENI), ZelSerijeVagona, ZelTipoviTelegrama.
-- Početne vrednosti su prepisane iz starog rešenja (bez imena firme, uz srpska slova) i upisuju se samo u prazne tabele,
-- procedurom dbo.Zel_PocetniPodaci koju poziva i „Podesi firmu" pri prvom pokretanju. NHM: oznaka RID za tečne gasove (2711),
-- hlor (28011000) i biodizel (3826), samo dok nijedan NHM nije označen (izmene korisnika se ne gaze).
-- Izvršiti posle 082 u bazi firme (sqlcmd sa -I); ne zavisi od 087–098. Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.NHM',N'U') IS NULL
  RAISERROR(N'Prvo izvršite dopune zaključno sa 082 (i 035 za NHM).',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelStatusiVozova',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelStatusiVozova(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelStatusiVozova PRIMARY KEY,
 Naziv nvarchar(50) NOT NULL,
 Redosled int NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelStatusiVozova_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelStatusiVozova_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelStatusiVozova_Naziv UNIQUE(Naziv),
 CONSTRAINT CK_ZelStatusiVozova_Naziv CHECK(LEN(Naziv)>0),
 CONSTRAINT CK_ZelStatusiVozova_Redosled CHECK(Redosled IS NULL OR Redosled BETWEEN 1 AND 999));');
 IF OBJECT_ID(N'dbo.ZelTipoviPrevoza',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTipoviPrevoza(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTipoviPrevoza PRIMARY KEY,
 Naziv nvarchar(50) NOT NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelTipoviPrevoza_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTipoviPrevoza_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTipoviPrevoza_Naziv UNIQUE(Naziv),
 CONSTRAINT CK_ZelTipoviPrevoza_Naziv CHECK(LEN(Naziv)>0));');
 IF OBJECT_ID(N'dbo.ZelRazlozi',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelRazlozi(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelRazlozi PRIMARY KEY,
 Naziv nvarchar(150) NOT NULL,
 Tip nvarchar(10) NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelRazlozi_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelRazlozi_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelRazlozi_Naziv UNIQUE(Naziv),
 CONSTRAINT CK_ZelRazlozi_Naziv CHECK(LEN(Naziv)>0),
 CONSTRAINT CK_ZelRazlozi_Tip CHECK(Tip IS NULL OR Tip IN(N''PRIMARNI'',N''SEKUNDARNI'',N''SOPSTVENI'')));');
 IF OBJECT_ID(N'dbo.ZelSerijeVagona',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelSerijeVagona(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelSerijeVagona PRIMARY KEY,
 Serija nvarchar(50) NOT NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelSerijeVagona_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelSerijeVagona_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelSerijeVagona_Serija UNIQUE(Serija),
 CONSTRAINT CK_ZelSerijeVagona_Serija CHECK(LEN(Serija)>0));');
 IF OBJECT_ID(N'dbo.ZelTipoviTelegrama',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTipoviTelegrama(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTipoviTelegrama PRIMARY KEY,
 Naziv nvarchar(50) NOT NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelTipoviTelegrama_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTipoviTelegrama_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTipoviTelegrama_Naziv UNIQUE(Naziv),
 CONSTRAINT CK_ZelTipoviTelegrama_Naziv CHECK(LEN(Naziv)>0));');
 -- Početni podaci modula (podaci firme, menjaju se u šifarnicima). Poziva ih i „Podesi firmu" (InitialDataSeeder, posle NHM šifri).
 IF OBJECT_ID(N'dbo.Zel_PocetniPodaci',N'P') IS NOT NULL EXEC(N'DROP PROCEDURE dbo.Zel_PocetniPodaci;');
 EXEC(N'CREATE PROCEDURE dbo.Zel_PocetniPodaci @seed nvarchar(50)
AS
BEGIN
 -- Početni podaci Železničkog saobraćaja (084); upisuje se samo u prazne tabele. Transakciju otvara pozivalac.
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF @seed IS NULL OR LEN(@seed)=0
 BEGIN
  RAISERROR(N''084: autor početnih podataka (korisnik) ne postoji.'',16,1);
  RETURN;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelStatusiVozova)
  INSERT dbo.ZelStatusiVozova(Naziv,Redosled,isActive,CreatedBy) SELECT v.Naziv,v.Redosled,1,@seed FROM (
   SELECT N''Najava'' AS Naziv,1 AS Redosled
   UNION ALL SELECT N''Najava prevoznika'',2
   UNION ALL SELECT N''Prijem u toku'',3
   UNION ALL SELECT N''Nije pokrenuto – u Srbiji'',4
   UNION ALL SELECT N''U putu'',5
   UNION ALL SELECT N''Predaja u toku'',6
   UNION ALL SELECT N''Predato'',7
   UNION ALL SELECT N''Otkazano'',8
   UNION ALL SELECT N''Čeka povratak'',9) v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelTipoviPrevoza)
  INSERT dbo.ZelTipoviPrevoza(Naziv,isActive,CreatedBy) SELECT v.Naziv,1,@seed FROM (
   SELECT N''Nije definisan'' AS Naziv
   UNION ALL SELECT N''Unutrašnji prazan''
   UNION ALL SELECT N''Unutrašnji pun''
   UNION ALL SELECT N''Uvoz/izvoz/tranzit prazno''
   UNION ALL SELECT N''Uvoz/tranzit tovareno''
   UNION ALL SELECT N''Izvoz tovareno'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelRazlozi)
  INSERT dbo.ZelRazlozi(Naziv,Tip,isActive,CreatedBy) SELECT v.Naziv,v.Tip,1,@seed FROM (
   SELECT N''Nema'' AS Naziv,CAST(NULL AS nvarchar(10)) AS Tip
   UNION ALL SELECT N''Čeka na otpremu'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na ulaznom, prostornom ili zaštitnom signalu'',N''PRIMARNI''
   UNION ALL SELECT N''Dispečersko naređenje'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje nastalo krivicom zaposlenog kod upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Ulaz/izlaz u skretanje'',N''PRIMARNI''
   UNION ALL SELECT N''Saobraćaj nepravilnim kolosekom'',N''PRIMARNI''
   UNION ALL SELECT N''Smanjenje brzine na zahtev upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Uručivanje naloga mašinovođi'',N''PRIMARNI''
   UNION ALL SELECT N''Neplaniran zatvor pruge od strane upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar putnog prelaza'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar na kontaktnoj mreži'',N''PRIMARNI''
   UNION ALL SELECT N''Produženo bavljenje pružnih vozila'',N''PRIMARNI''
   UNION ALL SELECT N''Kašnjenje uzrokovano laganom vožnjom'',N''PRIMARNI''
   UNION ALL SELECT N''Lom šine'',N''PRIMARNI''
   UNION ALL SELECT N''Deformacija koloseka'',N''PRIMARNI''
   UNION ALL SELECT N''Tehnička neispravnost skretnica'',N''PRIMARNI''
   UNION ALL SELECT N''Sudar, nalet, iskliznuće, izbegnut sudar pružnih vozila'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar signalno-sigurnosnih i telekomunikacionih uređaja'',N''PRIMARNI''
   UNION ALL SELECT N''Produženje predviđenog zatvora (više od 30 min.)'',N''PRIMARNI''
   UNION ALL SELECT N''Povećana frekvencija putnika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na osoblje železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na lokomotivu ili motornu garnituru'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje nastalo krivicom zaposlenog železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čišćenje kola ili garniture na zahtev železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Proba kočnica'',N''PRIMARNI''
   UNION ALL SELECT N''Neispravnost kola, vučnog vozila ili garniture'',N''PRIMARNI''
   UNION ALL SELECT N''Popravka na kolima bez otkačivanja'',N''PRIMARNI''
   UNION ALL SELECT N''Smanjena brzina voza zbog kvara na kolima/garnituri/vučnom vozilu'',N''PRIMARNI''
   UNION ALL SELECT N''Promena sastava na zahtev železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Intervencija pripadnika MUP-a'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na manevarsku lokomotivu'',N''PRIMARNI''
   UNION ALL SELECT N''Smena osoblja železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka zbog sastavljanja voza'',N''PRIMARNI''
   UNION ALL SELECT N''Vaganje'',N''PRIMARNI''
   UNION ALL SELECT N''Prevoz naročite pošiljke'',N''PRIMARNI''
   UNION ALL SELECT N''Zaustavljanje radi hlađenja kočionih papuča'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje prouzrokovano obrtom garniture/vučnog vozila istog sastava'',N''PRIMARNI''
   UNION ALL SELECT N''Nesreća ili nezgoda na industrijskom koloseku korisnika prevoza'',N''PRIMARNI''
   UNION ALL SELECT N''Prekid vazdušnog voda kočionog sistema'',N''PRIMARNI''
   UNION ALL SELECT N''Prolazak voza pored signala koji daje signal da je dalja vožnja zabranjena'',N''PRIMARNI''
   UNION ALL SELECT N''Nedopušten prolazak voza kroz službeno mesto gde je imao zaustavljanje'',N''PRIMARNI''
   UNION ALL SELECT N''Državne potrebe'',N''PRIMARNI''
   UNION ALL SELECT N''Voz primljen sa kašnjenjem od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Odbijen prijem voza od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na vozopratno osoblje druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Izbacivanje neispravnih kola druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Izbacivanje pogrešno upućenih kola druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje zaposlenog druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Voz neispravno sastavljen od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Elementarne nepogode (klizišta, poplava, bujica, snežni nanosi, lavine, požar, magla...)'',N''PRIMARNI''
   UNION ALL SELECT N''Ispadanje iz voza'',N''PRIMARNI''
   UNION ALL SELECT N''Uskakanje ili iskakanje iz voza'',N''PRIMARNI''
   UNION ALL SELECT N''Zadržavanje voza od strane pripadnika MUP-a'',N''PRIMARNI''
   UNION ALL SELECT N''Zadržavanje voza od strane carinsko-inspekcijskih organa'',N''PRIMARNI''
   UNION ALL SELECT N''Zloupotreba pomoćne kočnice'',N''PRIMARNI''
   UNION ALL SELECT N''Intervencija hitne pomoći'',N''PRIMARNI''
   UNION ALL SELECT N''Lom uređaja na putnom prelazu'',N''PRIMARNI''
   UNION ALL SELECT N''Kamenovanje voza'',N''PRIMARNI''
   UNION ALL SELECT N''Otuđenje opreme ili uređaja u vlasništvu infrastrukture'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na ukrštanje'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka zbog preticanja'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na odjavu'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka vezu sa vozom koji je u zakašnjenju'',N''SEKUNDARNI''
   UNION ALL SELECT N''Produženo zadržavanje u stanici zbog čekanja na redovni prolazak'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na lokomotivu ili garnituru iz obrta'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na osoblje železničkog prevoznika iz obrta'',N''SEKUNDARNI''
   UNION ALL SELECT N''Zakašnjenje prouzrokovano kvarom vučnog vozila drugog voza'',N''SEKUNDARNI''
   UNION ALL SELECT N''Veza voza (putnika ili bruta) od druge železničke uprave'',N''SEKUNDARNI''
   UNION ALL SELECT N''Zloupotreba pomoćnih kočnica na drugom vozu'',N''SEKUNDARNI''
   UNION ALL SELECT N''Najavljeni štrajk IŽS ili prevoznika'',N''SEKUNDARNI''
   UNION ALL SELECT N''Nesreća ili nezgoda drugog voza'',N''SEKUNDARNI''
   UNION ALL SELECT N''Defekt mašine'',N''SOPSTVENI'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelSerijeVagona)
  INSERT dbo.ZelSerijeVagona(Serija,isActive,CreatedBy) SELECT v.Serija,1,@seed FROM (
   SELECT N''Ea'' AS Serija
   UNION ALL SELECT N''Eas''
   UNION ALL SELECT N''Fa''
   UNION ALL SELECT N''Ga''
   UNION ALL SELECT N''Ha''
   UNION ALL SELECT N''Kg''
   UNION ALL SELECT N''La''
   UNION ALL SELECT N''Rg''
   UNION ALL SELECT N''Ri''
   UNION ALL SELECT N''Sg''
   UNION ALL SELECT N''Ta''
   UNION ALL SELECT N''Ua''
   UNION ALL SELECT N''Za''
   UNION ALL SELECT N''Lok'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelTipoviTelegrama)
  INSERT dbo.ZelTipoviTelegrama(Naziv,isActive,CreatedBy) VALUES(N''Zatvori na trasi'',1,@seed);
END;');
 DECLARE @seed nvarchar(50);
 SET @seed=N'sistem';
 IF @seed IS NULL PRINT N'084: baza još nema korisnika; početni šifarnici Železničkog saobraćaja biće upisani kroz „Podesi firmu" pri prvom pokretanju.';
 ELSE EXEC dbo.Zel_PocetniPodaci @seed;
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'084: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 093_Zeleznicka_Mreza.sql =====================
-- Amtegra 093: zajednička železnička mreža za Iznajmljivanje vagona i Železnički saobraćaj (stanice i veze mreže) i oznaka RID na NHM.
-- Šema stanica i veza je ista kao u specifikaciji Železničkog operatera (spec-faza-1AB-Operater.md, §3.1), da je Operater kasnije samo proširuje
-- (Registar pruga, pruge, mesta na pruzi i veza → pruga dolaze sa Operaterom). Mreža je neusmerena: jedna veza važi u oba smera.
-- Stanice i veze se jednom uvoze iz stare baze skriptom DB/Uvoz/Zel_Uvoz_Mreza_Perftech.sql, a posle se održavaju samo u Amtegri.
-- Izvršiti posle 092 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.NHM',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 092_IznajmljivanjeVagona_Osnova.sql (i 035 za NHM).',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelStanice',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelStanice(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelStanice PRIMARY KEY,
 Naziv nvarchar(100) NOT NULL,
 NazivCir nvarchar(100) NULL,
 NazivRegistar nvarchar(120) NULL,
 AltNazivi nvarchar(300) NULL,
 UIC nvarchar(10) NULL,
 Kod nvarchar(20) NULL,
 SifraIZS int NULL,
 Drzava char(3) NULL CONSTRAINT FK_ZelStanice_Drzava REFERENCES dbo.Drzave(DrSifra),
 VrstaMesta nvarchar(40) NULL,
 VrstaKod int NULL,
 Granicna bit NOT NULL CONSTRAINT DF_ZelStanice_Granicna DEFAULT 0,
 GranicniPrelaz bit NOT NULL CONSTRAINT DF_ZelStanice_GranicniPrelaz DEFAULT 0,
 AdministrativnaLinija bit NOT NULL CONSTRAINT DF_ZelStanice_AdministrativnaLinija DEFAULT 0,
 KiM bit NOT NULL CONSTRAINT DF_ZelStanice_KiM DEFAULT 0,
 Cvor bit NOT NULL CONSTRAINT DF_ZelStanice_Cvor DEFAULT 0,
 Latitude float NULL,
 Longitude float NULL,
 KoordIzvor nvarchar(20) NULL,
 Posednutost nvarchar(10) NULL,
 OtvorenaZa nvarchar(10) NULL,
 Vaga nvarchar(10) NULL,
 Rampa nvarchar(10) NULL,
 MaxDuzinaVozaAB int NULL,
 MaxDuzinaVozaBA int NULL,
 KolosekAB nvarchar(30) NULL,
 KolosekBA nvarchar(30) NULL,
 Regulisanje nvarchar(40) NULL,
 Osiguranje nvarchar(10) NULL,
 NagibStanice decimal(6,2) NULL,
 MinRadijus int NULL,
 NadmorskaVisina decimal(7,2) NULL,
 RegKljuc nvarchar(80) NULL,
 GlavnaStanicaID int NULL CONSTRAINT FK_ZelStanice_GlavnaStanica REFERENCES dbo.ZelStanice(ID),
 Izvor nvarchar(20) NOT NULL CONSTRAINT DF_ZelStanice_Izvor DEFAULT N''RUCNO'',
 IzvorniID int NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelStanice_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelStanice_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelStanice_Naziv CHECK(LEN(Naziv)>0),
 CONSTRAINT CK_ZelStanice_Izvor CHECK(Izvor IN(N''REGISTAR'',N''STANICE'',N''MREZA'',N''RUCNO'')),
 CONSTRAINT CK_ZelStanice_Koordinate CHECK((Latitude IS NULL AND Longitude IS NULL) OR (Latitude BETWEEN -90 AND 90 AND Longitude BETWEEN -180 AND 180)),
 CONSTRAINT CK_ZelStanice_Glavna CHECK(GlavnaStanicaID IS NULL OR GlavnaStanicaID<>ID));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelStanice') AND name=N'IX_ZelStanice_UIC')
 EXEC(N'CREATE INDEX IX_ZelStanice_UIC ON dbo.ZelStanice(UIC) WHERE UIC IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelStanice') AND name=N'IX_ZelStanice_Naziv')
 EXEC(N'CREATE INDEX IX_ZelStanice_Naziv ON dbo.ZelStanice(Naziv);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelStanice') AND name=N'UX_ZelStanice_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelStanice_IzvorniID ON dbo.ZelStanice(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 IF OBJECT_ID(N'dbo.ZelMrezaVeze',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelMrezaVeze(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelMrezaVeze PRIMARY KEY,
 StanicaAID int NOT NULL CONSTRAINT FK_ZelMrezaVeze_StanicaA REFERENCES dbo.ZelStanice(ID),
 StanicaBID int NOT NULL CONSTRAINT FK_ZelMrezaVeze_StanicaB REFERENCES dbo.ZelStanice(ID),
 DuzinaKm decimal(9,3) NOT NULL,
 KmIzvor nvarchar(20) NULL,
 KmKomercijalno decimal(8,2) NULL,
 KmKomIzvor nvarchar(20) NULL,
 Elektrificirana bit NULL,
 Dvokolosecna bit NULL,
 Klasa nvarchar(10) NULL,
 OsovinskoT decimal(4,1) NULL,
 Vmax int NULL,
 MerodavniUspon decimal(6,2) NULL,
 MerodavniPad decimal(6,2) NULL,
 KiM bit NOT NULL CONSTRAINT DF_ZelMrezaVeze_KiM DEFAULT 0,
 GeomWKT nvarchar(max) NULL,
 GeomIzvor nvarchar(20) NULL,
 Izvor nvarchar(20) NOT NULL CONSTRAINT DF_ZelMrezaVeze_Izvor DEFAULT N''RUCNO'',
 IzvorniID int NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelMrezaVeze_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelMrezaVeze_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelMrezaVeze_Par UNIQUE(StanicaAID,StanicaBID),
 CONSTRAINT CK_ZelMrezaVeze_Razlicite CHECK(StanicaAID<>StanicaBID),
 CONSTRAINT CK_ZelMrezaVeze_Duzina CHECK(DuzinaKm>0),
 CONSTRAINT CK_ZelMrezaVeze_Vrednosti CHECK((OsovinskoT IS NULL OR OsovinskoT>0) AND (Vmax IS NULL OR Vmax>0) AND (KmKomercijalno IS NULL OR KmKomercijalno>0)),
 CONSTRAINT CK_ZelMrezaVeze_Izvor CHECK(Izvor IN(N''REGISTAR'',N''MREZA'',N''RUCNO'')));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelMrezaVeze') AND name=N'IX_ZelMrezaVeze_StanicaB')
 EXEC(N'CREATE INDEX IX_ZelMrezaVeze_StanicaB ON dbo.ZelMrezaVeze(StanicaBID);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelMrezaVeze') AND name=N'UX_ZelMrezaVeze_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelMrezaVeze_IzvorniID ON dbo.ZelMrezaVeze(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'093: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 085_Zeleznicki_Registar_Pruga.sql =====================
-- Amtegra 085: Železnički saobraćaj, faza 1B — Registar pruga (spec-faza-1AB-Operater.md, §3).
-- ZelRegistarVerzije (uvezen Registar .xlsx: NACRT / VAZECA / ARHIVA, najviše jedna važeća po državi), ZelPruge (pruge verzije: broj, oznaka
-- M1/R5/L18/MP3, kategorija M/R/L/P), ZelPrugaMesta (mesta na pruzi sa tehničkim podacima iz Registra i razlikom prema prethodnoj verziji)
-- i ZelMrezaVeze.PrugaID (veza mreže pripada pruzi). Stanice i veze su iz 093 (zajednička mreža) i ovde se samo proširuju.
-- Izvršiti posle 093 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelStanice',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelMrezaVeze',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 093_Zeleznicka_Mreza.sql.',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelRegistarVerzije',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelRegistarVerzije(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelRegistarVerzije PRIMARY KEY,
 Naziv nvarchar(100) NOT NULL,
 OriginalniNaziv nvarchar(260) NULL,
 Sha256 char(64) NULL,
 Sadrzaj varbinary(max) NULL,
 Status nvarchar(10) NOT NULL,
 Drzava char(3) NULL CONSTRAINT FK_ZelRegistarVerzije_Drzava REFERENCES dbo.Drzave(DrSifra),
 BrojRedova int NOT NULL CONSTRAINT DF_ZelRegistarVerzije_BrojRedova DEFAULT 0,
 BrojPruga int NOT NULL CONSTRAINT DF_ZelRegistarVerzije_BrojPruga DEFAULT 0,
 BrojMesta int NOT NULL CONSTRAINT DF_ZelRegistarVerzije_BrojMesta DEFAULT 0,
 Napomena nvarchar(500) NULL,
 PotvrdioID nvarchar(50) NULL,
 Potvrdjeno datetime2 NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelRegistarVerzije_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelRegistarVerzije_Naziv CHECK(LEN(Naziv)>0),
 CONSTRAINT CK_ZelRegistarVerzije_Status CHECK(Status IN(N''NACRT'',N''VAZECA'',N''ARHIVA'')),
 CONSTRAINT CK_ZelRegistarVerzije_Brojevi CHECK(BrojRedova>=0 AND BrojPruga>=0 AND BrojMesta>=0),
 CONSTRAINT CK_ZelRegistarVerzije_Potvrda CHECK(Status=N''NACRT'' OR (PotvrdioID IS NOT NULL AND Potvrdjeno IS NOT NULL)));');
 -- Najviše jedna važeća verzija po državi (stara prelazi u ARHIVA u istoj transakciji).
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelRegistarVerzije') AND name=N'UX_ZelRegistarVerzije_Vazeca')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelRegistarVerzije_Vazeca ON dbo.ZelRegistarVerzije(Drzava) WHERE Status=N''VAZECA'';');
 IF OBJECT_ID(N'dbo.ZelPruge',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelPruge(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelPruge PRIMARY KEY,
 RegistarVerzijaID int NOT NULL CONSTRAINT FK_ZelPruge_Verzija REFERENCES dbo.ZelRegistarVerzije(ID),
 RedniBroj int NOT NULL,
 Oznaka nvarchar(6) NULL,
 IdentBroj nvarchar(10) NULL,
 Naziv nvarchar(300) NOT NULL,
 NazivCir nvarchar(300) NULL,
 Kategorija char(1) NULL,
 Elektrificirana bit NULL,
 KiM bit NOT NULL CONSTRAINT DF_ZelPruge_KiM DEFAULT 0,
 IzvorniID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelPruge_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelPruge_Broj UNIQUE(RegistarVerzijaID,RedniBroj),
 CONSTRAINT CK_ZelPruge_Naziv CHECK(LEN(Naziv)>0),
 CONSTRAINT CK_ZelPruge_Kategorija CHECK(Kategorija IS NULL OR Kategorija IN(''M'',''R'',''L'',''P'')));');
 IF OBJECT_ID(N'dbo.ZelPrugaMesta',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelPrugaMesta(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelPrugaMesta PRIMARY KEY,
 PrugaID int NOT NULL CONSTRAINT FK_ZelPrugaMesta_Pruga REFERENCES dbo.ZelPruge(ID),
 RB int NOT NULL,
 StanicaID int NULL CONSTRAINT FK_ZelPrugaMesta_Stanica REFERENCES dbo.ZelStanice(ID),
 NazivOriginal nvarchar(150) NOT NULL,
 Naziv nvarchar(150) NOT NULL,
 UIC nvarchar(10) NULL,
 VrstaMesta nvarchar(40) NULL,
 VrstaKod int NULL,
 StacionazaKM decimal(10,3) NULL,
 StacionazaKomKM decimal(10,3) NULL,
 RastojanjeDoSledecegM int NULL,
 Kolosecnost tinyint NULL,
 Klasa nvarchar(10) NULL,
 Kategorija nvarchar(10) NULL,
 VmaxDesni int NULL,
 VmaxLevi int NULL,
 MaxDuzinaVozaAB int NULL,
 MaxDuzinaVozaBA int NULL,
 KoloseciAB nvarchar(30) NULL,
 KoloseciBA nvarchar(30) NULL,
 NacinRegulisanja nvarchar(50) NULL,
 NacinOsiguranja nvarchar(50) NULL,
 Vaga nvarchar(20) NULL,
 Rampa nvarchar(20) NULL,
 Posednutost nvarchar(10) NULL,
 OtvorenoZa nvarchar(10) NULL,
 MinPoluprecnikM int NULL,
 NagibStanice decimal(8,2) NULL,
 MerodavniUspon decimal(8,2) NULL,
 MerodavniPad decimal(8,2) NULL,
 MerodavniOtporUspon decimal(8,2) NULL,
 MerodavniOtporPad decimal(8,2) NULL,
 OsovinskoOpterecenjeT decimal(4,1) NULL,
 TovarniProfil nvarchar(20) NULL,
 NadmorskaVisina decimal(7,2) NULL,
 Granicna bit NOT NULL CONSTRAINT DF_ZelPrugaMesta_Granicna DEFAULT 0,
 KiM bit NOT NULL CONSTRAINT DF_ZelPrugaMesta_KiM DEFAULT 0,
 Inostranstvo bit NOT NULL CONSTRAINT DF_ZelPrugaMesta_Inostranstvo DEFAULT 0,
 JeOznaka bit NOT NULL CONSTRAINT DF_ZelPrugaMesta_JeOznaka DEFAULT 0,
 Aktivno bit NOT NULL CONSTRAINT DF_ZelPrugaMesta_Aktivno DEFAULT 1,
 Promena nvarchar(20) NULL,
 OpisPromene nvarchar(400) NULL,
 PovezanoPo nvarchar(10) NULL,
 RegKljuc nvarchar(80) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelPrugaMesta_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelPrugaMesta_RB UNIQUE(PrugaID,RB),
 CONSTRAINT CK_ZelPrugaMesta_RB CHECK(RB>0),
 CONSTRAINT CK_ZelPrugaMesta_Promena CHECK(Promena IS NULL OR Promena IN(N''NOVO'',N''IZMENJENO'')),
 CONSTRAINT CK_ZelPrugaMesta_PovezanoPo CHECK(PovezanoPo IS NULL OR PovezanoPo IN(N''REGISTAR'',N''NAZIV'',N''UIC'',N''NOVO'',N''RUCNO'')));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelPrugaMesta') AND name=N'IX_ZelPrugaMesta_Stanica')
 EXEC(N'CREATE INDEX IX_ZelPrugaMesta_Stanica ON dbo.ZelPrugaMesta(StanicaID) WHERE StanicaID IS NOT NULL;');
 -- Veza mreže pripada pruzi (spec §3.1); postojeće veze ostaju bez pruge dok ih uvoz Registra ne poveže.
 IF COL_LENGTH(N'dbo.ZelMrezaVeze',N'PrugaID') IS NULL
  EXEC(N'ALTER TABLE dbo.ZelMrezaVeze ADD PrugaID int NULL CONSTRAINT FK_ZelMrezaVeze_Pruga REFERENCES dbo.ZelPruge(ID);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelMrezaVeze') AND name=N'IX_ZelMrezaVeze_Pruga')
 EXEC(N'CREATE INDEX IX_ZelMrezaVeze_Pruga ON dbo.ZelMrezaVeze(PrugaID) WHERE PrugaID IS NOT NULL;');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'085: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 086_Zeleznicki_Lokomotive.sql =====================
-- Amtegra 086: Železnički saobraćaj, faza 1B — lokomotive i serije (spec-faza-1AB-Operater.md, §4).
-- ZelSerijeLokomotiva (serija: vuča D/E, masa, masa po osovini, snaga, Vmax, dužina), ZelLokomotive (1:1 sa ServisSredstva: broj, naziv i aktivnost
-- su na sredstvu; serija, vlasništvo SOPSTVENA/ZAKUP, zakupodavac iz Partnera, matična stanica, masa ako odstupa od serije, GPS) i
-- ZelLokomotivaZauzetost (NAMENSKA / PROJEKAT / OSTALO, period Od–Do; preklapanje odbija servis). Servis lokomotive se vidi iz radnih naloga Servisa.
-- Procedura početnih podataka se ponovo pravi: pored šifarnika iz 084 dodaje vrstu sredstva „Lokomotiva“ (brojila KM i MH), ako ne postoji.
-- Izvršiti posle 084 i 085 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelRazlozi',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelPruge',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 084 i 085 (i Servis 025–032).',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelSerijeLokomotiva',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelSerijeLokomotiva(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelSerijeLokomotiva PRIMARY KEY,
 Oznaka nvarchar(20) NOT NULL,
 Opis nvarchar(100) NULL,
 VrstaVuce char(1) NULL,
 MasaT decimal(10,2) NULL,
 MasaPoOsovini decimal(5,2) NULL,
 SnagaKW decimal(10,2) NULL,
 VmaxKmh int NULL,
 DuzinaM decimal(6,2) NULL,
 IzvorniID int NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelSerijeLokomotiva_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelSerijeLokomotiva_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelSerijeLokomotiva_Oznaka UNIQUE(Oznaka),
 CONSTRAINT CK_ZelSerijeLokomotiva_Oznaka CHECK(LEN(Oznaka)>0),
 CONSTRAINT CK_ZelSerijeLokomotiva_Vuca CHECK(VrstaVuce IS NULL OR VrstaVuce IN(''D'',''E'')),
 CONSTRAINT CK_ZelSerijeLokomotiva_Vrednosti CHECK(ISNULL(MasaT,0)>=0 AND ISNULL(MasaPoOsovini,0)>=0 AND ISNULL(SnagaKW,0)>=0 AND ISNULL(VmaxKmh,0)>=0 AND ISNULL(DuzinaM,0)>=0));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelSerijeLokomotiva') AND name=N'UX_ZelSerijeLokomotiva_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelSerijeLokomotiva_IzvorniID ON dbo.ZelSerijeLokomotiva(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 IF OBJECT_ID(N'dbo.ZelLokomotive',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelLokomotive(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelLokomotive PRIMARY KEY,
 ServisSredstvoID int NULL,
 SerijaID int NULL CONSTRAINT FK_ZelLokomotive_Serija REFERENCES dbo.ZelSerijeLokomotiva(ID),
 Vlasnistvo nvarchar(10) NOT NULL CONSTRAINT DF_ZelLokomotive_Vlasnistvo DEFAULT N''SOPSTVENA'',
 ZakupodavacID int NULL CONSTRAINT FK_ZelLokomotive_Zakupodavac REFERENCES dbo.Partnerji(PaSifra),
 MaticnaStanicaID int NULL CONSTRAINT FK_ZelLokomotive_MaticnaStanica REFERENCES dbo.ZelStanice(ID),
 MasaT decimal(10,2) NULL,
 ImaGPS bit NOT NULL CONSTRAINT DF_ZelLokomotive_ImaGPS DEFAULT 0,
 IzvorniID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelLokomotive_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelLokomotive_Vlasnistvo CHECK(Vlasnistvo IN(N''SOPSTVENA'',N''ZAKUP'')),
 CONSTRAINT CK_ZelLokomotive_Zakupodavac CHECK(Vlasnistvo=N''ZAKUP'' OR ZakupodavacID IS NULL),
 CONSTRAINT CK_ZelLokomotive_Masa CHECK(MasaT IS NULL OR MasaT>0));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelLokomotive') AND name=N'UX_ZelLokomotive_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelLokomotive_IzvorniID ON dbo.ZelLokomotive(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 IF OBJECT_ID(N'dbo.ZelLokomotivaZauzetost',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelLokomotivaZauzetost(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelLokomotivaZauzetost PRIMARY KEY,
 LokomotivaID int NOT NULL CONSTRAINT FK_ZelLokomotivaZauzetost_Lokomotiva REFERENCES dbo.ZelLokomotive(ID),
 Vrsta nvarchar(10) NOT NULL,
 Od datetime2 NOT NULL,
 Do datetime2 NOT NULL,
 Projekat nvarchar(100) NULL,
 Napomena nvarchar(300) NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelLokomotivaZauzetost_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelLokomotivaZauzetost_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelLokomotivaZauzetost_Vrsta CHECK(Vrsta IN(N''NAMENSKA'',N''PROJEKAT'',N''OSTALO'')),
 CONSTRAINT CK_ZelLokomotivaZauzetost_Period CHECK(Do>Od));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelLokomotivaZauzetost') AND name=N'IX_ZelLokomotivaZauzetost_Lokomotiva')
 EXEC(N'CREATE INDEX IX_ZelLokomotivaZauzetost_Lokomotiva ON dbo.ZelLokomotivaZauzetost(LokomotivaID,Od);');
 -- Početni podaci modula (084 + 086). Poziva ih i „Podesi firmu" (InitialDataSeeder, posle NHM šifri).
 IF OBJECT_ID(N'dbo.Zel_PocetniPodaci',N'P') IS NOT NULL EXEC(N'DROP PROCEDURE dbo.Zel_PocetniPodaci;');
 EXEC(N'CREATE PROCEDURE dbo.Zel_PocetniPodaci @seed nvarchar(50)
AS
BEGIN
 -- Početni podaci Železničkog saobraćaja (084, 086): šifarnici samo u prazne tabele, vrsta sredstva Lokomotiva samo ako ne postoji. Transakciju otvara pozivalac.
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF @seed IS NULL OR LEN(@seed)=0
 BEGIN
  RAISERROR(N''086: autor početnih podataka (korisnik) ne postoji.'',16,1);
  RETURN;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelStatusiVozova)
  INSERT dbo.ZelStatusiVozova(Naziv,Redosled,isActive,CreatedBy) SELECT v.Naziv,v.Redosled,1,@seed FROM (
   SELECT N''Najava'' AS Naziv,1 AS Redosled
   UNION ALL SELECT N''Najava prevoznika'',2
   UNION ALL SELECT N''Prijem u toku'',3
   UNION ALL SELECT N''Nije pokrenuto – u Srbiji'',4
   UNION ALL SELECT N''U putu'',5
   UNION ALL SELECT N''Predaja u toku'',6
   UNION ALL SELECT N''Predato'',7
   UNION ALL SELECT N''Otkazano'',8
   UNION ALL SELECT N''Čeka povratak'',9) v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelTipoviPrevoza)
  INSERT dbo.ZelTipoviPrevoza(Naziv,isActive,CreatedBy) SELECT v.Naziv,1,@seed FROM (
   SELECT N''Nije definisan'' AS Naziv
   UNION ALL SELECT N''Unutrašnji prazan''
   UNION ALL SELECT N''Unutrašnji pun''
   UNION ALL SELECT N''Uvoz/izvoz/tranzit prazno''
   UNION ALL SELECT N''Uvoz/tranzit tovareno''
   UNION ALL SELECT N''Izvoz tovareno'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelRazlozi)
  INSERT dbo.ZelRazlozi(Naziv,Tip,isActive,CreatedBy) SELECT v.Naziv,v.Tip,1,@seed FROM (
   SELECT N''Nema'' AS Naziv,CAST(NULL AS nvarchar(10)) AS Tip
   UNION ALL SELECT N''Čeka na otpremu'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na ulaznom, prostornom ili zaštitnom signalu'',N''PRIMARNI''
   UNION ALL SELECT N''Dispečersko naređenje'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje nastalo krivicom zaposlenog kod upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Ulaz/izlaz u skretanje'',N''PRIMARNI''
   UNION ALL SELECT N''Saobraćaj nepravilnim kolosekom'',N''PRIMARNI''
   UNION ALL SELECT N''Smanjenje brzine na zahtev upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Uručivanje naloga mašinovođi'',N''PRIMARNI''
   UNION ALL SELECT N''Neplaniran zatvor pruge od strane upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar putnog prelaza'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar na kontaktnoj mreži'',N''PRIMARNI''
   UNION ALL SELECT N''Produženo bavljenje pružnih vozila'',N''PRIMARNI''
   UNION ALL SELECT N''Kašnjenje uzrokovano laganom vožnjom'',N''PRIMARNI''
   UNION ALL SELECT N''Lom šine'',N''PRIMARNI''
   UNION ALL SELECT N''Deformacija koloseka'',N''PRIMARNI''
   UNION ALL SELECT N''Tehnička neispravnost skretnica'',N''PRIMARNI''
   UNION ALL SELECT N''Sudar, nalet, iskliznuće, izbegnut sudar pružnih vozila'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar signalno-sigurnosnih i telekomunikacionih uređaja'',N''PRIMARNI''
   UNION ALL SELECT N''Produženje predviđenog zatvora (više od 30 min.)'',N''PRIMARNI''
   UNION ALL SELECT N''Povećana frekvencija putnika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na osoblje železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na lokomotivu ili motornu garnituru'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje nastalo krivicom zaposlenog železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čišćenje kola ili garniture na zahtev železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Proba kočnica'',N''PRIMARNI''
   UNION ALL SELECT N''Neispravnost kola, vučnog vozila ili garniture'',N''PRIMARNI''
   UNION ALL SELECT N''Popravka na kolima bez otkačivanja'',N''PRIMARNI''
   UNION ALL SELECT N''Smanjena brzina voza zbog kvara na kolima/garnituri/vučnom vozilu'',N''PRIMARNI''
   UNION ALL SELECT N''Promena sastava na zahtev železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Intervencija pripadnika MUP-a'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na manevarsku lokomotivu'',N''PRIMARNI''
   UNION ALL SELECT N''Smena osoblja železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka zbog sastavljanja voza'',N''PRIMARNI''
   UNION ALL SELECT N''Vaganje'',N''PRIMARNI''
   UNION ALL SELECT N''Prevoz naročite pošiljke'',N''PRIMARNI''
   UNION ALL SELECT N''Zaustavljanje radi hlađenja kočionih papuča'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje prouzrokovano obrtom garniture/vučnog vozila istog sastava'',N''PRIMARNI''
   UNION ALL SELECT N''Nesreća ili nezgoda na industrijskom koloseku korisnika prevoza'',N''PRIMARNI''
   UNION ALL SELECT N''Prekid vazdušnog voda kočionog sistema'',N''PRIMARNI''
   UNION ALL SELECT N''Prolazak voza pored signala koji daje signal da je dalja vožnja zabranjena'',N''PRIMARNI''
   UNION ALL SELECT N''Nedopušten prolazak voza kroz službeno mesto gde je imao zaustavljanje'',N''PRIMARNI''
   UNION ALL SELECT N''Državne potrebe'',N''PRIMARNI''
   UNION ALL SELECT N''Voz primljen sa kašnjenjem od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Odbijen prijem voza od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na vozopratno osoblje druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Izbacivanje neispravnih kola druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Izbacivanje pogrešno upućenih kola druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje zaposlenog druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Voz neispravno sastavljen od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Elementarne nepogode (klizišta, poplava, bujica, snežni nanosi, lavine, požar, magla...)'',N''PRIMARNI''
   UNION ALL SELECT N''Ispadanje iz voza'',N''PRIMARNI''
   UNION ALL SELECT N''Uskakanje ili iskakanje iz voza'',N''PRIMARNI''
   UNION ALL SELECT N''Zadržavanje voza od strane pripadnika MUP-a'',N''PRIMARNI''
   UNION ALL SELECT N''Zadržavanje voza od strane carinsko-inspekcijskih organa'',N''PRIMARNI''
   UNION ALL SELECT N''Zloupotreba pomoćne kočnice'',N''PRIMARNI''
   UNION ALL SELECT N''Intervencija hitne pomoći'',N''PRIMARNI''
   UNION ALL SELECT N''Lom uređaja na putnom prelazu'',N''PRIMARNI''
   UNION ALL SELECT N''Kamenovanje voza'',N''PRIMARNI''
   UNION ALL SELECT N''Otuđenje opreme ili uređaja u vlasništvu infrastrukture'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na ukrštanje'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka zbog preticanja'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na odjavu'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka vezu sa vozom koji je u zakašnjenju'',N''SEKUNDARNI''
   UNION ALL SELECT N''Produženo zadržavanje u stanici zbog čekanja na redovni prolazak'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na lokomotivu ili garnituru iz obrta'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na osoblje železničkog prevoznika iz obrta'',N''SEKUNDARNI''
   UNION ALL SELECT N''Zakašnjenje prouzrokovano kvarom vučnog vozila drugog voza'',N''SEKUNDARNI''
   UNION ALL SELECT N''Veza voza (putnika ili bruta) od druge železničke uprave'',N''SEKUNDARNI''
   UNION ALL SELECT N''Zloupotreba pomoćnih kočnica na drugom vozu'',N''SEKUNDARNI''
   UNION ALL SELECT N''Najavljeni štrajk IŽS ili prevoznika'',N''SEKUNDARNI''
   UNION ALL SELECT N''Nesreća ili nezgoda drugog voza'',N''SEKUNDARNI''
   UNION ALL SELECT N''Defekt mašine'',N''SOPSTVENI'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelSerijeVagona)
  INSERT dbo.ZelSerijeVagona(Serija,isActive,CreatedBy) SELECT v.Serija,1,@seed FROM (
   SELECT N''Ea'' AS Serija
   UNION ALL SELECT N''Eas''
   UNION ALL SELECT N''Fa''
   UNION ALL SELECT N''Ga''
   UNION ALL SELECT N''Ha''
   UNION ALL SELECT N''Kg''
   UNION ALL SELECT N''La''
   UNION ALL SELECT N''Rg''
   UNION ALL SELECT N''Ri''
   UNION ALL SELECT N''Sg''
   UNION ALL SELECT N''Ta''
   UNION ALL SELECT N''Ua''
   UNION ALL SELECT N''Za''
   UNION ALL SELECT N''Lok'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelTipoviTelegrama)
  INSERT dbo.ZelTipoviTelegrama(Naziv,isActive,CreatedBy) VALUES(N''Zatvori na trasi'',1,@seed);
END;');
 DECLARE @seed nvarchar(50);
 SET @seed=N'sistem';
 IF @seed IS NULL PRINT N'086: baza još nema korisnika; vrsta sredstva „Lokomotiva" biće upisana kroz „Podesi firmu" pri prvom pokretanju.';
 ELSE EXEC dbo.Zel_PocetniPodaci @seed;
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'086: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 099_Zeleznicki_Trase.sql =====================
-- Amtegra 099: Železnički saobraćaj, faza 1C — trase (spec-faza-1C-Operater.md, §2).
-- ZelTraseVerzije (uvezen red vožnje: VAZECA / ARHIVA, najviše jedna važeća po godini), ZelTrase (trasa: broj voza, početna i krajnja stanica,
-- vremena, masa, dužina, kočenje, cena bez valute, stanje prema važećoj verziji, ad hoc zahtev, izračunata ruta) i ZelTrasaStanice (stanice rute trase).
-- Izvršiti posle 085 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelPruge',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelStanice',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 085_Zeleznicki_Registar_Pruga.sql.',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelTraseVerzije',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTraseVerzije(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTraseVerzije PRIMARY KEY,
 Naziv nvarchar(200) NOT NULL,
 OriginalniNaziv nvarchar(260) NULL,
 Sha256 char(64) NULL,
 Sadrzaj varbinary(max) NULL,
 Godina int NOT NULL,
 VaziOd date NOT NULL,
 VaziDo date NOT NULL,
 Status nvarchar(10) NOT NULL,
 Izvor nvarchar(10) NOT NULL CONSTRAINT DF_ZelTraseVerzije_Izvor DEFAULT N''EXCEL'',
 PrethodnaVerzijaID int NULL CONSTRAINT FK_ZelTraseVerzije_Prethodna REFERENCES dbo.ZelTraseVerzije(ID),
 BrojTrasa int NOT NULL CONSTRAINT DF_ZelTraseVerzije_BrojTrasa DEFAULT 0,
 Napomena nvarchar(500) NULL,
 PotvrdioID nvarchar(50) NULL,
 Potvrdjeno datetime2 NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTraseVerzije_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelTraseVerzije_Naziv CHECK(LEN(Naziv)>0),
 CONSTRAINT CK_ZelTraseVerzije_Godina CHECK(Godina BETWEEN 2000 AND 2100),
 CONSTRAINT CK_ZelTraseVerzije_Period CHECK(VaziDo>=VaziOd),
 CONSTRAINT CK_ZelTraseVerzije_Status CHECK(Status IN(N''VAZECA'',N''ARHIVA'')),
 CONSTRAINT CK_ZelTraseVerzije_Izvor CHECK(Izvor IN(N''EXCEL'',N''UVOZ'')),
 CONSTRAINT CK_ZelTraseVerzije_Brojevi CHECK(BrojTrasa>=0));');
 -- Najviše jedna važeća verzija po godini (stara prelazi u ARHIVA u istoj transakciji).
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTraseVerzije') AND name=N'UX_ZelTraseVerzije_Vazeca')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelTraseVerzije_Vazeca ON dbo.ZelTraseVerzije(Godina) WHERE Status=N''VAZECA'';');
 IF OBJECT_ID(N'dbo.ZelTrase',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrase(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrase PRIMARY KEY,
 VerzijaID int NULL CONSTRAINT FK_ZelTrase_Verzija REFERENCES dbo.ZelTraseVerzije(ID),
 BrojVoza nvarchar(20) NOT NULL,
 PocetnaStanicaID int NULL CONSTRAINT FK_ZelTrase_Pocetna REFERENCES dbo.ZelStanice(ID),
 KrajnjaStanicaID int NULL CONSTRAINT FK_ZelTrase_Krajnja REFERENCES dbo.ZelStanice(ID),
 PocetnaNaziv nvarchar(100) NOT NULL,
 KrajnjaNaziv nvarchar(100) NOT NULL,
 Relacija nvarchar(300) NULL,
 Rang nvarchar(10) NULL,
 VremePolaska time(0) NULL,
 VremeDolaska time(0) NULL,
 DanPlus tinyint NOT NULL CONSTRAINT DF_ZelTrase_DanPlus DEFAULT 0,
 TrajanjeMin int NULL,
 DaniSaobracaja nvarchar(50) NULL,
 MaxMasaT decimal(10,2) NULL,
 MaxDuzinaM decimal(10,2) NULL,
 ProcenatKocenja decimal(6,2) NULL,
 Cena decimal(18,4) NULL,
 Lokomotive nvarchar(50) NULL,
 Napomena nvarchar(1000) NULL,
 AdHoc bit NOT NULL CONSTRAINT DF_ZelTrase_AdHoc DEFAULT 0,
 AdHocVaziOd date NULL,
 AdHocVaziDo date NULL,
 AdHocStatus nvarchar(10) NULL,
 Stanje nvarchar(12) NULL,
 OpisPromene nvarchar(400) NULL,
 Greska nvarchar(400) NULL,
 RastojanjeKm decimal(10,2) NULL,
 KmMagistralno decimal(10,2) NULL,
 KmRegionalno decimal(10,2) NULL,
 KmLokalno decimal(10,2) NULL,
 KmManipulativno decimal(10,2) NULL,
 KmDizel decimal(10,2) NULL,
 KmElektro decimal(10,2) NULL,
 NajmanjiVmax int NULL,
 NajveciUspon decimal(6,2) NULL,
 RutaIzracunata datetime2 NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelTrase_isActive DEFAULT 1,
 IzvorniID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrase_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelTrase_BrojVoza CHECK(LEN(BrojVoza)>0),
 CONSTRAINT CK_ZelTrase_Verzija CHECK(AdHoc=1 OR VerzijaID IS NOT NULL),
 CONSTRAINT CK_ZelTrase_DanPlus CHECK(DanPlus BETWEEN 0 AND 7),
 CONSTRAINT CK_ZelTrase_AdHocStatus CHECK((AdHoc=0 AND AdHocStatus IS NULL) OR (AdHoc=1 AND AdHocStatus IN(N''ZAHTEV'',N''ODOBRENA'',N''ODBIJENA''))),
 CONSTRAINT CK_ZelTrase_AdHocPeriod CHECK(AdHocVaziOd IS NULL OR AdHocVaziDo IS NULL OR AdHocVaziDo>=AdHocVaziOd),
 CONSTRAINT CK_ZelTrase_Stanje CHECK(Stanje IS NULL OR Stanje IN(N''NOVA'',N''IZMENJENA'',N''ISTA'',N''GRESKA'',N''ISPRAVLJENA'')),
 CONSTRAINT CK_ZelTrase_Vrednosti CHECK(ISNULL(MaxMasaT,0)>=0 AND ISNULL(MaxDuzinaM,0)>=0 AND ISNULL(ProcenatKocenja,0)>=0 AND ISNULL(Cena,0)>=0 AND ISNULL(TrajanjeMin,0)>=0));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrase') AND name=N'IX_ZelTrase_Verzija')
 EXEC(N'CREATE INDEX IX_ZelTrase_Verzija ON dbo.ZelTrase(VerzijaID) WHERE VerzijaID IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrase') AND name=N'UX_ZelTrase_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelTrase_IzvorniID ON dbo.ZelTrase(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 IF OBJECT_ID(N'dbo.ZelTrasaStanice',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrasaStanice(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrasaStanice PRIMARY KEY,
 TrasaID int NOT NULL CONSTRAINT FK_ZelTrasaStanice_Trasa REFERENCES dbo.ZelTrase(ID),
 RB int NOT NULL,
 StanicaID int NOT NULL CONSTRAINT FK_ZelTrasaStanice_Stanica REFERENCES dbo.ZelStanice(ID),
 PrugaID int NULL CONSTRAINT FK_ZelTrasaStanice_Pruga REFERENCES dbo.ZelPruge(ID),
 Km decimal(10,3) NOT NULL CONSTRAINT DF_ZelTrasaStanice_Km DEFAULT 0,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrasaStanice_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTrasaStanice_RB UNIQUE(TrasaID,RB),
 CONSTRAINT CK_ZelTrasaStanice_RB CHECK(RB>0),
 CONSTRAINT CK_ZelTrasaStanice_Km CHECK(Km>=0));');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'099: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 100_Zeleznicki_Telegrami.sql =====================
-- Amtegra 100: Železnički saobraćaj, faza 1C — telegrami (zatvori i upozorenja na pruzi; spec-faza-1C-Operater.md, §3).
-- ZelTelegrami (broj, datum, tip, vrsta ZATVOR / UPOZORENJE, oznaka pruge M1/R5…, od–do stanice, kolosek, važenje sa dnevnim prozorom, neprekidno,
-- naročita pošiljka, napomena) i ZelTelegramiPrilozi (PDF telegrama u folderu firme). Telegram pokazuje na oznaku pruge, ne na prugu verzije Registra (C-04).
-- Izvršiti posle 099 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelTipoviTelegrama',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelTrase',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 084_Zeleznicki_Sifarnici.sql i 099_Zeleznicki_Trase.sql.',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelTelegrami',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTelegrami(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTelegrami PRIMARY KEY,
 Broj nvarchar(30) NOT NULL,
 Datum date NULL,
 TipID int NULL CONSTRAINT FK_ZelTelegrami_Tip REFERENCES dbo.ZelTipoviTelegrama(ID),
 Vrsta nvarchar(10) NOT NULL,
 PrugaOznaka nvarchar(6) NULL,
 OdStaniceID int NULL CONSTRAINT FK_ZelTelegrami_Od REFERENCES dbo.ZelStanice(ID),
 DoStaniceID int NULL CONSTRAINT FK_ZelTelegrami_Do REFERENCES dbo.ZelStanice(ID),
 Kolosek nvarchar(50) NULL,
 VaziOd datetime2 NOT NULL,
 VaziDo datetime2 NULL,
 TrajeOd time(0) NULL,
 TrajeDo time(0) NULL,
 Neprekidno bit NOT NULL CONSTRAINT DF_ZelTelegrami_Neprekidno DEFAULT 0,
 NarocitaPosiljka bit NOT NULL CONSTRAINT DF_ZelTelegrami_NarocitaPosiljka DEFAULT 0,
 Napomena nvarchar(500) NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelTelegrami_isActive DEFAULT 1,
 IzvorniID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTelegrami_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelTelegrami_Broj CHECK(LEN(Broj)>0),
 CONSTRAINT CK_ZelTelegrami_Vrsta CHECK(Vrsta IN(N''ZATVOR'',N''UPOZORENJE'')),
 CONSTRAINT CK_ZelTelegrami_Period CHECK(VaziDo IS NULL OR VaziDo>VaziOd),
 CONSTRAINT CK_ZelTelegrami_Prozor CHECK((TrajeOd IS NULL AND TrajeDo IS NULL) OR (TrajeOd IS NOT NULL AND TrajeDo IS NOT NULL)),
 CONSTRAINT CK_ZelTelegrami_Mesto CHECK(PrugaOznaka IS NOT NULL OR OdStaniceID IS NOT NULL));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTelegrami') AND name=N'IX_ZelTelegrami_Vazenje')
 EXEC(N'CREATE INDEX IX_ZelTelegrami_Vazenje ON dbo.ZelTelegrami(VaziOd,VaziDo) WHERE isActive=1;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTelegrami') AND name=N'UX_ZelTelegrami_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelTelegrami_IzvorniID ON dbo.ZelTelegrami(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 IF OBJECT_ID(N'dbo.ZelTelegramiPrilozi',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTelegramiPrilozi(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTelegramiPrilozi PRIMARY KEY,
 TelegramID int NOT NULL CONSTRAINT FK_ZelTelegramiPrilozi_Telegram REFERENCES dbo.ZelTelegrami(ID),
 FajlPutanja nvarchar(400) NOT NULL,
 Naziv nvarchar(200) NOT NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTelegramiPrilozi_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelTelegramiPrilozi_Naziv CHECK(LEN(Naziv)>0));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTelegramiPrilozi') AND name=N'IX_ZelTelegramiPrilozi_Telegram')
 EXEC(N'CREATE INDEX IX_ZelTelegramiPrilozi_Telegram ON dbo.ZelTelegramiPrilozi(TelegramID);');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'100: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 101_Zeleznicki_Train.sql =====================
-- Amtegra 101: Železnički saobraćaj, faza 1D — Train (stari JOBS; spec-faza-1D-Operater.md, §2).
-- ZelTrain (posao: partneri, tip, status, stanice 1/2/3, otpravna i uputna, ETD), ZelTrainPravci (jedan ili dva pravca sa robom i zbirovima)
-- i ZelTrainLog (poslovna istorija izmena, samo dodavanje). Dopune šifarnika: ZelSerijeVagona (brojčana serija, osovine, tara, dužina)
-- i ZelStatusiVozova (Zatvoren: Train sa tim statusom se ne vidi na spisku). Procedura početnih podataka se ponovo pravi (označava Predato i Otkazano).
-- Izvršiti posle 086 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelLokomotive',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelStanice',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelStatusiVozova',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 086_Zeleznicki_Lokomotive.sql (i 084, 093).',16,1);
 BEGIN TRANSACTION;
 -- Dopuna šifarnika Serije vagona (084 ima samo oznaku): kontrola serije u TrainList-u po ciframa 5–8 UIC broja kola.
 IF COL_LENGTH(N'dbo.ZelSerijeVagona',N'BrojcanaSerija') IS NULL ALTER TABLE dbo.ZelSerijeVagona ADD BrojcanaSerija char(4) NULL;
 IF COL_LENGTH(N'dbo.ZelSerijeVagona',N'BrojOsovina') IS NULL ALTER TABLE dbo.ZelSerijeVagona ADD BrojOsovina tinyint NULL;
 IF COL_LENGTH(N'dbo.ZelSerijeVagona',N'TaraKg') IS NULL ALTER TABLE dbo.ZelSerijeVagona ADD TaraKg decimal(18,4) NULL;
 IF COL_LENGTH(N'dbo.ZelSerijeVagona',N'DuzinaM') IS NULL ALTER TABLE dbo.ZelSerijeVagona ADD DuzinaM decimal(10,2) NULL;
 IF OBJECT_ID(N'dbo.CK_ZelSerijeVagona_Tehnicki',N'C') IS NULL
 EXEC(N'ALTER TABLE dbo.ZelSerijeVagona ADD CONSTRAINT CK_ZelSerijeVagona_Tehnicki CHECK((BrojcanaSerija IS NULL OR BrojcanaSerija NOT LIKE ''%[^0-9]%'') AND (BrojOsovina IS NULL OR BrojOsovina BETWEEN 2 AND 12) AND ISNULL(TaraKg,0)>=0 AND ISNULL(DuzinaM,0)>=0);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelSerijeVagona') AND name=N'UX_ZelSerijeVagona_BrojcanaSerija')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelSerijeVagona_BrojcanaSerija ON dbo.ZelSerijeVagona(BrojcanaSerija) WHERE BrojcanaSerija IS NOT NULL;');
 -- Dopuna Statusi vozova: zatvoren status (Predato, Otkazano) skriva Train sa spiska, kao stari status 7.
 IF COL_LENGTH(N'dbo.ZelStatusiVozova',N'Zatvoren') IS NULL ALTER TABLE dbo.ZelStatusiVozova ADD Zatvoren bit NOT NULL CONSTRAINT DF_ZelStatusiVozova_Zatvoren DEFAULT 0;
 IF OBJECT_ID(N'dbo.ZelTrain',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrain(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrain PRIMARY KEY,
 PlatilacID int NULL CONSTRAINT FK_ZelTrain_Platilac REFERENCES dbo.Partnerji(PaSifra),
 OrganizatorID int NULL CONSTRAINT FK_ZelTrain_Organizator REFERENCES dbo.Partnerji(PaSifra),
 PreuzimaOdID int NULL CONSTRAINT FK_ZelTrain_PreuzimaOd REFERENCES dbo.Partnerji(PaSifra),
 PredajeOperateruID int NULL CONSTRAINT FK_ZelTrain_PredajeOperateru REFERENCES dbo.Partnerji(PaSifra),
 TipPrevozaID int NULL CONSTRAINT FK_ZelTrain_TipPrevoza REFERENCES dbo.ZelTipoviPrevoza(ID),
 StatusID int NOT NULL CONSTRAINT FK_ZelTrain_Status REFERENCES dbo.ZelStatusiVozova(ID),
 OtpravnaID int NULL CONSTRAINT FK_ZelTrain_Otpravna REFERENCES dbo.ZelStanice(ID),
 UputnaID int NULL CONSTRAINT FK_ZelTrain_Uputna REFERENCES dbo.ZelStanice(ID),
 Stanica1ID int NOT NULL CONSTRAINT FK_ZelTrain_Stanica1 REFERENCES dbo.ZelStanice(ID),
 Stanica2ID int NULL CONSTRAINT FK_ZelTrain_Stanica2 REFERENCES dbo.ZelStanice(ID),
 Stanica3ID int NOT NULL CONSTRAINT FK_ZelTrain_Stanica3 REFERENCES dbo.ZelStanice(ID),
 ETD datetime2(0) NULL,
 Napomena nvarchar(1000) NULL,
 IzvorniID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrain_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelTrain_Stanice CHECK(Stanica2ID IS NOT NULL OR Stanica1ID<>Stanica3ID),
 CONSTRAINT CK_ZelTrain_Stanica2 CHECK(Stanica2ID IS NULL OR (Stanica2ID<>Stanica1ID AND Stanica2ID<>Stanica3ID)));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrain') AND name=N'UX_ZelTrain_IzvorniID')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelTrain_IzvorniID ON dbo.ZelTrain(IzvorniID) WHERE IzvorniID IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrain') AND name=N'IX_ZelTrain_ETD')
 EXEC(N'CREATE INDEX IX_ZelTrain_ETD ON dbo.ZelTrain(ETD) INCLUDE(StatusID,PlatilacID);');
 -- Pravac 1: stanica 1 → stanica 2 (ili 3); pravac 2: stanica 2 → stanica 3, samo kad postoji stanica 2. Stanice pravca računa servis.
 IF OBJECT_ID(N'dbo.ZelTrainPravci',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainPravci(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainPravci PRIMARY KEY,
 TrainID int NOT NULL CONSTRAINT FK_ZelTrainPravci_Train REFERENCES dbo.ZelTrain(ID),
 Pravac tinyint NOT NULL,
 OdStaniceID int NOT NULL CONSTRAINT FK_ZelTrainPravci_Od REFERENCES dbo.ZelStanice(ID),
 DoStaniceID int NOT NULL CONSTRAINT FK_ZelTrainPravci_Do REFERENCES dbo.ZelStanice(ID),
 NHMID int NULL CONSTRAINT FK_ZelTrainPravci_NHM REFERENCES dbo.NHM(ID),
 BrutoT decimal(18,3) NULL,
 NetoT decimal(18,3) NULL,
 TaraT decimal(18,3) NULL,
 BrojKola int NULL,
 DuzinaM decimal(18,2) NULL,
 SerijaVagonaID int NULL CONSTRAINT FK_ZelTrainPravci_Serija REFERENCES dbo.ZelSerijeVagona(ID),
 RIDBroj nvarchar(50) NULL,
 OMBroj nvarchar(50) NULL,
 IzvorZbirova nvarchar(10) NOT NULL CONSTRAINT DF_ZelTrainPravci_IzvorZbirova DEFAULT N''RUCNO'',
 TrainListID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainPravci_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTrainPravci_Pravac UNIQUE(TrainID,Pravac),
 CONSTRAINT CK_ZelTrainPravci_Pravac CHECK(Pravac IN(1,2)),
 CONSTRAINT CK_ZelTrainPravci_Stanice CHECK(OdStaniceID<>DoStaniceID),
 CONSTRAINT CK_ZelTrainPravci_IzvorZbirova CHECK(IzvorZbirova IN(N''RUCNO'',N''TRAINLIST'')),
 CONSTRAINT CK_ZelTrainPravci_Vrednosti CHECK(ISNULL(BrutoT,0)>=0 AND ISNULL(NetoT,0)>=0 AND ISNULL(TaraT,0)>=0 AND ISNULL(BrojKola,0)>=0 AND ISNULL(DuzinaM,0)>=0));');
 -- Poslovna istorija Train-a: bez FK na ZelTrain (ostaje posle brisanja), samo dodavanje (trigger).
 IF OBJECT_ID(N'dbo.ZelTrainLog',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainLog(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainLog PRIMARY KEY,
 TrainID int NOT NULL,
 Vreme datetime2 NOT NULL CONSTRAINT DF_ZelTrainLog_Vreme DEFAULT SYSDATETIME(),
 KorisnikID nvarchar(50) NOT NULL,
 Akcija nvarchar(20) NOT NULL,
 Opis nvarchar(max) NULL,
 CONSTRAINT CK_ZelTrainLog_Akcija CHECK(Akcija IN(N''NOV'',N''IZMENA'',N''BRISANJE'',N''PRENOS'',N''TRAINLIST'',N''TERETNICA'')));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrainLog') AND name=N'IX_ZelTrainLog_Train')
 EXEC(N'CREATE INDEX IX_ZelTrainLog_Train ON dbo.ZelTrainLog(TrainID,ID);');
 IF OBJECT_ID(N'dbo.TR_ZelTrainLog_SamoDodavanje',N'TR') IS NOT NULL DROP TRIGGER dbo.TR_ZelTrainLog_SamoDodavanje;
 EXEC(N'CREATE TRIGGER dbo.TR_ZelTrainLog_SamoDodavanje ON dbo.ZelTrainLog AFTER UPDATE,DELETE AS BEGIN SET NOCOUNT ON; BEGIN TRY
IF EXISTS(SELECT 1 FROM deleted) RAISERROR(N''Istorija Train-a se ne menja i ne briše.'',16,1);
END TRY BEGIN CATCH DECLARE @message nvarchar(4000); SET @message=ERROR_MESSAGE(); IF @@TRANCOUNT>0 ROLLBACK TRANSACTION; RAISERROR(N''Error: %s'',16,1,@message); END CATCH END;');
 -- Početni podaci modula (084 + 086 + 101). Poziva ih i „Podesi firmu" (InitialDataSeeder, posle NHM šifri).
 IF OBJECT_ID(N'dbo.Zel_PocetniPodaci',N'P') IS NOT NULL EXEC(N'DROP PROCEDURE dbo.Zel_PocetniPodaci;');
 EXEC(N'CREATE PROCEDURE dbo.Zel_PocetniPodaci @seed nvarchar(50)
AS
BEGIN
 -- Početni podaci Železničkog saobraćaja (084, 086, 101): šifarnici samo u prazne tabele, vrsta sredstva Lokomotiva samo ako ne postoji, zatvoreni statusi samo dok nijedan nije označen. Transakciju otvara pozivalac.
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 IF @seed IS NULL OR LEN(@seed)=0
 BEGIN
  RAISERROR(N''101: autor početnih podataka (korisnik) ne postoji.'',16,1);
  RETURN;
 END;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelStatusiVozova)
  INSERT dbo.ZelStatusiVozova(Naziv,Redosled,isActive,CreatedBy) SELECT v.Naziv,v.Redosled,1,@seed FROM (
   SELECT N''Najava'' AS Naziv,1 AS Redosled
   UNION ALL SELECT N''Najava prevoznika'',2
   UNION ALL SELECT N''Prijem u toku'',3
   UNION ALL SELECT N''Nije pokrenuto – u Srbiji'',4
   UNION ALL SELECT N''U putu'',5
   UNION ALL SELECT N''Predaja u toku'',6
   UNION ALL SELECT N''Predato'',7
   UNION ALL SELECT N''Otkazano'',8
   UNION ALL SELECT N''Čeka povratak'',9) v;
 -- 101: statusi koji zatvaraju Train (skriven sa spiska); samo dok nijedan status nije označen, da se izmena korisnika ne prepiše.
 IF COL_LENGTH(N''dbo.ZelStatusiVozova'',N''Zatvoren'') IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.ZelStatusiVozova WHERE Zatvoren=1)
  UPDATE dbo.ZelStatusiVozova SET Zatvoren=1,ModifiedBy=@seed,ModifiedAt=SYSDATETIME() WHERE Naziv IN(N''Predato'',N''Otkazano'');
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelTipoviPrevoza)
  INSERT dbo.ZelTipoviPrevoza(Naziv,isActive,CreatedBy) SELECT v.Naziv,1,@seed FROM (
   SELECT N''Nije definisan'' AS Naziv
   UNION ALL SELECT N''Unutrašnji prazan''
   UNION ALL SELECT N''Unutrašnji pun''
   UNION ALL SELECT N''Uvoz/izvoz/tranzit prazno''
   UNION ALL SELECT N''Uvoz/tranzit tovareno''
   UNION ALL SELECT N''Izvoz tovareno'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelRazlozi)
  INSERT dbo.ZelRazlozi(Naziv,Tip,isActive,CreatedBy) SELECT v.Naziv,v.Tip,1,@seed FROM (
   SELECT N''Nema'' AS Naziv,CAST(NULL AS nvarchar(10)) AS Tip
   UNION ALL SELECT N''Čeka na otpremu'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na ulaznom, prostornom ili zaštitnom signalu'',N''PRIMARNI''
   UNION ALL SELECT N''Dispečersko naređenje'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje nastalo krivicom zaposlenog kod upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Ulaz/izlaz u skretanje'',N''PRIMARNI''
   UNION ALL SELECT N''Saobraćaj nepravilnim kolosekom'',N''PRIMARNI''
   UNION ALL SELECT N''Smanjenje brzine na zahtev upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Uručivanje naloga mašinovođi'',N''PRIMARNI''
   UNION ALL SELECT N''Neplaniran zatvor pruge od strane upravljača infrastrukturom'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar putnog prelaza'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar na kontaktnoj mreži'',N''PRIMARNI''
   UNION ALL SELECT N''Produženo bavljenje pružnih vozila'',N''PRIMARNI''
   UNION ALL SELECT N''Kašnjenje uzrokovano laganom vožnjom'',N''PRIMARNI''
   UNION ALL SELECT N''Lom šine'',N''PRIMARNI''
   UNION ALL SELECT N''Deformacija koloseka'',N''PRIMARNI''
   UNION ALL SELECT N''Tehnička neispravnost skretnica'',N''PRIMARNI''
   UNION ALL SELECT N''Sudar, nalet, iskliznuće, izbegnut sudar pružnih vozila'',N''PRIMARNI''
   UNION ALL SELECT N''Kvar signalno-sigurnosnih i telekomunikacionih uređaja'',N''PRIMARNI''
   UNION ALL SELECT N''Produženje predviđenog zatvora (više od 30 min.)'',N''PRIMARNI''
   UNION ALL SELECT N''Povećana frekvencija putnika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na osoblje železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na lokomotivu ili motornu garnituru'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje nastalo krivicom zaposlenog železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čišćenje kola ili garniture na zahtev železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Proba kočnica'',N''PRIMARNI''
   UNION ALL SELECT N''Neispravnost kola, vučnog vozila ili garniture'',N''PRIMARNI''
   UNION ALL SELECT N''Popravka na kolima bez otkačivanja'',N''PRIMARNI''
   UNION ALL SELECT N''Smanjena brzina voza zbog kvara na kolima/garnituri/vučnom vozilu'',N''PRIMARNI''
   UNION ALL SELECT N''Promena sastava na zahtev železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Intervencija pripadnika MUP-a'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na manevarsku lokomotivu'',N''PRIMARNI''
   UNION ALL SELECT N''Smena osoblja železničkog prevoznika'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka zbog sastavljanja voza'',N''PRIMARNI''
   UNION ALL SELECT N''Vaganje'',N''PRIMARNI''
   UNION ALL SELECT N''Prevoz naročite pošiljke'',N''PRIMARNI''
   UNION ALL SELECT N''Zaustavljanje radi hlađenja kočionih papuča'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje prouzrokovano obrtom garniture/vučnog vozila istog sastava'',N''PRIMARNI''
   UNION ALL SELECT N''Nesreća ili nezgoda na industrijskom koloseku korisnika prevoza'',N''PRIMARNI''
   UNION ALL SELECT N''Prekid vazdušnog voda kočionog sistema'',N''PRIMARNI''
   UNION ALL SELECT N''Prolazak voza pored signala koji daje signal da je dalja vožnja zabranjena'',N''PRIMARNI''
   UNION ALL SELECT N''Nedopušten prolazak voza kroz službeno mesto gde je imao zaustavljanje'',N''PRIMARNI''
   UNION ALL SELECT N''Državne potrebe'',N''PRIMARNI''
   UNION ALL SELECT N''Voz primljen sa kašnjenjem od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Odbijen prijem voza od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na vozopratno osoblje druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Izbacivanje neispravnih kola druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Izbacivanje pogrešno upućenih kola druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Zakašnjenje zaposlenog druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Voz neispravno sastavljen od druge železničke uprave'',N''PRIMARNI''
   UNION ALL SELECT N''Elementarne nepogode (klizišta, poplava, bujica, snežni nanosi, lavine, požar, magla...)'',N''PRIMARNI''
   UNION ALL SELECT N''Ispadanje iz voza'',N''PRIMARNI''
   UNION ALL SELECT N''Uskakanje ili iskakanje iz voza'',N''PRIMARNI''
   UNION ALL SELECT N''Zadržavanje voza od strane pripadnika MUP-a'',N''PRIMARNI''
   UNION ALL SELECT N''Zadržavanje voza od strane carinsko-inspekcijskih organa'',N''PRIMARNI''
   UNION ALL SELECT N''Zloupotreba pomoćne kočnice'',N''PRIMARNI''
   UNION ALL SELECT N''Intervencija hitne pomoći'',N''PRIMARNI''
   UNION ALL SELECT N''Lom uređaja na putnom prelazu'',N''PRIMARNI''
   UNION ALL SELECT N''Kamenovanje voza'',N''PRIMARNI''
   UNION ALL SELECT N''Otuđenje opreme ili uređaja u vlasništvu infrastrukture'',N''PRIMARNI''
   UNION ALL SELECT N''Čeka na ukrštanje'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka zbog preticanja'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na odjavu'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka vezu sa vozom koji je u zakašnjenju'',N''SEKUNDARNI''
   UNION ALL SELECT N''Produženo zadržavanje u stanici zbog čekanja na redovni prolazak'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na lokomotivu ili garnituru iz obrta'',N''SEKUNDARNI''
   UNION ALL SELECT N''Čeka na osoblje železničkog prevoznika iz obrta'',N''SEKUNDARNI''
   UNION ALL SELECT N''Zakašnjenje prouzrokovano kvarom vučnog vozila drugog voza'',N''SEKUNDARNI''
   UNION ALL SELECT N''Veza voza (putnika ili bruta) od druge železničke uprave'',N''SEKUNDARNI''
   UNION ALL SELECT N''Zloupotreba pomoćnih kočnica na drugom vozu'',N''SEKUNDARNI''
   UNION ALL SELECT N''Najavljeni štrajk IŽS ili prevoznika'',N''SEKUNDARNI''
   UNION ALL SELECT N''Nesreća ili nezgoda drugog voza'',N''SEKUNDARNI''
   UNION ALL SELECT N''Defekt mašine'',N''SOPSTVENI'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelSerijeVagona)
  INSERT dbo.ZelSerijeVagona(Serija,isActive,CreatedBy) SELECT v.Serija,1,@seed FROM (
   SELECT N''Ea'' AS Serija
   UNION ALL SELECT N''Eas''
   UNION ALL SELECT N''Fa''
   UNION ALL SELECT N''Ga''
   UNION ALL SELECT N''Ha''
   UNION ALL SELECT N''Kg''
   UNION ALL SELECT N''La''
   UNION ALL SELECT N''Rg''
   UNION ALL SELECT N''Ri''
   UNION ALL SELECT N''Sg''
   UNION ALL SELECT N''Ta''
   UNION ALL SELECT N''Ua''
   UNION ALL SELECT N''Za''
   UNION ALL SELECT N''Lok'') v;
 IF NOT EXISTS(SELECT 1 FROM dbo.ZelTipoviTelegrama)
  INSERT dbo.ZelTipoviTelegrama(Naziv,isActive,CreatedBy) VALUES(N''Zatvori na trasi'',1,@seed);
END;');
 DECLARE @seed nvarchar(50);
 SET @seed=N'sistem';
 IF @seed IS NULL PRINT N'101: baza još nema korisnika; početni podaci Železničkog biće upisani kroz „Podesi firmu" pri prvom pokretanju.';
 ELSE EXEC dbo.Zel_PocetniPodaci @seed;
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'101: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 102_Zeleznicki_TrainList.sql =====================
-- Amtegra 102: Železnički saobraćaj, faza 1D — TrainList po pravcu Train-a (spec-faza-1D-Operater.md, §3; odluke D-03..D-09 potvrđene 10.12.2026).
-- ZelTrainListe (jedan po pravcu, poslednji uvezen fajl), ZelTrainListeStavke (red po kontejneru ili kolima bez kontejnera, greška reda)
-- i liste po stavci: NHM, UN, MRN, plombe (brišu se sa stavkom). ZelTrainPravci.TrainListID dobija FK.
-- Izvršiti posle 101 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelTrainPravci',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 101_Zeleznicki_Train.sql (i dopune Terminala sa tipovima kontejnera i ADR).',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelTrainListe',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainListe(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainListe PRIMARY KEY,
 TrainPravacID int NOT NULL CONSTRAINT FK_ZelTrainListe_Pravac REFERENCES dbo.ZelTrainPravci(ID),
 VremePolaska datetime2(0) NULL,
 Napomena nvarchar(500) NULL,
 OriginalniNaziv nvarchar(260) NULL,
 Sha256 char(64) NULL,
 Uvezeno datetime2 NULL,
 ZbiroviPreneti datetime2 NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainListe_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTrainListe_Pravac UNIQUE(TrainPravacID));');
 -- Stavka: jedan red po kontejneru (ili po kolima bez kontejnera); PozicijaKola se ponavlja za kontejnere istih kola. Mase u kg, kočne mase u t (D-05, D-06).
 IF OBJECT_ID(N'dbo.ZelTrainListeStavke',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainListeStavke(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainListeStavke PRIMARY KEY,
 TrainListID int NOT NULL CONSTRAINT FK_ZelTrainListeStavke_TrainList REFERENCES dbo.ZelTrainListe(ID),
 RB int NOT NULL,
 PozicijaKola int NOT NULL,
 BrojKola nvarchar(20) NULL,
 BrojKolaIspravan bit NOT NULL CONSTRAINT DF_ZelTrainListeStavke_BrojKolaIspravan DEFAULT 0,
 SerijaKola nvarchar(30) NULL,
 SerijaVagonaID int NULL CONSTRAINT FK_ZelTrainListeStavke_Serija REFERENCES dbo.ZelSerijeVagona(ID),
 TaraKolaKg decimal(18,4) NULL,
 KocnaMasaG decimal(18,4) NULL,
 KocnaMasaP decimal(18,4) NULL,
 DuzinaKolaM decimal(10,2) NULL,
 BrojOsovina tinyint NULL,
 BrojKontejnera nvarchar(20) NULL,
 KontejnerIspravan bit NULL,
 TipKontejneraTekst nvarchar(30) NULL,
 TipKontejneraID int NULL,
 TaraKontejneraKg decimal(18,4) NULL,
 NetoKg decimal(18,4) NULL,
 RIDMasaKg decimal(18,4) NULL,
 BrojKomada int NULL,
 CIM nvarchar(30) NULL,
 OtpravnaTekst nvarchar(50) NULL,
 UputnaTekst nvarchar(50) NULL,
 Posiljalac nvarchar(100) NULL,
 Primalac nvarchar(100) NULL,
 Klijent nvarchar(100) NULL,
 Roba nvarchar(255) NULL,
 T1 nvarchar(50) NULL,
 Booking nvarchar(50) NULL,
 Greska nvarchar(400) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainListeStavke_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTrainListeStavke_RB UNIQUE(TrainListID,RB),
 CONSTRAINT CK_ZelTrainListeStavke_Vrednosti CHECK(RB>0 AND PozicijaKola>0 AND ISNULL(TaraKolaKg,0)>=0 AND ISNULL(TaraKontejneraKg,0)>=0 AND ISNULL(NetoKg,0)>=0
  AND ISNULL(RIDMasaKg,0)>=0 AND ISNULL(KocnaMasaG,0)>=0 AND ISNULL(KocnaMasaP,0)>=0 AND ISNULL(DuzinaKolaM,0)>=0 AND ISNULL(BrojKomada,0)>=0));');
 -- Liste po stavci (staro: TVP procedure NHM_/UN_/MRN_/Plombe_Insert). Brišu se sa stavkom (ON DELETE CASCADE).
 IF OBJECT_ID(N'dbo.ZelTrainListeNHM',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainListeNHM(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainListeNHM PRIMARY KEY,
 StavkaID int NOT NULL CONSTRAINT FK_ZelTrainListeNHM_Stavka REFERENCES dbo.ZelTrainListeStavke(ID) ON DELETE CASCADE,
 NHMKod nvarchar(24) NOT NULL,
 NHMID int NULL CONSTRAINT FK_ZelTrainListeNHM_NHM REFERENCES dbo.NHM(ID),
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainListeNHM_CreatedAt DEFAULT SYSDATETIME());');
 IF OBJECT_ID(N'dbo.ZelTrainListeUN',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainListeUN(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainListeUN PRIMARY KEY,
 StavkaID int NOT NULL CONSTRAINT FK_ZelTrainListeUN_Stavka REFERENCES dbo.ZelTrainListeStavke(ID) ON DELETE CASCADE,
 UNBroj nvarchar(4) NOT NULL,
 VrstaRobeADRID int NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainListeUN_CreatedAt DEFAULT SYSDATETIME());');
 IF OBJECT_ID(N'dbo.ZelTrainListeMRN',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainListeMRN(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainListeMRN PRIMARY KEY,
 StavkaID int NOT NULL CONSTRAINT FK_ZelTrainListeMRN_Stavka REFERENCES dbo.ZelTrainListeStavke(ID) ON DELETE CASCADE,
 MRN nvarchar(30) NOT NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainListeMRN_CreatedAt DEFAULT SYSDATETIME());');
 IF OBJECT_ID(N'dbo.ZelTrainListePlombe',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTrainListePlombe(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTrainListePlombe PRIMARY KEY,
 StavkaID int NOT NULL CONSTRAINT FK_ZelTrainListePlombe_Stavka REFERENCES dbo.ZelTrainListeStavke(ID) ON DELETE CASCADE,
 Plomba nvarchar(50) NOT NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTrainListePlombe_CreatedAt DEFAULT SYSDATETIME());');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrainListeNHM') AND name=N'IX_ZelTrainListeNHM_Stavka')
 EXEC(N'CREATE INDEX IX_ZelTrainListeNHM_Stavka ON dbo.ZelTrainListeNHM(StavkaID);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrainListeUN') AND name=N'IX_ZelTrainListeUN_Stavka')
 EXEC(N'CREATE INDEX IX_ZelTrainListeUN_Stavka ON dbo.ZelTrainListeUN(StavkaID);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrainListeMRN') AND name=N'IX_ZelTrainListeMRN_Stavka')
 EXEC(N'CREATE INDEX IX_ZelTrainListeMRN_Stavka ON dbo.ZelTrainListeMRN(StavkaID);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTrainListePlombe') AND name=N'IX_ZelTrainListePlombe_Stavka')
 EXEC(N'CREATE INDEX IX_ZelTrainListePlombe_Stavka ON dbo.ZelTrainListePlombe(StavkaID);');
 -- 101 je ostavio ZelTrainPravci.TrainListID bez FK; vrednost postavlja samo prenos zbirova (102).
 IF OBJECT_ID(N'dbo.FK_ZelTrainPravci_TrainList',N'F') IS NULL
 EXEC(N'ALTER TABLE dbo.ZelTrainPravci ADD CONSTRAINT FK_ZelTrainPravci_TrainList FOREIGN KEY(TrainListID) REFERENCES dbo.ZelTrainListe(ID);');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'102: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 103_Zeleznicki_Teretnice.sql =====================
-- Amtegra 103: Železnički saobraćaj, faza 1D — teretnice (spec-faza-1D-Operater.md, §4; mase po D-05: tone, neto uključuje taru kontejnera).
-- ZelTeretnice (zaglavlje: voz, list, stanice od–do i popisa, vreme, vrsta, carinska, veza na Train, pravac i TrainList; FO/RE)
-- i ZelTeretniceStavke (jedan red po kolima, broj kola jedinstven u teretnici). Okidači: nova je FO, RE se ne menja ni ne briše (ni stavke).
-- Vrsta dokumenta ZTR. Izvršiti posle 102 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelTrainListe',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 102_Zeleznicki_TrainList.sql.',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelTeretnice',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTeretnice(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTeretnice PRIMARY KEY,
 Status nvarchar(2) NOT NULL CONSTRAINT DF_ZelTeretnice_Status DEFAULT N''FO'',
 Datum datetime2(0) NOT NULL CONSTRAINT DF_ZelTeretnice_Datum DEFAULT SYSDATETIME(),
 BrojVoza nvarchar(50) NULL,
 BrojLista nvarchar(20) NULL,
 StanicaOdID int NULL CONSTRAINT FK_ZelTeretnice_StanicaOd REFERENCES dbo.ZelStanice(ID),
 StanicaDoID int NULL CONSTRAINT FK_ZelTeretnice_StanicaDo REFERENCES dbo.ZelStanice(ID),
 StanicaPopisaID int NULL CONSTRAINT FK_ZelTeretnice_StanicaPopisa REFERENCES dbo.ZelStanice(ID),
 VremeOd datetime2(0) NULL,
 VremeDo datetime2(0) NULL,
 Prijemna bit NOT NULL CONSTRAINT DF_ZelTeretnice_Prijemna DEFAULT 0,
 Predajna bit NOT NULL CONSTRAINT DF_ZelTeretnice_Predajna DEFAULT 0,
 Prevozna bit NOT NULL CONSTRAINT DF_ZelTeretnice_Prevozna DEFAULT 0,
 Carinska bit NOT NULL CONSTRAINT DF_ZelTeretnice_Carinska DEFAULT 0,
 TrainID int NULL CONSTRAINT FK_ZelTeretnice_Train REFERENCES dbo.ZelTrain(ID),
 TrainPravacID int NULL CONSTRAINT FK_ZelTeretnice_Pravac REFERENCES dbo.ZelTrainPravci(ID),
 TrainListID int NULL CONSTRAINT FK_ZelTeretnice_TrainList REFERENCES dbo.ZelTrainListe(ID),
 Napomena nvarchar(300) NULL,
 DatumZakljucenja datetime2(0) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTeretnice_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelTeretnice_Status CHECK(Status IN(N''FO'',N''RE'')),
 CONSTRAINT CK_ZelTeretnice_Zakljucenje CHECK((Status=N''RE'' AND DatumZakljucenja IS NOT NULL) OR (Status=N''FO'' AND DatumZakljucenja IS NULL)),
 CONSTRAINT CK_ZelTeretnice_Vreme CHECK(VremeOd IS NULL OR VremeDo IS NULL OR VremeDo>=VremeOd));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTeretnice') AND name=N'IX_ZelTeretnice_TrainList')
 EXEC(N'CREATE INDEX IX_ZelTeretnice_TrainList ON dbo.ZelTeretnice(TrainListID) WHERE TrainListID IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTeretnice') AND name=N'IX_ZelTeretnice_Train')
 EXEC(N'CREATE INDEX IX_ZelTeretnice_Train ON dbo.ZelTeretnice(TrainID) WHERE TrainID IS NOT NULL;');
 -- Stavka: jedna kola. Mase u tonama (D-05); stanice su opcione (staro: obavezne uz podrazumevanu stanicu).
 IF OBJECT_ID(N'dbo.ZelTeretniceStavke',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelTeretniceStavke(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelTeretniceStavke PRIMARY KEY,
 TeretnicaID int NOT NULL CONSTRAINT FK_ZelTeretniceStavke_Teretnica REFERENCES dbo.ZelTeretnice(ID),
 RB int NOT NULL,
 TrainPravacID int NULL CONSTRAINT FK_ZelTeretniceStavke_Pravac REFERENCES dbo.ZelTrainPravci(ID),
 BrojKola nvarchar(20) NOT NULL,
 BrojKolaIspravan bit NOT NULL CONSTRAINT DF_ZelTeretniceStavke_BrojKolaIspravan DEFAULT 0,
 Serija nvarchar(20) NULL,
 BrojOsovina tinyint NULL,
 DuzinaM decimal(10,2) NULL,
 TaraT decimal(18,3) NULL,
 NetoT decimal(18,3) NULL,
 KocnaG decimal(18,3) NULL,
 KocnaP decimal(18,3) NULL,
 KocnaR decimal(18,3) NULL,
 KocnaRR decimal(18,3) NULL,
 RucnaKocnicaT decimal(18,3) NULL,
 VRNP nvarchar(20) NULL,
 UvrstenaID int NULL CONSTRAINT FK_ZelTeretniceStavke_Uvrstena REFERENCES dbo.ZelStanice(ID),
 OtkacenaID int NULL CONSTRAINT FK_ZelTeretniceStavke_Otkacena REFERENCES dbo.ZelStanice(ID),
 OtpravnaID int NULL CONSTRAINT FK_ZelTeretniceStavke_Otpravna REFERENCES dbo.ZelStanice(ID),
 UputnaID int NULL CONSTRAINT FK_ZelTeretniceStavke_Uputna REFERENCES dbo.ZelStanice(ID),
 UvoznaID int NULL CONSTRAINT FK_ZelTeretniceStavke_Uvozna REFERENCES dbo.ZelStanice(ID),
 IzvoznaID int NULL CONSTRAINT FK_ZelTeretniceStavke_Izvozna REFERENCES dbo.ZelStanice(ID),
 Reon nvarchar(20) NULL,
 Primedba nvarchar(50) NULL,
 RID nvarchar(30) NULL,
 Dokument nvarchar(50) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelTeretniceStavke_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelTeretniceStavke_RB UNIQUE(TeretnicaID,RB),
 CONSTRAINT UQ_ZelTeretniceStavke_BrojKola UNIQUE(TeretnicaID,BrojKola),
 CONSTRAINT CK_ZelTeretniceStavke_Vrednosti CHECK(RB>0 AND LEN(BrojKola)>0 AND ISNULL(DuzinaM,0)>=0 AND ISNULL(TaraT,0)>=0 AND ISNULL(NetoT,0)>=0 AND ISNULL(KocnaG,0)>=0
  AND ISNULL(KocnaP,0)>=0 AND ISNULL(KocnaR,0)>=0 AND ISNULL(KocnaRR,0)>=0 AND ISNULL(RucnaKocnicaT,0)>=0));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelTeretniceStavke') AND name=N'IX_ZelTeretniceStavke_BrojKola')
 EXEC(N'CREATE INDEX IX_ZelTeretniceStavke_BrojKola ON dbo.ZelTeretniceStavke(BrojKola,TeretnicaID);');
 -- Pravilo 5: nova teretnica je FO; zaključena (RE) se ne menja i ne briše, ni njene stavke.
 IF OBJECT_ID(N'dbo.TR_ZelTeretnice_ImmutableRE',N'TR') IS NOT NULL DROP TRIGGER dbo.TR_ZelTeretnice_ImmutableRE;
 EXEC(N'CREATE TRIGGER dbo.TR_ZelTeretnice_ImmutableRE ON dbo.ZelTeretnice AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.ID=i.ID WHERE d.ID IS NULL AND i.Status<>N''FO'')
 BEGIN RAISERROR(N''Nova teretnica je uvek formirana (FO).'',16,1); ROLLBACK TRANSACTION; RETURN; END;
 IF EXISTS(SELECT 1 FROM deleted d WHERE d.Status=N''RE'')
 BEGIN RAISERROR(N''Zaključena teretnica (RE) se ne menja i ne briše.'',16,1); ROLLBACK TRANSACTION; RETURN; END;
END;');
 IF OBJECT_ID(N'dbo.TR_ZelTeretniceStavke_ImmutableRE',N'TR') IS NOT NULL DROP TRIGGER dbo.TR_ZelTeretniceStavke_ImmutableRE;
 EXEC(N'CREATE TRIGGER dbo.TR_ZelTeretniceStavke_ImmutableRE ON dbo.ZelTeretniceStavke AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM (SELECT TeretnicaID FROM inserted UNION SELECT TeretnicaID FROM deleted) x
   JOIN dbo.ZelTeretnice t WITH(UPDLOCK,HOLDLOCK) ON t.ID=x.TeretnicaID WHERE t.Status=N''RE'')
 BEGIN RAISERROR(N''Stavke zaključene teretnice (RE) se ne menjaju.'',16,1); ROLLBACK TRANSACTION; RETURN; END;
END;');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'103: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 104_Zeleznicki_Prijave_Masinovodja.sql =====================
-- Amtegra 104: Železnički saobraćaj, faza 1E — prijava i odjava mašinovođe na lokomotivu (spec-faza-1E-Operater.md; staro LokomotivaPrijava).
-- ZelPrijaveLokomotiva: prijava (P) ili odjava (O) zaposlenog, vreme, stanica, Train; odjava pokazuje na svoju prijavu (jedna odjava po prijavi).
-- Spremno za mobilni: Izvor WEB/MOBILNI, KlijentGuid (jedinstven), vreme na uređaju i GPS. Bez brojila i goriva (O-11).
-- Izvršiti posle 103 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelTeretnice',N'U') IS NULL OR OBJECT_ID(N'dbo.ZelLokomotive',N'U') IS NULL OR OBJECT_ID(N'dbo.Delavci',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 103_Zeleznicki_Teretnice.sql (i 086, Kadrovi).',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelPrijaveLokomotiva',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelPrijaveLokomotiva(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelPrijaveLokomotiva PRIMARY KEY,
 Vrsta nchar(1) NOT NULL,
 LokomotivaID int NOT NULL CONSTRAINT FK_ZelPrijaveLokomotiva_Lokomotiva REFERENCES dbo.ZelLokomotive(ID),
 ZaposleniID int NOT NULL CONSTRAINT FK_ZelPrijaveLokomotiva_Zaposleni REFERENCES dbo.Delavci(DeSifra),
 Vreme datetime2(0) NOT NULL,
 StanicaID int NULL CONSTRAINT FK_ZelPrijaveLokomotiva_Stanica REFERENCES dbo.ZelStanice(ID),
 TrainID int NULL CONSTRAINT FK_ZelPrijaveLokomotiva_Train REFERENCES dbo.ZelTrain(ID),
 PrijavaID int NULL CONSTRAINT FK_ZelPrijaveLokomotiva_Prijava REFERENCES dbo.ZelPrijaveLokomotiva(ID),
 Napomena nvarchar(200) NULL,
 Izvor nvarchar(10) NOT NULL CONSTRAINT DF_ZelPrijaveLokomotiva_Izvor DEFAULT N''WEB'',
 KlijentGuid uniqueidentifier NULL,
 VremeUredjaja datetime2(0) NULL,
 GpsLat decimal(9,6) NULL,
 GpsLon decimal(9,6) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelPrijaveLokomotiva_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelPrijaveLokomotiva_Vrsta CHECK((Vrsta=N''P'' AND PrijavaID IS NULL) OR (Vrsta=N''O'' AND PrijavaID IS NOT NULL)),
 CONSTRAINT CK_ZelPrijaveLokomotiva_Izvor CHECK(Izvor IN(N''WEB'',N''MOBILNI'')),
 CONSTRAINT CK_ZelPrijaveLokomotiva_Mesto CHECK(StanicaID IS NOT NULL OR (GpsLat IS NOT NULL AND GpsLon IS NOT NULL)),
 CONSTRAINT CK_ZelPrijaveLokomotiva_Gps CHECK((GpsLat IS NULL OR GpsLat BETWEEN -90 AND 90) AND (GpsLon IS NULL OR GpsLon BETWEEN -180 AND 180)));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelPrijaveLokomotiva') AND name=N'UX_ZelPrijaveLokomotiva_Prijava')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelPrijaveLokomotiva_Prijava ON dbo.ZelPrijaveLokomotiva(PrijavaID) WHERE PrijavaID IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelPrijaveLokomotiva') AND name=N'UX_ZelPrijaveLokomotiva_KlijentGuid')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelPrijaveLokomotiva_KlijentGuid ON dbo.ZelPrijaveLokomotiva(KlijentGuid) WHERE KlijentGuid IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelPrijaveLokomotiva') AND name=N'IX_ZelPrijaveLokomotiva_Zaposleni')
 EXEC(N'CREATE INDEX IX_ZelPrijaveLokomotiva_Zaposleni ON dbo.ZelPrijaveLokomotiva(ZaposleniID,Vreme) INCLUDE(Vrsta,LokomotivaID);');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelPrijaveLokomotiva') AND name=N'IX_ZelPrijaveLokomotiva_Lokomotiva')
 EXEC(N'CREATE INDEX IX_ZelPrijaveLokomotiva_Lokomotiva ON dbo.ZelPrijaveLokomotiva(LokomotivaID,Vreme);');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'104: %s',16,1,@error);
END CATCH;
GO

-- ===================== iz Amtegra 105_Zeleznicki_Evidencija_Rada.sql =====================
-- Amtegra 105: Železnički saobraćaj, faza 1F — evidencija rada (spec-faza-1F-Operater.md; staro VrstaAktivnosti, EvidencijaCenaRadnik, ZaposleniPrijava).
-- ZelGrupeAktivnosti (umesto kolona po klijentu), ZelVrsteAktivnosti + ZelVrsteAktivnostiGrupe, ZelCeneRada (cena po zaposlenom i obračunu, period važenja)
-- i ZelSmene (smena terenca: prijava, odjava; jedna otvorena po zaposlenom; spremno za mobilni: izvor, KlijentGuid, GPS).
-- Izvršiti posle 104 u bazi firme (sqlcmd sa -I). Skripta je idempotentna i ne briše niti menja postojeće podatke.
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelPrijaveLokomotiva',N'U') IS NULL
  RAISERROR(N'Prvo izvršite 104_Zeleznicki_Prijave_Masinovodja.sql.',16,1);
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.ZelGrupeAktivnosti',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelGrupeAktivnosti(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelGrupeAktivnosti PRIMARY KEY,
 Naziv nvarchar(50) NOT NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelGrupeAktivnosti_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelGrupeAktivnosti_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelGrupeAktivnosti_Naziv UNIQUE(Naziv));');
 IF OBJECT_ID(N'dbo.ZelVrsteAktivnosti',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelVrsteAktivnosti(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelVrsteAktivnosti PRIMARY KEY,
 Naziv nvarchar(100) NOT NULL,
 Opis nvarchar(500) NULL,
 ObracunPoSatu bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_ObracunPoSatu DEFAULT 1,
 Cena decimal(18,4) NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_Cena DEFAULT 0,
 FiksniDeo decimal(18,4) NULL,
 VremeVagon decimal(18,4) NULL,
 MaxSati decimal(18,4) NULL,
 MaxVagona decimal(18,4) NULL,
 UlaziUDnevnicu bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_UlaziUDnevnicu DEFAULT 0,
 PotrebanRazlog bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_PotrebanRazlog DEFAULT 0,
 PotrebanNalogodavac bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_PotrebanNalogodavac DEFAULT 0,
 PotrebnoVozilo bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_PotrebnoVozilo DEFAULT 0,
 ObaveznaNapomena bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_ObaveznaNapomena DEFAULT 0,
 isActive bit NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelVrsteAktivnosti_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelVrsteAktivnosti_Naziv UNIQUE(Naziv),
 CONSTRAINT CK_ZelVrsteAktivnosti_Vrednosti CHECK(Cena>=0 AND ISNULL(FiksniDeo,0)>=0 AND ISNULL(VremeVagon,0)>=0 AND ISNULL(MaxSati,0)>=0 AND ISNULL(MaxVagona,0)>=0));');
 IF OBJECT_ID(N'dbo.ZelVrsteAktivnostiGrupe',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelVrsteAktivnostiGrupe(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelVrsteAktivnostiGrupe PRIMARY KEY,
 VrstaID int NOT NULL CONSTRAINT FK_ZelVrsteAktivnostiGrupe_Vrsta REFERENCES dbo.ZelVrsteAktivnosti(ID),
 GrupaID int NOT NULL CONSTRAINT FK_ZelVrsteAktivnostiGrupe_Grupa REFERENCES dbo.ZelGrupeAktivnosti(ID),
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelVrsteAktivnostiGrupe_CreatedAt DEFAULT SYSDATETIME(),
 CONSTRAINT UQ_ZelVrsteAktivnostiGrupe UNIQUE(VrstaID,GrupaID));');
 IF OBJECT_ID(N'dbo.ZelCeneRada',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelCeneRada(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelCeneRada PRIMARY KEY,
 ZaposleniID int NOT NULL CONSTRAINT FK_ZelCeneRada_Zaposleni REFERENCES dbo.Delavci(DeSifra),
 ObracunPoSatu bit NOT NULL CONSTRAINT DF_ZelCeneRada_ObracunPoSatu DEFAULT 1,
 Cena decimal(18,4) NOT NULL,
 VaziOd date NOT NULL,
 VaziDo date NULL,
 Napomena nvarchar(200) NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelCeneRada_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelCeneRada_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelCeneRada_Vrednosti CHECK(Cena>=0 AND (VaziDo IS NULL OR VaziDo>=VaziOd)));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelCeneRada') AND name=N'IX_ZelCeneRada_Zaposleni')
 EXEC(N'CREATE INDEX IX_ZelCeneRada_Zaposleni ON dbo.ZelCeneRada(ZaposleniID,ObracunPoSatu,VaziOd);');
 -- Smena terenca: jedan red po smeni (staro ZaposleniPrijava); odjava popunjava isti red.
 IF OBJECT_ID(N'dbo.ZelSmene',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelSmene(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelSmene PRIMARY KEY,
 ZaposleniID int NOT NULL CONSTRAINT FK_ZelSmene_Zaposleni REFERENCES dbo.Delavci(DeSifra),
 Prijava datetime2(0) NOT NULL,
 Odjava datetime2(0) NULL,
 TrainID int NULL CONSTRAINT FK_ZelSmene_Train REFERENCES dbo.ZelTrain(ID),
 Napomena nvarchar(200) NULL,
 Izvor nvarchar(10) NOT NULL CONSTRAINT DF_ZelSmene_Izvor DEFAULT N''WEB'',
 KlijentGuid uniqueidentifier NULL,
 VremeUredjaja datetime2(0) NULL,
 LatPrijave decimal(9,6) NULL,
 LonPrijave decimal(9,6) NULL,
 LatOdjave decimal(9,6) NULL,
 LonOdjave decimal(9,6) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelSmene_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelSmene_Odjava CHECK(Odjava IS NULL OR Odjava>=Prijava),
 CONSTRAINT CK_ZelSmene_Izvor CHECK(Izvor IN(N''WEB'',N''MOBILNI'')),
 CONSTRAINT CK_ZelSmene_Gps CHECK((LatPrijave IS NULL OR LatPrijave BETWEEN -90 AND 90) AND (LonPrijave IS NULL OR LonPrijave BETWEEN -180 AND 180)
  AND (LatOdjave IS NULL OR LatOdjave BETWEEN -90 AND 90) AND (LonOdjave IS NULL OR LonOdjave BETWEEN -180 AND 180)));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelSmene') AND name=N'UX_ZelSmene_Otvorena')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelSmene_Otvorena ON dbo.ZelSmene(ZaposleniID) WHERE Odjava IS NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelSmene') AND name=N'UX_ZelSmene_KlijentGuid')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelSmene_KlijentGuid ON dbo.ZelSmene(KlijentGuid) WHERE KlijentGuid IS NOT NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelSmene') AND name=N'IX_ZelSmene_Prijava')
 EXEC(N'CREATE INDEX IX_ZelSmene_Prijava ON dbo.ZelSmene(Prijava) INCLUDE(ZaposleniID,Odjava);');
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @error nvarchar(4000); SET @error=ERROR_MESSAGE(); RAISERROR(N'105: %s',16,1,@error);
END CATCH;
GO

