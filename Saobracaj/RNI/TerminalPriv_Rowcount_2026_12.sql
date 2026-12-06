-- PRODUKCIJA (decembar 2026), ITR-19: updTerminalPriv javlja grešku kad zapis više ne postoji.
-- Ako je drugi korisnik u međuvremenu arhivirao ili obrisao zapis, izmena je ranije prolazila bez greške, a pokreti
-- brodaru su se upisivali sa praznim starim datumima. Sada procedura posle UPDATE proverava @@ROWCOUNT i javlja grešku;
-- program tada poništava transakciju i prikazuje poruku.
-- Skripta menja tekst postojeće procedure (koja god verzija je puštena) i ne dira ništa drugo.
-- Može se pustiti više puta. Pre pokretanja izabrati produkcionu bazu.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @Def nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID('dbo.updTerminalPriv'));
DECLARE @Nl nvarchar(2) = NCHAR(13) + NCHAR(10);

IF @Def IS NULL
BEGIN
    RAISERROR(N'Procedura dbo.updTerminalPriv ne postoji: prvo pustiti TerminalPriv_VozacTekst_Vracanje_2026_11.sql.', 16, 1);
    RETURN;
END

IF CHARINDEX(N'ITR-19', @Def) > 0
BEGIN
    PRINT N'Provera ITR-19 je već u proceduri, ništa nije menjano.';
    RETURN;
END

-- mesto: prvi "WHERE ID = @ID;" posle "UPDATE dbo.TerminalPriv"
DECLARE @PosUpdate int = CHARINDEX(N'UPDATE dbo.TerminalPriv', @Def);
DECLARE @PosWhere int = CASE WHEN @PosUpdate > 0 THEN CHARINDEX(N'WHERE ID = @ID;', @Def, @PosUpdate) ELSE 0 END;
DECLARE @PosCreate int = CHARINDEX(N'CREATE PROCEDURE', @Def);

IF @PosWhere = 0 OR @PosCreate = 0
BEGIN
    RAISERROR(N'Tekst procedure dbo.updTerminalPriv nije očekivan (nema UPDATE dbo.TerminalPriv ... WHERE ID = @ID;). Ništa nije menjano.', 16, 1);
    RETURN;
END

DECLARE @Provera nvarchar(max) =
      @Nl + N'    -- ITR-19: zapis je u međuvremenu arhiviran ili obrisan (drugi korisnik); bez ove provere izmena prolazi bez greške,'
    + @Nl + N'    -- a pokreti brodaru se upisuju sa praznim starim datumima'
    + @Nl + N'    IF @@ROWCOUNT = 0'
    + @Nl + N'    BEGIN'
    + @Nl + N'        RAISERROR(N''Zapis %d više ne postoji u Terminal privremeni (arhiviran ili obrisan u međuvremenu). Osvežite podatke.'', 16, 1, @ID);'
    + @Nl + N'        RETURN;'
    + @Nl + N'    END';

SET @Def = STUFF(@Def, @PosWhere + LEN(N'WHERE ID = @ID;'), 0, @Provera);
SET @Def = STUFF(@Def, @PosCreate, LEN(N'CREATE PROCEDURE'), N'ALTER PROCEDURE');

EXEC sp_executesql @Def;
PRINT N'Procedura dbo.updTerminalPriv je dopunjena proverom ITR-19.';
GO
