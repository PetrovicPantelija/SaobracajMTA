/* =============================================================================================
   Carinsko skladište, paket A (decembar 2026): potvrda prijema i otpreme u transakciji, CAR-PL01, CAR-PL07.
   Nalazi iz testa SC1–SC5 (Leget-Carina-PREDAJA-SESIJE-2026-11-30.md, odeljak 5, tačka 1).

   1. PotvrdiPrijem i PotvrdiOtpremu:
      - sve u jednoj transakciji (SET XACT_ABORT ON): greška vraća i promet i knjigu i status; status ZA se postavlja na kraju;
      - dokument koji je već ZA se ne potvrđuje ponovo (ranije je drugi poziv dupliran promet i knjigu);
      - stavka bez polja (Pozicija ≠ Skladista.Naziv) ili bez vrste palete se ranije tiho preskakala; sada potvrda staje i
        navodi RB stavki;
      - CAR-PL01: prijemnica koja ima palete potvrđuje se tek kad su sva koleta svake stavke raspoređena na palete
        (važi i za potvrdu iz Pregleda naloga rukovaocima, ne samo sa Prijemnice);
      - brojači Promet.Id, PrStDokumenta i MagacinskaKnjigaCarinska.ID se čitaju sa zaključavanjem (dva korisnika istovremeno);
      - novi opcioni parametar @Korisnik (Promet.Korisnik); bez njega ostaje 'test' kao do sada.
      Upis u Promet i knjigu je isti kao ranije (iste kolone i vrednosti; svi redovi knjige jedne prijemnice imaju isti ID).
   2. CAR-PL07: TipPalete.MaxKoleta (NULL = bez ograničenja). Paleta ne sme imati više koleta od najviše za svoju vrstu;
      proverava se u sp_Palete_Preracunaj, koju pozivaju sve procedure koje prave i menjaju palete (pravljenje, dodavanje,
      izmena koleta, spajanje) pre COMMIT-a, pa greška poništava celu izmenu.

   Skripta se može pustiti više puta.
   Tačka 8 (27.12.2026): PotvrdiPrijem iz ove skripte upisuje i knjigu; Carina_KnjigaPosebno_2026_12.sql ga zamenjuje
   (potvrda samo Promet, knjiga posebno). Ako se ova skripta pusti ponovo, posle nje ponovo pustiti i tu.
   ============================================================================================= */
SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------------------------------
   1. PotvrdiPrijem
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[PotvrdiPrijem]
    @Prijemnica int,
    @Korisnik   nvarchar(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @RN int, @Status nvarchar(10), @poruka nvarchar(2000);
    SELECT @RN = RN, @Status = RTRIM(ISNULL(Status, N'')) FROM dbo.RNCarinskoSkladistePrijemnica WHERE ID = @Prijemnica;
    IF @RN IS NULL
        THROW 51001, N'Prijemnica ne postoji.', 1;
    IF @Status = N'ZA'
    BEGIN
        SET @poruka = N'Prijemnica ' + CONVERT(nvarchar(10), @Prijemnica) + N' je već potvrđena (ZA).';
        THROW 51002, @poruka, 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.RNCarinskoPrijemnicaStavke WHERE IDNadredjena = @Prijemnica)
        THROW 51003, N'Prijemnica nema stavki.', 1;

    -- paket D: zatvoren magacinski predmet (CAR-P05) ne prima nove prijemnice
    IF COL_LENGTH('dbo.MagacinskiPredmet', 'Zatvoren') IS NOT NULL
    BEGIN
        DECLARE @zatvoren int;
        EXEC sp_executesql N'SELECT @z = COUNT(*) FROM dbo.MagacinskiPredmet WHERE RN = @rn AND Zatvoren = 1',
             N'@rn int, @z int OUTPUT', @rn = @RN, @z = @zatvoren OUTPUT;
        IF @zatvoren > 0
            THROW 51006, N'Magacinski predmet je zatvoren (primljeno = prijavljeno na C7). Za novi prijem ga prvo ponovo otvorite.', 1;
    END

    -- stavke koje bi spojevi ispod preskočili: bez polja ili bez vrste palete
    SET @poruka = STUFF((SELECT N', ' + CONVERT(nvarchar(10), ps.RB)
                                + CASE WHEN tp.ID IS NULL THEN N' (vrsta palete)' ELSE N' (polje „' + ISNULL(RTRIM(CONVERT(nvarchar(100), ps.Pozicija)), N'') + N'“)' END
                         FROM dbo.RNCarinskoPrijemnicaStavke ps
                         LEFT JOIN dbo.TipPalete tp ON tp.ID = ps.VrstaPaleta
                         WHERE ps.IDNadredjena = @Prijemnica
                           AND (tp.ID IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Skladista sk WHERE sk.Naziv = ps.Pozicija))
                         ORDER BY ps.RB FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'');
    IF @poruka IS NOT NULL
    BEGIN
        SET @poruka = N'Stavke bez polja ili vrste palete, potvrda nije moguća: RB ' + @poruka + N'.';
        THROW 51004, @poruka, 1;
    END

    -- CAR-PL01: koleta raspoređena na palete (samo za prijemnicu koja ima palete)
    IF OBJECT_ID('dbo.RNCarinskoPaleta', 'U') IS NOT NULL
    BEGIN
        DECLARE @pl nvarchar(max);
        EXEC sp_executesql N'
            IF EXISTS (SELECT 1 FROM dbo.RNCarinskoPaleta WHERE IDPrijemnice = @p)
                SET @pl = STUFF((SELECT N'', RB '' + CONVERT(nvarchar(10), s.RB) + N'': '' + CONVERT(nvarchar(20), CONVERT(int, ISNULL(r.Kol, 0)))
                                        + N'' od '' + CONVERT(nvarchar(20), CONVERT(int, s.Koleta))
                                 FROM dbo.RNCarinskoPrijemnicaStavke s
                                 OUTER APPLY (SELECT SUM(ps.Koleta) AS Kol FROM dbo.RNCarinskoPaletaStavka ps WHERE ps.IDStavke = s.ID) r
                                 WHERE s.IDNadredjena = @p AND ISNULL(r.Kol, 0) <> ISNULL(s.Koleta, 0)
                                 ORDER BY s.RB FOR XML PATH(''''), TYPE).value(''.'', ''nvarchar(max)''), 1, 2, N'''');',
            N'@p int, @pl nvarchar(max) OUTPUT', @p = @Prijemnica, @pl = @pl OUTPUT;
        IF @pl IS NOT NULL
        BEGIN
            SET @poruka = LEFT(N'Koleta nisu raspoređena na palete (Dodeli palete), potvrda nije moguća: ' + @pl, 2000);
            THROW 51005, @poruka, 1;
        END
    END

    DECLARE @ID int, @RB int, @Artikal nvarchar(500), @JM nvarchar(10), @Koleta decimal(18,2), @Bruto decimal(18,2), @Vrednost decimal(18,2),
            @Valuta nvarchar(10), @Pozicija nvarchar(100), @Paleta int, @VrstaPaleta int, @DimenzijePalete nvarchar(100), @SifraArtikla int,
            @PDV decimal(18,2), @Carina decimal(18,2), @Naimenovanje nvarchar(100), @DatumSmestanja datetime, @SmestajniDokument nvarchar(100),
            @VrstaRobe nvarchar(500), @Napomena nvarchar(500), @Posiljalac int, @Faktura nvarchar(100), @CRM nvarchar(100), @VlasnikRobe int,
            @Mbr int, @Kontejner nvarchar(20);
    DECLARE @kor nvarchar(20) = ISNULL(NULLIF(LTRIM(RTRIM(@Korisnik)), N''), N'test');

    BEGIN TRAN;
        DECLARE @IDPom int = (SELECT ISNULL(MAX(ID) + 1, 1) FROM dbo.MagacinskaKnjigaCarinska WITH (UPDLOCK, HOLDLOCK));
        DECLARE @IDPromet int = (SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.Promet WITH (UPDLOCK, HOLDLOCK));
        DECLARE @PrStDokumenta int = (SELECT ISNULL(MAX(PrStDokumenta), 0) + 1 FROM dbo.Promet WITH (UPDLOCK, HOLDLOCK));

        DECLARE db_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT ps.ID, RB, ps.Naziv, JM, Koleta, Bruto, Vrednost, Valuta, Skladista.ID AS Pozicija, Paleta, VrstaPaleta, Dimenzije, NHM, PDV, Carina,
                   Naimenovanje, p.Datum, p.SmestajniDokument, VrstaRobe, ps.Napomena, p.Posiljalac, Faktura, CRM, VlasnikRobe, MagacinskiBroj,
                   RadniNalogSkladista.BrojKontejneraPrijem
            FROM dbo.RNCarinskoPrijemnicaStavke ps
            INNER JOIN dbo.TipPalete ON ps.VrstaPaleta = TipPalete.ID
            INNER JOIN dbo.RNCarinskoSkladistePrijemnica AS p ON ps.IDNadredjena = p.ID
            INNER JOIN dbo.RadniNalogSkladista ON p.RN = RadniNalogSkladista.ID
            INNER JOIN dbo.Skladista ON ps.Pozicija = Skladista.Naziv
            WHERE ps.IDNadredjena = @Prijemnica;
        OPEN db_cursor;
        FETCH NEXT FROM db_cursor INTO @ID, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete,
            @SifraArtikla, @PDV, @Carina, @Naimenovanje, @DatumSmestanja, @SmestajniDokument, @VrstaRobe, @Napomena, @Posiljalac, @Faktura, @CRM,
            @VlasnikRobe, @Mbr, @Kontejner;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            INSERT INTO dbo.Promet (Id, DatumTransakcije, VrstaDokumenta, PrStDokumenta, PrSifVrstePrometa, PrPrimKol, PrIzdKol, SkladisteU, LokacijaU,
                                    SkladisteIz, LokacijaIz, PrOznSled, Datum, Korisnik, BrojKontejnera, Zatvoren, SredstvoRada, Zaposleni, DatumRasporeda,
                                    Postojao, PredhodniStatus, JedinicaMere, Lot, NalogID, MpSifra, Skladisteno, Tip, MagacinskiBroj, IDSaDokumenta)
            VALUES (@IDPromet, GETDATE(), 'PRI', @PrStDokumenta, 'CPR', @Koleta, 0, @Pozicija, 1, 0, 0, @Naimenovanje, GETDATE(), @kor, @Kontejner, 0, 0, 0,
                    GETDATE(), 0, 0, @JM, @Naimenovanje, @Prijemnica, @SifraArtikla, 1, 0, @Mbr, @ID);

            INSERT INTO dbo.MagacinskaKnjigaCarinska (ID, RB, Artikal, JM, Koleta, Bruto, Vrednost, Valuta, Pozicija, Paleta, VrstaPaleta, DimenzijePalete,
                                                      SifraArtikla, PDV, Carina, Naimenovanje, DatumSmestanja, SmestajniDokument, VrstaRobe, Napomena,
                                                      Posiljalac, Faktura, Crm, NerazduzenoKoleta, NerazduzenoPaleta, NerazduzenaTezina, OstatakValute,
                                                      Vlasnik, Mbr, TrgovackiNazivRobe)
            VALUES (@IDPom, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete, @SifraArtikla,
                    @PDV, @Carina, @Naimenovanje, @DatumSmestanja, @SmestajniDokument, @VrstaRobe, @Napomena, @Posiljalac, @Faktura, @CRM, @Koleta,
                    @Paleta, @Bruto, @Vrednost, @VlasnikRobe, @Mbr, @Artikal);

            SET @IDPromet = @IDPromet + 1;
            FETCH NEXT FROM db_cursor INTO @ID, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete,
                @SifraArtikla, @PDV, @Carina, @Naimenovanje, @DatumSmestanja, @SmestajniDokument, @VrstaRobe, @Napomena, @Posiljalac, @Faktura, @CRM,
                @VlasnikRobe, @Mbr, @Kontejner;
        END
        CLOSE db_cursor;
        DEALLOCATE db_cursor;

        -- statusi na kraju: ZA znači da su promet i knjiga upisani
        UPDATE dbo.RadniNalogSkladista SET Status = 'ZAVRŠEN' WHERE ID = @RN;
        UPDATE dbo.RNCarinskoSkladistePrijemnica SET Status = 'ZA' WHERE ID = @Prijemnica;
        UPDATE dbo.RNCarinskoSkladisteRukovalac SET Status = 'ZA' WHERE Prijemnica = @Prijemnica AND Postupak = 1;
    COMMIT;
END
GO

/* ---------------------------------------------------------------------------------------------
   2. PotvrdiOtpremu
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[PotvrdiOtpremu]
    @Otpremnica int,
    @Korisnik   nvarchar(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @RN int, @Status nvarchar(10), @poruka nvarchar(2000);
    SELECT @RN = RN, @Status = RTRIM(ISNULL(Status, N'')) FROM dbo.RNCarinskoSkladisteOtpremnica WHERE ID = @Otpremnica;
    IF @RN IS NULL
        THROW 51011, N'Otpremnica ne postoji.', 1;
    IF @Status = N'ZA'
    BEGIN
        SET @poruka = N'Otpremnica ' + CONVERT(nvarchar(10), @Otpremnica) + N' je već potvrđena (ZA).';
        THROW 51012, @poruka, 1;
    END
    IF NOT EXISTS (SELECT 1 FROM dbo.RNCarinskoSkladisteOtpremnicaStavke WHERE IDNadredjena = @Otpremnica)
        THROW 51013, N'Otpremnica nema stavki.', 1;

    SET @poruka = STUFF((SELECT N', ' + CONVERT(nvarchar(10), os.RB)
                                + CASE WHEN tp.ID IS NULL THEN N' (vrsta palete)' ELSE N' (polje „' + ISNULL(RTRIM(CONVERT(nvarchar(100), os.Pozicija)), N'') + N'“)' END
                         FROM dbo.RNCarinskoSkladisteOtpremnicaStavke os
                         LEFT JOIN dbo.TipPalete tp ON tp.ID = os.VrstaPaleta
                         WHERE os.IDNadredjena = @Otpremnica
                           AND (tp.ID IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Skladista sk WHERE sk.Naziv = os.Pozicija))
                         ORDER BY os.RB FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'');
    IF @poruka IS NOT NULL
    BEGIN
        SET @poruka = N'Stavke bez polja ili vrste palete, potvrda nije moguća: RB ' + @poruka + N'.';
        THROW 51014, @poruka, 1;
    END

    DECLARE @ID int, @RB int, @Artikal nvarchar(500), @JM nvarchar(10), @Koleta decimal(18,2), @Bruto decimal(18,2), @Vrednost decimal(18,2),
            @Valuta nvarchar(10), @Pozicija nvarchar(100), @Paleta int, @VrstaPaleta int, @DimenzijePalete nvarchar(100), @SifraArtikla int,
            @PDV decimal(18,2), @Carina decimal(18,2), @Naimenovanje nvarchar(100), @DatumOtpreme datetime, @VrstaRobe nvarchar(500),
            @Napomena nvarchar(500), @VlasnikRobe int, @Mbr int, @Kontejner nvarchar(20);
    DECLARE @kor nvarchar(20) = ISNULL(NULLIF(LTRIM(RTRIM(@Korisnik)), N''), N'test');

    BEGIN TRAN;
        DECLARE @IDPromet int = (SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.Promet WITH (UPDLOCK, HOLDLOCK));
        DECLARE @PrStDokumenta int = (SELECT ISNULL(MAX(PrStDokumenta), 0) + 1 FROM dbo.Promet WITH (UPDLOCK, HOLDLOCK));

        DECLARE db_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT os.ID, RB, os.Naziv, JM, Koleta, Bruto, Vrednost, Valuta, Skladista.ID AS Pozicija, Paleta, VrstaPaleta, Dimenzije, NHM, PDV, Carina,
                   Naimenovanje, o.DatumOtpreme, VrstaRobe, os.Napomena, VlasnikRobe, MagacinskiBroj, RadniNalogSkladista.BrojKontejneraOtprema
            FROM dbo.RNCarinskoSkladisteOtpremnicaStavke os
            INNER JOIN dbo.TipPalete ON os.VrstaPaleta = TipPalete.ID
            INNER JOIN dbo.RNCarinskoSkladisteOtpremnica AS o ON os.IDNadredjena = o.ID
            INNER JOIN dbo.RadniNalogSkladista ON o.RN = RadniNalogSkladista.ID
            INNER JOIN dbo.Skladista ON os.Pozicija = Skladista.Naziv
            WHERE os.IDNadredjena = @Otpremnica;
        OPEN db_cursor;
        FETCH NEXT FROM db_cursor INTO @ID, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete,
            @SifraArtikla, @PDV, @Carina, @Naimenovanje, @DatumOtpreme, @VrstaRobe, @Napomena, @VlasnikRobe, @Mbr, @Kontejner;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            INSERT INTO dbo.Promet (ID, DatumTransakcije, VrstaDokumenta, PrStDokumenta, PrSifVrstePrometa, PrPrimKol, PrIzdKol, SkladisteU, LokacijaU,
                                    SkladisteIz, LokacijaIz, PrOznSled, Datum, Korisnik, BrojKontejnera, Zatvoren, DatumOtpreme, BrojOtpremnice,
                                    SredstvoRada, Zaposleni, DatumRasporeda, Postojao, PredhodniStatus, JedinicaMere, Lot, NalogID, MpSifra, Skladisteno,
                                    Tip, MagacinskiBroj, IdSaDokumenta)
            VALUES (@IDPromet, GETDATE(), 'OTP', @PrStDokumenta, 'COT', 0, @Koleta, 0, 0, @Pozicija, 1, @Naimenovanje, GETDATE(), @kor, @Kontejner, 0,
                    @DatumOtpreme, @Otpremnica, 0, 0, GETDATE(), 0, 0, @JM, @Naimenovanje, @Otpremnica, @SifraArtikla, 1, 0, @Mbr, @ID);

            SET @IDPromet = @IDPromet + 1;
            FETCH NEXT FROM db_cursor INTO @ID, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete,
                @SifraArtikla, @PDV, @Carina, @Naimenovanje, @DatumOtpreme, @VrstaRobe, @Napomena, @VlasnikRobe, @Mbr, @Kontejner;
        END
        CLOSE db_cursor;
        DEALLOCATE db_cursor;

        UPDATE dbo.RadniNalogSkladista SET Status = 'ZAVRŠEN' WHERE ID = @RN;
        UPDATE dbo.RNCarinskoSkladisteOtpremnica SET Status = 'ZA' WHERE ID = @Otpremnica;
        UPDATE dbo.RNCarinskoSkladisteRukovalac SET Status = 'ZA' WHERE Prijemnica = @Otpremnica AND Postupak = 2;
        DELETE FROM dbo.RNCarinskoSkladisteOtpremaStavkePom WHERE IDNadredjena = @RN;
    COMMIT;
END
GO

/* ---------------------------------------------------------------------------------------------
   3. CAR-PL07: najviše koleta po vrsti palete
   --------------------------------------------------------------------------------------------- */
IF COL_LENGTH('dbo.TipPalete', 'MaxKoleta') IS NULL
    ALTER TABLE dbo.TipPalete ADD MaxKoleta int NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_TipPalete_MaxKoleta')
    ALTER TABLE dbo.TipPalete ADD CONSTRAINT CK_TipPalete_MaxKoleta CHECK (MaxKoleta IS NULL OR MaxKoleta > 0);
GO
IF OBJECT_ID('dbo.sp_Palete_Preracunaj', 'P') IS NOT NULL
EXEC (N'
-- Stavka: Paleta = broj paleta, VrstaPaleta = vrsta sa najviše koleta (ostaje stara ako stavka nema paleta).
-- CAR-PL07: paleta prijemnice ne sme imati više koleta od TipPalete.MaxKoleta svoje vrste (greška poništava izmenu,
-- jer svi pozivaoci rade u transakciji sa XACT_ABORT).
CREATE OR ALTER PROCEDURE dbo.sp_Palete_Preracunaj
    @IDPrijemnice int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @preko nvarchar(2000) = STUFF((
        SELECT TOP 10 N'', '' + CONVERT(nvarchar(20), p.BrojPalete) + N'' ('' + RTRIM(tp.Naziv) + N'': ''
               + CONVERT(nvarchar(10), SUM(ps.Koleta)) + N'' od najviše '' + CONVERT(nvarchar(10), tp.MaxKoleta) + N'')''
        FROM dbo.RNCarinskoPaleta p
        JOIN dbo.TipPalete tp ON tp.ID = p.VrstaPaleta AND tp.MaxKoleta IS NOT NULL
        JOIN dbo.RNCarinskoPaletaStavka ps ON ps.IDPalete = p.ID
        WHERE p.IDPrijemnice = @IDPrijemnice
        GROUP BY p.BrojPalete, tp.Naziv, tp.MaxKoleta
        HAVING SUM(ps.Koleta) > tp.MaxKoleta
        ORDER BY p.BrojPalete
        FOR XML PATH(''''), TYPE).value(''.'', ''nvarchar(max)''), 1, 2, N'''');
    IF @preko IS NOT NULL
    BEGIN
        SET @preko = N''Paleta ima više koleta nego što dozvoljava njena vrsta (CAR-PL07): '' + @preko + N''. Izmena nije sačuvana.'';
        THROW 51021, @preko, 1;
    END

    UPDATE s
    SET Paleta = (SELECT COUNT(*) FROM dbo.RNCarinskoPaletaStavka ps WHERE ps.IDStavke = s.ID),
        VrstaPaleta = ISNULL((SELECT TOP 1 p.VrstaPaleta
                              FROM dbo.RNCarinskoPaletaStavka ps
                              JOIN dbo.RNCarinskoPaleta p ON p.ID = ps.IDPalete
                              WHERE ps.IDStavke = s.ID
                              GROUP BY p.VrstaPaleta
                              ORDER BY SUM(ps.Koleta) DESC, p.VrstaPaleta), s.VrstaPaleta)
    FROM dbo.RNCarinskoPrijemnicaStavke s
    WHERE s.IDNadredjena = @IDPrijemnice;

    -- CAR-PP06: polje stavke = polje njenih paleta sa najviše koleta stavke (kod jednakih: polje palete sa
    -- najmanjim brojem); stavka čije palete nemaju polje -> prazno; stavka bez paleta se ne dira
    UPDATE s
    SET Pozicija = ISNULL((SELECT TOP 1 RTRIM(CONVERT(nvarchar(200), sk.Naziv))
                           FROM dbo.RNCarinskoPaletaStavka ps
                           JOIN dbo.RNCarinskoPaleta p ON p.ID = ps.IDPalete
                           JOIN dbo.Skladista sk ON sk.ID = p.IDSkladista
                           WHERE ps.IDStavke = s.ID
                           GROUP BY p.IDSkladista, sk.Naziv
                           ORDER BY SUM(ps.Koleta) DESC, MIN(p.BrojPalete)), N'''')
    FROM dbo.RNCarinskoPrijemnicaStavke s
    WHERE s.IDNadredjena = @IDPrijemnice
      AND EXISTS (SELECT 1 FROM dbo.RNCarinskoPaletaStavka ps WHERE ps.IDStavke = s.ID);
END');
GO
PRINT 'Paket A: PotvrdiPrijem, PotvrdiOtpremu, TipPalete.MaxKoleta i sp_Palete_Preracunaj su spremni.';
GO
