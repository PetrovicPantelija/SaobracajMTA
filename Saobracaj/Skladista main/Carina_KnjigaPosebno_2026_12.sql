/* =============================================================================================
   Carinsko skladište: potvrda prijemnice i magacinska knjiga su odvojeni (tačka 8, 27.12.2026).

   Ranije je PotvrdiPrijem u jednoj transakciji upisivao i Promet i magacinsku knjigu (MagacinskaKnjigaCarinska),
   pa prijemnica bez broja C7 nije mogla da se potvrdi, iako je roba fizički primljena.

   Sada:
   1. PotvrdiPrijem upisuje samo Promet (lager) i postavlja status ZA. Magacinski predmet nije uslov za potvrdu.
   2. dbo.sp_PrijemnicaUKnjigu upisuje prijemnicu u magacinsku knjigu kad je potvrđena (ZA) i kad je magacinski
      predmet naloga popunjen: magacinski broj, vlasnik robe, skladište, koleta, neto, bruto, broj C7.
      Provera predmeta se isključuje podešavanjem Carina.MP.ObaveznoZaPotvrdu = 0 (knjiga se tada upisuje pri potvrdi).
      Poziva se automatski:
        - na kraju PotvrdiPrijem: ako je predmet već popunjen, knjiga se upisuje odmah, posle prometa;
        - iz programa posle Snimi prijemnice i Snimi naloga za prijem (dbo.sp_NalogUKnjigu: sve potvrđene, a neupisane
          prijemnice naloga), pa roba ulazi u knjigu čim se unese broj C7.
      Upis u knjigu je isti kao ranije (iste kolone i vrednosti, svi redovi jedne prijemnice imaju isti ID). Jedina
      razlika: kad prijemnica nema broj C7, uzima se broj sa magacinskog predmeta naloga.
   3. RNCarinskoSkladistePrijemnica.DatumKnjige i KorisnikKnjige: kada i ko je upisao prijemnicu u knjigu (NULL = nije).
      Prijemnice koje su već ZA upisala je stara potvrda, pa pri dodavanju kolona dobijaju DatumKnjige = Datum.
   4. sp_CarinskaKnjiga (ekran Magacinska knjiga) prikazuje usklađištenje tek kad je prijemnica upisana u knjigu.
      Lager, otprema, Kartica prometa i Pregled nerazduženih C7 i dalje gledaju samo status ZA.

   Pustiti posle Carina_PaketD_RokZatvaranje_2026_12.sql, Carina_PaketA_Potvrda_Palete_2026_12.sql i
   Carina_Knjiga_2026_11.sql. Ako se neka od njih kasnije pusti ponovo, posle nje ponovo pustiti i ovu.
   Skripta se može pustiti više puta.
   ============================================================================================= */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------------------------------------
   1. Kolone na prijemnici
   --------------------------------------------------------------------------------------------- */
IF COL_LENGTH('dbo.RNCarinskoSkladistePrijemnica', 'DatumKnjige') IS NULL
BEGIN
    ALTER TABLE dbo.RNCarinskoSkladistePrijemnica ADD DatumKnjige datetime NULL, KorisnikKnjige nvarchar(20) NULL;
    -- samo pri dodavanju kolona: ZA prijemnice je stara potvrda već upisala u knjigu
    EXEC (N'UPDATE dbo.RNCarinskoSkladistePrijemnica SET DatumKnjige = ISNULL(Datum, GETDATE()) WHERE RTRIM(Status) = N''ZA'';');
    PRINT 'Dodate kolone DatumKnjige i KorisnikKnjige; potvrđene prijemnice su označene kao upisane u knjigu.';
END
GO

/* ---------------------------------------------------------------------------------------------
   2. Upis jedne prijemnice u magacinsku knjigu
      @Upisana = 1 kad je prijemnica upisana ovim pozivom. Kad nije, @Nedostaje kaže zašto
      ('' kad je već bila upisana).
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.sp_PrijemnicaUKnjigu
    @Prijemnica int,
    @Korisnik   nvarchar(20)  = NULL,
    @Upisana    bit           = 0    OUTPUT,
    @Nedostaje  nvarchar(500) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Upisana = 0;
    SET @Nedostaje = N'';

    DECLARE @RN int, @Status nvarchar(10), @DatumKnjige datetime;
    SELECT @RN = RN, @Status = RTRIM(ISNULL(Status, N'')), @DatumKnjige = DatumKnjige
    FROM dbo.RNCarinskoSkladistePrijemnica WHERE ID = @Prijemnica;
    IF @RN IS NULL
    BEGIN
        SET @Nedostaje = N'prijemnica ne postoji';
        RETURN;
    END
    IF @Status <> N'ZA'
    BEGIN
        SET @Nedostaje = N'prijemnica nije potvrđena';
        RETURN;
    END
    IF @DatumKnjige IS NOT NULL
        RETURN;

    -- magacinski predmet (ista polja kao ranija provera pri potvrdi u programu; valuta i vrednost nisu uslov)
    DECLARE @proveri bit = 1, @v nvarchar(100);
    IF OBJECT_ID('dbo.Podesavanja', 'U') IS NOT NULL
    BEGIN
        EXEC sp_executesql N'SELECT @v = LTRIM(RTRIM(CONVERT(nvarchar(100), Vrednost))) FROM dbo.Podesavanja WHERE Kljuc = N''Carina.MP.ObaveznoZaPotvrdu''',
             N'@v nvarchar(100) OUTPUT', @v = @v OUTPUT;
        IF @v = N'0'
            SET @proveri = 0;
    END
    IF @proveri = 1
    BEGIN
        -- koleta, neto i bruto: sa predmeta, a dok ih nalog nije upisao, zbir naimenovanja
        SELECT TOP 1 @Nedostaje =
                 CASE WHEN ISNULL(mp.MB, 0) > 0 THEN N'' ELSE N', magacinski broj' END
               + CASE WHEN ISNULL(mp.VlasnikRobe, 0) > 0 THEN N'' ELSE N', vlasnik robe' END
               + CASE WHEN NULLIF(LTRIM(RTRIM(mp.SifraSkladista)), N'') IS NOT NULL THEN N'' ELSE N', skladište' END
               + CASE WHEN ISNULL(NULLIF(mp.Koleta, 0), z.Koleta) > 0 THEN N'' ELSE N', koleta' END
               + CASE WHEN ISNULL(NULLIF(mp.Neto, 0), z.Neto) > 0 THEN N'' ELSE N', neto' END
               + CASE WHEN ISNULL(NULLIF(mp.Bruto, 0), z.Bruto) > 0 THEN N'' ELSE N', bruto' END
               + CASE WHEN NULLIF(LTRIM(RTRIM(mp.BrojJCI)), N'') IS NOT NULL THEN N'' ELSE N', broj C7' END
        FROM dbo.MagacinskiPredmet mp
        OUTER APPLY (SELECT SUM(s.Koleta) AS Koleta, SUM(s.Neto) AS Neto, SUM(s.Bruto) AS Bruto
                     FROM dbo.RNCarinskoStavke s WHERE s.IDNadredjena = mp.ID) z
        WHERE mp.RN = @RN
        ORDER BY mp.ID;
        IF @@ROWCOUNT = 0
            SET @Nedostaje = N', magacinski predmet nije otvoren';
        IF @Nedostaje <> N''
        BEGIN
            SET @Nedostaje = STUFF(@Nedostaje, 1, 2, N'');
            RETURN;
        END
    END

    DECLARE @ID int, @RB int, @Artikal nvarchar(500), @JM nvarchar(10), @Koleta decimal(18,2), @Bruto decimal(18,2), @Vrednost decimal(18,2),
            @Valuta nvarchar(10), @Pozicija nvarchar(100), @Paleta int, @VrstaPaleta int, @DimenzijePalete nvarchar(100), @SifraArtikla int,
            @PDV decimal(18,2), @Carina decimal(18,2), @Naimenovanje nvarchar(100), @DatumSmestanja datetime, @SmestajniDokument nvarchar(100),
            @VrstaRobe nvarchar(500), @Napomena nvarchar(500), @Posiljalac int, @Faktura nvarchar(100), @CRM nvarchar(100), @VlasnikRobe int,
            @Mbr int, @Kontejner nvarchar(20);
    DECLARE @kor nvarchar(20) = ISNULL(NULLIF(LTRIM(RTRIM(@Korisnik)), N''), N'test');

    BEGIN TRAN;
        -- ponovo pod zaključavanjem: potvrda i Snimi istovremeno ne smeju dvaput upisati istu prijemnicu
        IF EXISTS (SELECT 1 FROM dbo.RNCarinskoSkladistePrijemnica WITH (UPDLOCK, HOLDLOCK)
                   WHERE ID = @Prijemnica AND RTRIM(Status) = N'ZA' AND DatumKnjige IS NULL)
        BEGIN
            DECLARE @IDPom int = (SELECT ISNULL(MAX(ID) + 1, 1) FROM dbo.MagacinskaKnjigaCarinska WITH (UPDLOCK, HOLDLOCK));

            DECLARE db_cursor CURSOR LOCAL FAST_FORWARD FOR
                SELECT ps.ID, RB, ps.Naziv, JM, Koleta, Bruto, Vrednost, Valuta, Skladista.ID AS Pozicija, Paleta, VrstaPaleta, Dimenzije, NHM, PDV, Carina,
                       Naimenovanje, p.Datum, ISNULL(NULLIF(RTRIM(p.SmestajniDokument), N''), mpc.BrojJCI), VrstaRobe, ps.Napomena, p.Posiljalac,
                       Faktura, CRM, VlasnikRobe, MagacinskiBroj, RadniNalogSkladista.BrojKontejneraPrijem
                FROM dbo.RNCarinskoPrijemnicaStavke ps
                INNER JOIN dbo.TipPalete ON ps.VrstaPaleta = TipPalete.ID
                INNER JOIN dbo.RNCarinskoSkladistePrijemnica AS p ON ps.IDNadredjena = p.ID
                INNER JOIN dbo.RadniNalogSkladista ON p.RN = RadniNalogSkladista.ID
                INNER JOIN dbo.Skladista ON ps.Pozicija = Skladista.Naziv
                OUTER APPLY (SELECT TOP 1 NULLIF(RTRIM(m.BrojJCI), N'') AS BrojJCI
                             FROM dbo.MagacinskiPredmet m WHERE m.RN = p.RN ORDER BY m.ID) mpc
                WHERE ps.IDNadredjena = @Prijemnica;
            OPEN db_cursor;
            FETCH NEXT FROM db_cursor INTO @ID, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete,
                @SifraArtikla, @PDV, @Carina, @Naimenovanje, @DatumSmestanja, @SmestajniDokument, @VrstaRobe, @Napomena, @Posiljalac, @Faktura, @CRM,
                @VlasnikRobe, @Mbr, @Kontejner;
            WHILE @@FETCH_STATUS = 0
            BEGIN
                INSERT INTO dbo.MagacinskaKnjigaCarinska (ID, RB, Artikal, JM, Koleta, Bruto, Vrednost, Valuta, Pozicija, Paleta, VrstaPaleta, DimenzijePalete,
                                                          SifraArtikla, PDV, Carina, Naimenovanje, DatumSmestanja, SmestajniDokument, VrstaRobe, Napomena,
                                                          Posiljalac, Faktura, Crm, NerazduzenoKoleta, NerazduzenoPaleta, NerazduzenaTezina, OstatakValute,
                                                          Vlasnik, Mbr, TrgovackiNazivRobe)
                VALUES (@IDPom, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete, @SifraArtikla,
                        @PDV, @Carina, @Naimenovanje, @DatumSmestanja, @SmestajniDokument, @VrstaRobe, @Napomena, @Posiljalac, @Faktura, @CRM, @Koleta,
                        @Paleta, @Bruto, @Vrednost, @VlasnikRobe, @Mbr, @Artikal);

                FETCH NEXT FROM db_cursor INTO @ID, @RB, @Artikal, @JM, @Koleta, @Bruto, @Vrednost, @Valuta, @Pozicija, @Paleta, @VrstaPaleta, @DimenzijePalete,
                    @SifraArtikla, @PDV, @Carina, @Naimenovanje, @DatumSmestanja, @SmestajniDokument, @VrstaRobe, @Napomena, @Posiljalac, @Faktura, @CRM,
                    @VlasnikRobe, @Mbr, @Kontejner;
            END
            CLOSE db_cursor;
            DEALLOCATE db_cursor;

            UPDATE dbo.RNCarinskoSkladistePrijemnica SET DatumKnjige = GETDATE(), KorisnikKnjige = @kor WHERE ID = @Prijemnica;
            SET @Upisana = 1;
        END
    COMMIT;
END
GO

/* ---------------------------------------------------------------------------------------------
   3. Upis svih potvrđenih, a neupisanih prijemnica jednog naloga (program poziva posle Snimi)
      Vraća red za svaku takvu prijemnicu: Prijemnica, Upisana, Nedostaje.
   --------------------------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.sp_NalogUKnjigu
    @RN       int,
    @Korisnik nvarchar(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @r TABLE (Prijemnica int, Upisana bit, Nedostaje nvarchar(500));
    DECLARE @p int, @u bit, @n nvarchar(500);

    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT ID FROM dbo.RNCarinskoSkladistePrijemnica
        WHERE RN = @RN AND RTRIM(Status) = N'ZA' AND DatumKnjige IS NULL
        ORDER BY ID;
    OPEN c;
    FETCH NEXT FROM c INTO @p;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @u = 0;
        SET @n = N'';
        EXEC dbo.sp_PrijemnicaUKnjigu @p, @Korisnik, @u OUTPUT, @n OUTPUT;
        INSERT INTO @r (Prijemnica, Upisana, Nedostaje) VALUES (@p, @u, @n);
        FETCH NEXT FROM c INTO @p;
    END
    CLOSE c;
    DEALLOCATE c;

    SELECT Prijemnica, Upisana, Nedostaje FROM @r ORDER BY Prijemnica;
END
GO

/* ---------------------------------------------------------------------------------------------
   4. PotvrdiPrijem: samo Promet i status ZA, pa pokušaj upisa u knjigu
      Provere i upis u Promet su isti kao u Carina_PaketA_Potvrda_Palete_2026_12.sql.
      Na kraju vraća jedan red: UKnjizi (1 = prijemnica je u knjizi), Nedostaje (zašto nije).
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

    DECLARE @ID int, @Koleta decimal(18,2), @Pozicija nvarchar(100), @SifraArtikla int, @Naimenovanje nvarchar(100), @JM nvarchar(10),
            @Mbr int, @Kontejner nvarchar(20);
    DECLARE @kor nvarchar(20) = ISNULL(NULLIF(LTRIM(RTRIM(@Korisnik)), N''), N'test');

    BEGIN TRAN;
        DECLARE @IDPromet int = (SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.Promet WITH (UPDLOCK, HOLDLOCK));
        DECLARE @PrStDokumenta int = (SELECT ISNULL(MAX(PrStDokumenta), 0) + 1 FROM dbo.Promet WITH (UPDLOCK, HOLDLOCK));

        DECLARE db_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT ps.ID, JM, Koleta, Skladista.ID AS Pozicija, NHM, Naimenovanje, MagacinskiBroj, RadniNalogSkladista.BrojKontejneraPrijem
            FROM dbo.RNCarinskoPrijemnicaStavke ps
            INNER JOIN dbo.TipPalete ON ps.VrstaPaleta = TipPalete.ID
            INNER JOIN dbo.RNCarinskoSkladistePrijemnica AS p ON ps.IDNadredjena = p.ID
            INNER JOIN dbo.RadniNalogSkladista ON p.RN = RadniNalogSkladista.ID
            INNER JOIN dbo.Skladista ON ps.Pozicija = Skladista.Naziv
            WHERE ps.IDNadredjena = @Prijemnica;
        OPEN db_cursor;
        FETCH NEXT FROM db_cursor INTO @ID, @JM, @Koleta, @Pozicija, @SifraArtikla, @Naimenovanje, @Mbr, @Kontejner;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            INSERT INTO dbo.Promet (Id, DatumTransakcije, VrstaDokumenta, PrStDokumenta, PrSifVrstePrometa, PrPrimKol, PrIzdKol, SkladisteU, LokacijaU,
                                    SkladisteIz, LokacijaIz, PrOznSled, Datum, Korisnik, BrojKontejnera, Zatvoren, SredstvoRada, Zaposleni, DatumRasporeda,
                                    Postojao, PredhodniStatus, JedinicaMere, Lot, NalogID, MpSifra, Skladisteno, Tip, MagacinskiBroj, IDSaDokumenta)
            VALUES (@IDPromet, GETDATE(), 'PRI', @PrStDokumenta, 'CPR', @Koleta, 0, @Pozicija, 1, 0, 0, @Naimenovanje, GETDATE(), @kor, @Kontejner, 0, 0, 0,
                    GETDATE(), 0, 0, @JM, @Naimenovanje, @Prijemnica, @SifraArtikla, 1, 0, @Mbr, @ID);

            SET @IDPromet = @IDPromet + 1;
            FETCH NEXT FROM db_cursor INTO @ID, @JM, @Koleta, @Pozicija, @SifraArtikla, @Naimenovanje, @Mbr, @Kontejner;
        END
        CLOSE db_cursor;
        DEALLOCATE db_cursor;

        -- statusi na kraju: ZA znači da je promet upisan (knjiga se upisuje posebno, ispod)
        UPDATE dbo.RadniNalogSkladista SET Status = 'ZAVRŠEN' WHERE ID = @RN;
        UPDATE dbo.RNCarinskoSkladistePrijemnica SET Status = 'ZA' WHERE ID = @Prijemnica;
        UPDATE dbo.RNCarinskoSkladisteRukovalac SET Status = 'ZA' WHERE Prijemnica = @Prijemnica AND Postupak = 1;
    COMMIT;

    -- magacinska knjiga posebno: greška pri upisu u knjigu ne poništava potvrdu i promet
    DECLARE @UKnjigu bit = 0, @Nedostaje nvarchar(500) = N'';
    BEGIN TRY
        EXEC dbo.sp_PrijemnicaUKnjigu @Prijemnica, @Korisnik, @UKnjigu OUTPUT, @Nedostaje OUTPUT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK;
        SET @Nedostaje = LEFT(N'greška pri upisu u knjigu: ' + ERROR_MESSAGE(), 500);
    END CATCH

    SELECT CONVERT(bit, CASE WHEN EXISTS (SELECT 1 FROM dbo.RNCarinskoSkladistePrijemnica WHERE ID = @Prijemnica AND DatumKnjige IS NOT NULL)
                             THEN 1 ELSE 0 END) AS UKnjizi,
           ISNULL(@Nedostaje, N'') AS Nedostaje;
END
GO

/* ---------------------------------------------------------------------------------------------
   5. sp_CarinskaKnjiga: usklađištenje tek kad je prijemnica upisana u knjigu
      Menja se samo uslov prijemnice u tekstu postojeće procedure (Carina_Knjiga_2026_11.sql).
   --------------------------------------------------------------------------------------------- */
DECLARE @def nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID('dbo.sp_CarinskaKnjiga'));
DECLARE @staro nvarchar(100) = N'p.Status = ''ZA'')';
IF @def IS NULL
    PRINT 'sp_CarinskaKnjiga ne postoji (Carina_Knjiga_2026_11.sql nije puštena): preskočeno.';
ELSE IF CHARINDEX(N'DatumKnjige', @def) > 0
    PRINT 'sp_CarinskaKnjiga već čita DatumKnjige.';
ELSE IF CHARINDEX(@staro, @def) = 0
    RAISERROR(N'GREŠKA: u sp_CarinskaKnjiga nije nađen uslov p.Status = ''ZA''); procedura nije menjana, javiti programeru.', 16, 1);
ELSE
BEGIN
    SET @def = REPLACE(@def, @staro, N'p.Status = ''ZA'' AND p.DatumKnjige IS NOT NULL)');
    IF CHARINDEX(N'CREATE OR ALTER', @def) = 0
        SET @def = STUFF(@def, CHARINDEX(N'CREATE', @def), LEN(N'CREATE'), N'ALTER');
    EXEC (@def);
    PRINT 'sp_CarinskaKnjiga: usklađištenje samo za prijemnice upisane u knjigu.';
END
GO

PRINT 'Tačka 8: potvrda prijemnice (Promet) i magacinska knjiga su odvojeni.';
GO
