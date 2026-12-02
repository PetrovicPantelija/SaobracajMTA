-- PRODUKCIJA (decembar 2026): Podešavanja - mrežni folderi za dokumenta i slike, do sada upisani u kodu.
-- Ključevi se dodaju prazni; program ih pri prvoj prijavi popuni dosadašnjim vrednostima iz koda
-- (Putanje.Dokumenta iz Config.cs, polje Dokumenta za firmu), pa ponašanje ostaje isto.
-- Vrednosti se menjaju u programu, Administracija > Podešavanja, grupa Putanje. Važe za firmu čija je baza.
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
    (N'Putanje', N'Putanje.Dokumenta',           'PATH', N'Koren dokumenata firme: Drumski, Uvoz, Izvoz, skenirana dokumenta skladišta'),
    (N'Putanje', N'Putanje.DokumentaTA',         'PATH', N'Koren dokumenata TA formi: najava, radni nalog, automobili, telegrami, trase, plombe, kvarovi, evidencija rada'),
    (N'Putanje', N'Putanje.DokumentaKontejneri', 'PATH', N'Dokumenta prijema i otpreme kontejnera, nalog komitenta, uvozne i izvozne manipulacije'),
    (N'Putanje', N'Putanje.SlikeUsluga',         'PATH', N'Koren foldera UvozUslugeSlike i IzvozUslugeSlike'),
    (N'Putanje', N'Putanje.Uputstva',            'PATH', N'Uputstva UVOZ.pdf i IZVOZ.pdf'),
    (N'Putanje', N'Putanje.UputstvaTrackModal',  'PATH', N'Korisnička uputstva u meniju TrackModal'),
    (N'Putanje', N'Putanje.Pregledac',           'PATH', N'Fotografije kamiona: Tara, Plomba, Kontejner')
) p (Grupa, Kljuc, Tip, Opis)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Podesavanja x WHERE x.Kljuc = p.Kljuc);
GO

SET NOEXEC OFF;
GO
