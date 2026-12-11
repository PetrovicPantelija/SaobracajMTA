/* =============================================================================================
   LI-01 / LIZ-09 (NewMain-Nalazi.md): „Formiraj KN II faza“ u frmGrupniUnosPoljaIzvoz. PROVERA (samo čitanje)
   Dugme zove InsertRadniNalogInterniIzvoz2 sa Osnov = 'PlanUtovaraIZ' i BrojOsnov = 40 (fiksno).
   KN I faza (PrenesiUPlanUtovaraSelektovanoIzvoz + InsertRadniNalogInterniIzvoz + ...Dodatne)
   koristi isti Osnov i BrojOsnov, pa se nalog II faze ne može prepoznati samo po njima.
   Pre provere „nalog već postoji“ treba videti šta procedure upisuju i po čemu se II faza razlikuje.
   Rezultate (sve tabele) poslati nazad.

   Pre pokretanja u SSMS: Tools > Options > Query Results > Results to Grid >
   Maximum Characters Retrieved > Non XML data = 65535, da se tekst procedura ne skrati.
   ============================================================================================= */
SET NOCOUNT ON;

/* 1. Procedure koje pozivaju KN I i KN II faza */
SELECT o.name AS Objekat, o.type_desc, OBJECT_DEFINITION(o.object_id) AS Tekst
FROM sys.objects o
WHERE o.name IN ('InsertRadniNalogInterniIzvoz2', 'InsertRadniNalogInterniIzvoz',
                 'InsertRadniNalogInterniIzvozDodatne', 'PrenesiUPlanUtovaraSelektovanoIzvoz');

/* 2. Okidači na RadniNalogInterni */
SELECT t.name AS Okidac, t.is_disabled, OBJECT_DEFINITION(t.object_id) AS Tekst
FROM sys.triggers t
WHERE t.parent_id = OBJECT_ID('dbo.RadniNalogInterni');

/* 3. Ko još poziva InsertRadniNalogInterniIzvoz2 u bazi */
SELECT o.name AS Objekat, o.type_desc
FROM sys.sql_modules m
JOIN sys.objects o ON o.object_id = m.object_id
WHERE m.definition LIKE '%InsertRadniNalogInterniIzvoz2%'
  AND o.name <> 'InsertRadniNalogInterniIzvoz2';

/* 4. Šta je plan 40: tabele sa „Plan“ ili „Zaglavlje“ u imenu koje imaju red ID = 40 */
DECLARE @t sysname, @sql nvarchar(max);
DECLARE k CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name FROM sys.tables t
    WHERE (t.name LIKE '%Plan%' OR t.name LIKE 'IzvozKonacnaZaglavlje%')
      AND EXISTS (SELECT 1 FROM sys.columns c WHERE c.object_id = t.object_id AND c.name = 'ID');
OPEN k;
FETCH NEXT FROM k INTO @t;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'IF EXISTS (SELECT 1 FROM dbo.' + QUOTENAME(@t) + N' WHERE ID = 40) '
             + N'SELECT ''' + @t + N''' AS Tabela, * FROM dbo.' + QUOTENAME(@t) + N' WHERE ID = 40;';
    EXEC sp_executesql @sql;
    FETCH NEXT FROM k INTO @t;
END
CLOSE k; DEALLOCATE k;

/* 5. Poslednjih 50 internih naloga sa BrojOsnov = 40 (vide se kolone po kojima se faze razlikuju) */
SELECT TOP 50 *
FROM RadniNalogInterni
WHERE Osnov = 'PlanUtovaraIZ' AND BrojOsnov = 40
ORDER BY ID DESC;

/* 6. Koliko naloga pravi jedan klik: grupisano po korisniku i minuti izdavanja */
SELECT TOP 30 KorisnikIzdao, CONVERT(varchar(16), DatumIzdavanja, 120) AS Minut, COUNT(*) AS BrojNaloga
FROM RadniNalogInterni
WHERE Osnov = 'PlanUtovaraIZ' AND BrojOsnov = 40
GROUP BY KorisnikIzdao, CONVERT(varchar(16), DatumIzdavanja, 120)
ORDER BY Minut DESC;
