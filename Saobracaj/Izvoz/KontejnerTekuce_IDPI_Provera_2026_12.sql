/* =============================================================================================
   LIZ-09 (NewMain-Nalazi.md): KontejnerTekuce za stavke porudžbenice izvoza. PROVERA (samo čitanje)
   frmProdajniNalogIzvoz upisuje svaku stavku porudžbenice u KontejnerTekuce sa istim ključem
   'IDPI' + broj porudžbenice. Pre izmene koda treba videti šta procedure rade sa tim ključem
   i ko još čita redove 'IDPI...'. Rezultate (sve tabele) poslati nazad.

   Pre pokretanja u SSMS: Tools > Options > Query Results > Results to Grid >
   Maximum Characters Retrieved > Non XML data = 65535, da se tekst procedura ne skrati.
   ============================================================================================= */
SET NOCOUNT ON;

/* 1. Procedure koje poziva forma */
SELECT o.name AS Objekat, o.type_desc, OBJECT_DEFINITION(o.object_id) AS Tekst
FROM sys.objects o
WHERE o.name IN ('InsertKontejnerTekuce', 'UpdateKontejnerTekuce');

/* 2. Ključevi i jedinstveni indeksi na KontejnerTekuce */
SELECT i.name AS Indeks, i.is_primary_key, i.is_unique, c.name AS Kolona
FROM sys.indexes i
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID('dbo.KontejnerTekuce')
ORDER BY i.name, ic.key_ordinal;

/* 3. Kolona Kontejner (dužina, za ključ po stavci) */
SELECT c.name AS Kolona, TYPE_NAME(c.user_type_id) AS Tip, c.max_length, c.is_nullable
FROM sys.columns c
WHERE c.object_id = OBJECT_ID('dbo.KontejnerTekuce') AND c.name = 'Kontejner';

/* 4. Okidači na KontejnerTekuce */
SELECT t.name AS Okidac, t.is_disabled, OBJECT_DEFINITION(t.object_id) AS Tekst
FROM sys.triggers t
WHERE t.parent_id = OBJECT_ID('dbo.KontejnerTekuce');

/* 5. Objekti u bazi koji pominju 'IDPI' (pogledi, procedure, funkcije) */
SELECT o.name AS Objekat, o.type_desc
FROM sys.sql_modules m
JOIN sys.objects o ON o.object_id = m.object_id
WHERE m.definition LIKE '%IDPI%';

/* 6. Postojeći redovi 'IDPI': koliko redova po porudžbenici i koliko stavki porudžbenica ima */
SELECT kt.Kontejner, COUNT(*) AS RedovaKontejnerTekuce,
       (SELECT COUNT(*) FROM ProdajniNalogIzvozStavke s
        WHERE 'IDPI' + CAST(s.IDNadredjenog AS varchar(20)) = kt.Kontejner) AS StavkiPorudzbenice
FROM KontejnerTekuce kt
WHERE kt.Kontejner LIKE 'IDPI%'
GROUP BY kt.Kontejner
ORDER BY kt.Kontejner;
