-- PRODUKCIJA (decembar 2026): Podešavanja - adrese i šifre do sada upisane u kodu (DRT-31, OSK-34).
-- Ključevi se dodaju prazni; program ih pri prvoj prijavi popuni dosadašnjim vrednostima iz koda:
--   Integracije.PantheonApi      za sve firme (http://192.168.129.2:3333)
--   Integracije.VozaciLink       samo za Leget (link za upload vozača); ostale firme unose svoj, do tada nema linka
--   Skladiste.CarinskoSkladiste  samo za Leget (1008); za ostale firme šifra još nije poznata i unosi se kad bude
-- Vrednosti se menjaju u programu, Administracija > Podešavanja. Važe za firmu čija je baza.
-- Skripta se može pustiti više puta.

IF OBJECT_ID('dbo.Podesavanja', 'U') IS NULL
BEGIN
    RAISERROR(N'Tabela dbo.Podesavanja ne postoji. Prvo izvršiti HR\HR_Modul_Faza2_2026_10.sql. Skripta je prekinuta.', 16, 1);
    SET NOEXEC ON;
END
GO

INSERT dbo.Podesavanja (Grupa, Kljuc, Vrednost, TipVrednosti, Opis)
SELECT p.Grupa, p.Kljuc, NULL, p.Tip, p.Opis
FROM (VALUES
    (N'Integracije', N'Integracije.PantheonApi',     'TEXT', N'Adresa Pantheon API-ja (izvoz faktura, subjekata, troškova, plaćanja), npr. http://192.168.129.2:3333'),
    (N'Integracije', N'Integracije.VozaciLink',      'TEXT', N'Osnova linka koji se šalje vozaču za upload dokumenata; na kraj se dodaje token'),
    (N'Skladiste',   N'Skladiste.CarinskoSkladiste', 'TEXT', N'Šifra carinskog skladišta firme (Leget: 1008)')
) p (Grupa, Kljuc, Tip, Opis)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Podesavanja x WHERE x.Kljuc = p.Kljuc);
GO

SET NOEXEC OFF;
GO
