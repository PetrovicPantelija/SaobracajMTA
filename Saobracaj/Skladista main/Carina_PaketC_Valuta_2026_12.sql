/* =============================================================================================
   Carinsko skladište, paket C (decembar 2026): valuta u knjizi (RAZ-18, nalaz 18 iz izveštaja 10).

   Naimenovanja su snimala naziv valute iz liste („DOLAR AMERIČKI“, skraćeno u „DOLAR AMER“ jer kolona ima 10 znakova)
   umesto šifre (USD), pa je knjiga pokazivala USD i „DOLAR AMER“ za istu valutu. Program sada snima šifru
   (frmNalogPrijem.PaketB.cs), a ova skripta jednom ispravlja postojeće redove: naziv ili skraćen naziv → šifra iz Valute.
   Ispravljaju se naimenovanja C7, stavke prijemnica i redovi stare magacinske knjige; drugi tekst ostaje kako je.

   Uz ovu skriptu ponovo pustiti Carina_Knjiga_2026_11.sql (izmena 12.2026: šifra valute i datum u redu razduženja).
   Skripta se može pustiti više puta.
   ============================================================================================= */
SET NOCOUNT ON;
GO
DECLARE @n int;

UPDATE s SET Valuta = v.Sifra
FROM dbo.RNCarinskoStavke s
CROSS APPLY (SELECT TOP 1 RTRIM(va.VaSifra) AS Sifra FROM dbo.Valute va
             WHERE RTRIM(s.Valuta) <> RTRIM(va.VaSifra)
               AND (RTRIM(va.VaNaziv) = RTRIM(s.Valuta) OR (LEN(RTRIM(s.Valuta)) >= 5 AND va.VaNaziv LIKE RTRIM(s.Valuta) + N'%'))) v;
SET @n = @@ROWCOUNT;
PRINT 'Naimenovanja C7 (RNCarinskoStavke): ' + CONVERT(varchar(10), @n);

UPDATE s SET Valuta = v.Sifra
FROM dbo.RNCarinskoPrijemnicaStavke s
CROSS APPLY (SELECT TOP 1 RTRIM(va.VaSifra) AS Sifra FROM dbo.Valute va
             WHERE RTRIM(s.Valuta) <> RTRIM(va.VaSifra)
               AND (RTRIM(va.VaNaziv) = RTRIM(s.Valuta) OR (LEN(RTRIM(s.Valuta)) >= 5 AND va.VaNaziv LIKE RTRIM(s.Valuta) + N'%'))) v;
SET @n = @@ROWCOUNT;
PRINT 'Stavke prijemnica (RNCarinskoPrijemnicaStavke): ' + CONVERT(varchar(10), @n);

IF OBJECT_ID('dbo.MagacinskaKnjigaCarinska', 'U') IS NOT NULL
BEGIN
    UPDATE s SET Valuta = v.Sifra
    FROM dbo.MagacinskaKnjigaCarinska s
    CROSS APPLY (SELECT TOP 1 RTRIM(va.VaSifra) AS Sifra FROM dbo.Valute va
                 WHERE RTRIM(s.Valuta) <> RTRIM(va.VaSifra)
                   AND (RTRIM(va.VaNaziv) = RTRIM(s.Valuta) OR (LEN(RTRIM(s.Valuta)) >= 5 AND va.VaNaziv LIKE RTRIM(s.Valuta) + N'%'))) v;
    SET @n = @@ROWCOUNT;
    PRINT 'Magacinska knjiga (MagacinskaKnjigaCarinska): ' + CONVERT(varchar(10), @n);
END
GO
