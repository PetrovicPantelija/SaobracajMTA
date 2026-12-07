-- PRODUKCIJA (decembar 2026): Terminal privremeni - Uvoz Excel, izbor Uvoz / Izvoz. Za izvozni voz kolona AL
-- ide u BOOKING/IZVOZ, a kolona AM u PLOMBA/IZVOZ (PLOMBA_UVOZ ostaje iz kolone AJ).
-- Menja samo proceduru insTerminalPrivFromExcel (novi parametri @BOOKING_IZVOZ i @PLOMBA_IZVOZ); zamenjuje
-- TerminalPriv_UvozExcel_BL_LR_2026_11.sql. Tabela i postojeći podaci se ne menjaju.
-- Pustiti PRE instalacije nove verzije programa: nova verzija šalje @BOOKING_IZVOZ i @PLOMBA_IZVOZ, a stara procedura ih ne prima
-- (Uvoz Excel bi javio grešku). Stara verzija programa radi i sa novom procedurom (parametar ima podrazumevanu vrednost).
-- Skripta se može pustiti više puta.

IF OBJECT_ID('dbo.insTerminalPrivFromExcel', 'P') IS NOT NULL DROP PROCEDURE dbo.insTerminalPrivFromExcel;
GO
CREATE PROCEDURE dbo.insTerminalPrivFromExcel
    @KONTEJNER nvarchar(30),
    @VRSTA nvarchar(30) = NULL,
    @BRODAR nvarchar(30) = NULL,
    @NALOGODAVAC_UVOZ nvarchar(50) = NULL,
    @POSTUPAK_UVOZ nvarchar(50) = NULL,
    @UVOZNIK nvarchar(50) = NULL,
    @PLOMBA_UVOZ nvarchar(30) = NULL,    -- kolona AJ u Excel-u
    @VOZ_KAMION nvarchar(30) = NULL,     -- kolona AC u Excel-u (najava voza, broj voza)
    @BL_UVOZ nvarchar(30) = NULL,        -- kolona H u Excel-u
    @L_R nvarchar(30) = NULL,            -- kolona E u Excel-u (R/L)
    @BOOKING_IZVOZ nvarchar(30) = NULL,  -- kolona AL u Excel-u, samo za izvozni voz
    @PLOMBA_IZVOZ nvarchar(30) = NULL    -- kolona AM u Excel-u, samo za izvozni voz
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TerminalPriv ([KONTEJNER], [VRSTA], [BRODAR], [NALOGODAVAC/UVOZ], [POSTUPAK/UVOZ], [UVOZNIK], [PLOMBA_UVOZ], [VOZ/kamion], [BL/UVOZ], [L/R], [BOOKING/IZVOZ], [PLOMBA/IZVOZ])
    VALUES (@KONTEJNER, @VRSTA, @BRODAR, @NALOGODAVAC_UVOZ, @POSTUPAK_UVOZ, @UVOZNIK, @PLOMBA_UVOZ, @VOZ_KAMION, @BL_UVOZ, @L_R, @BOOKING_IZVOZ, @PLOMBA_IZVOZ);
END
GO
