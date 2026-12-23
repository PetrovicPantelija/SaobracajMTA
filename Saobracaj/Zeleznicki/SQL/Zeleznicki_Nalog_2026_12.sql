/*
    Train: interna oznaka i dolazni/odlazni (InternaOznaka, Smer). Program od ove verzije čita te kolone, pa se skripta pušta pre pokretanja.
    Nalog za prevoz (iz Train-a): zaglavlje, lokomotive, trase sa lokomotivama i osoblje po radnim mestima.
    Pušta se posle Zeleznicki_Sema_2026_12.sql i Zeleznicki_Lokomotive_2026_12.sql, u bazi firme. Može se pustiti više puta;
    ne briše i ne menja postojeće podatke (početna radna mesta se upisuju samo u praznu tabelu).
    - ZelRadnaMesta: šifarnik (Mašinovođa, Pregledač, Manevrista, Vozovođa; dopunjava se na ekranu Radna mesta).
    - ZelNalozi: broj naloga je ID; jedan Train može imati više naloga.
    - ZelNaloziLokomotive: lokomotiva je jednom na nalogu, najviše jedna je vučna.
    - ZelNaloziTrase + ZelNaloziTraseLokomotive: na trasi voze samo lokomotive sa istog naloga; Rezi = režijska vožnja.
    - ZelNaloziOsoblje: radno mesto se dodaje po potrebi, zaposleni može da se odredi kasnije (NULL).
*/
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
BEGIN TRY
 IF OBJECT_ID(N'dbo.ZelTrain',N'U') IS NULL OR COL_LENGTH(N'dbo.ZelLokomotive',N'Broj') IS NULL
  RAISERROR(N'Prvo pustiti Zeleznicki_Sema_2026_12.sql i Zeleznicki_Lokomotive_2026_12.sql.',16,1);
 BEGIN TRANSACTION;
 IF COL_LENGTH(N'dbo.ZelTrain',N'InternaOznaka') IS NULL
 EXEC(N'ALTER TABLE dbo.ZelTrain ADD InternaOznaka nvarchar(50) NULL;');
 IF COL_LENGTH(N'dbo.ZelTrain',N'Smer') IS NULL
 EXEC(N'ALTER TABLE dbo.ZelTrain ADD Smer nvarchar(10) NULL CONSTRAINT CK_ZelTrain_Smer CHECK(Smer IS NULL OR Smer IN(N''DOLAZNI'',N''ODLAZNI''));');
 IF OBJECT_ID(N'dbo.ZelRadnaMesta',N'U') IS NULL
 BEGIN
 EXEC(N'CREATE TABLE dbo.ZelRadnaMesta(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelRadnaMesta PRIMARY KEY,
 Naziv nvarchar(50) NOT NULL,
 Redosled int NULL,
 isActive bit NOT NULL CONSTRAINT DF_ZelRadnaMesta_isActive DEFAULT 1,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelRadnaMesta_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT UQ_ZelRadnaMesta_Naziv UNIQUE(Naziv),
 CONSTRAINT CK_ZelRadnaMesta_Naziv CHECK(LEN(Naziv)>0));');
 EXEC(N'INSERT dbo.ZelRadnaMesta(Naziv,Redosled,CreatedBy) VALUES(N''Mašinovođa'',1,N''sistem''),(N''Pregledač'',2,N''sistem''),(N''Manevrista'',3,N''sistem''),(N''Vozovođa'',4,N''sistem'');');
 END;
 IF OBJECT_ID(N'dbo.ZelNalozi',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelNalozi(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelNalozi PRIMARY KEY,
 TrainID int NOT NULL CONSTRAINT FK_ZelNalozi_Train REFERENCES dbo.ZelTrain(ID),
 DatumOd datetime2(0) NOT NULL,
 DatumDo datetime2(0) NULL,
 Napomena nvarchar(1000) NULL,
 CreatedBy nvarchar(50) NOT NULL,
 CreatedAt datetime2 NOT NULL CONSTRAINT DF_ZelNalozi_CreatedAt DEFAULT SYSDATETIME(),
 ModifiedBy nvarchar(50) NULL,
 ModifiedAt datetime2 NULL,
 RowVersion rowversion NOT NULL,
 CONSTRAINT CK_ZelNalozi_Datumi CHECK(DatumDo IS NULL OR DatumDo>=DatumOd));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelNalozi') AND name=N'IX_ZelNalozi_Train')
 EXEC(N'CREATE INDEX IX_ZelNalozi_Train ON dbo.ZelNalozi(TrainID);');
 IF OBJECT_ID(N'dbo.ZelNaloziLokomotive',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelNaloziLokomotive(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelNaloziLokomotive PRIMARY KEY,
 NalogID int NOT NULL CONSTRAINT FK_ZelNaloziLokomotive_Nalog REFERENCES dbo.ZelNalozi(ID),
 RB int NOT NULL,
 LokomotivaID int NOT NULL CONSTRAINT FK_ZelNaloziLokomotive_Lokomotiva REFERENCES dbo.ZelLokomotive(ID),
 Vucna bit NOT NULL CONSTRAINT DF_ZelNaloziLokomotive_Vucna DEFAULT 0,
 StanicaOdID int NOT NULL CONSTRAINT FK_ZelNaloziLokomotive_Od REFERENCES dbo.ZelStanice(ID),
 StanicaDoID int NOT NULL CONSTRAINT FK_ZelNaloziLokomotive_Do REFERENCES dbo.ZelStanice(ID),
 CONSTRAINT UQ_ZelNaloziLokomotive_Lokomotiva UNIQUE(NalogID,LokomotivaID));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelNaloziLokomotive') AND name=N'UX_ZelNaloziLokomotive_Vucna')
 EXEC(N'CREATE UNIQUE INDEX UX_ZelNaloziLokomotive_Vucna ON dbo.ZelNaloziLokomotive(NalogID) WHERE Vucna=1;');
 IF OBJECT_ID(N'dbo.ZelNaloziTrase',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelNaloziTrase(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelNaloziTrase PRIMARY KEY,
 NalogID int NOT NULL CONSTRAINT FK_ZelNaloziTrase_Nalog REFERENCES dbo.ZelNalozi(ID),
 RB int NOT NULL,
 TrasaID int NOT NULL CONSTRAINT FK_ZelNaloziTrase_Trasa REFERENCES dbo.ZelTrase(ID),
 Rezi bit NOT NULL CONSTRAINT DF_ZelNaloziTrase_Rezi DEFAULT 0,
 CONSTRAINT UQ_ZelNaloziTrase_Nalog UNIQUE(ID,NalogID));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelNaloziTrase') AND name=N'IX_ZelNaloziTrase_Nalog')
 EXEC(N'CREATE INDEX IX_ZelNaloziTrase_Nalog ON dbo.ZelNaloziTrase(NalogID,RB);');
 -- Oba strana ključa nose NalogID: na trasi može da vozi samo lokomotiva koja je na istom nalogu.
 IF OBJECT_ID(N'dbo.ZelNaloziTraseLokomotive',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelNaloziTraseLokomotive(
 NalogTrasaID int NOT NULL,
 NalogID int NOT NULL,
 LokomotivaID int NOT NULL,
 CONSTRAINT PK_ZelNaloziTraseLokomotive PRIMARY KEY(NalogTrasaID,LokomotivaID),
 CONSTRAINT FK_ZelNaloziTraseLokomotive_Trasa FOREIGN KEY(NalogTrasaID,NalogID) REFERENCES dbo.ZelNaloziTrase(ID,NalogID),
 CONSTRAINT FK_ZelNaloziTraseLokomotive_Lokomotiva FOREIGN KEY(NalogID,LokomotivaID) REFERENCES dbo.ZelNaloziLokomotive(NalogID,LokomotivaID));');
 IF OBJECT_ID(N'dbo.ZelNaloziOsoblje',N'U') IS NULL
 EXEC(N'CREATE TABLE dbo.ZelNaloziOsoblje(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ZelNaloziOsoblje PRIMARY KEY,
 NalogID int NOT NULL CONSTRAINT FK_ZelNaloziOsoblje_Nalog REFERENCES dbo.ZelNalozi(ID),
 RB int NOT NULL,
 RadnoMestoID int NOT NULL CONSTRAINT FK_ZelNaloziOsoblje_RadnoMesto REFERENCES dbo.ZelRadnaMesta(ID),
 ZaposleniID int NULL CONSTRAINT FK_ZelNaloziOsoblje_Zaposleni REFERENCES dbo.Delavci(DeSifra),
 StanicaOdID int NOT NULL CONSTRAINT FK_ZelNaloziOsoblje_Od REFERENCES dbo.ZelStanice(ID),
 StanicaDoID int NOT NULL CONSTRAINT FK_ZelNaloziOsoblje_Do REFERENCES dbo.ZelStanice(ID));');
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.ZelNaloziOsoblje') AND name=N'IX_ZelNaloziOsoblje_Nalog')
 EXEC(N'CREATE INDEX IX_ZelNaloziOsoblje_Nalog ON dbo.ZelNaloziOsoblje(NalogID,RB);');
 COMMIT TRANSACTION;
 PRINT N'Train (interna oznaka, dolazni/odlazni) i nalog za prevoz: tabele su spremne.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 DECLARE @greska nvarchar(4000); SET @greska=ERROR_MESSAGE(); RAISERROR(N'Zeleznicki_Nalog: %s',16,1,@greska);
END CATCH;
GO
