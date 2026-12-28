# Meni Leget+: katalog stavki (faza 0)

Datum: 25.12.2026. Faza 0 iz `PLAN-LEGET-PLUS-NOVI-DIZAJN.md`: popis svih pločica u novom izgledu (`NewMain`), bez izmene koda. Katalog je izvor za `MainLeget\NewMain.Katalog.cs` u fazi 3 i za jezičke u fazi 2.

Napravljen je čitanjem koda (commit `ad71567e` i neprijavljene izmene u radnom folderu). Baza nije čitana. Kartice u bazi i prava po korisniku proveravaju se upitima iz [MENI-PRAVA-PREGLED.sql](MENI-PRAVA-PREGLED.sql), koje treba ručno pokrenuti nad TESTIRANJE.

## Ukratko

- **230 stavki**: 228 pločica u 15 modula, plus Dashboard i dugme „!!!“ u zaglavlju.
- **152 stavke rade** (otvaraju formu ili podmeni). Od njih 106 proverava pravo na karticu, a 46 ne proverava.
- **60 pločica nema funkciju**: nemaju Click ili je handler prazan. Narandžaste su samo neke.
- **18 stavki je skriveno**: šest pločica u Prijemu i otpremi vozova (`Visible = false`) i podmeniji iza njih. U novom meniju se prikazuju (odluka, odeljak 10).
- Načini otvaranja stavki koje rade: 151 ugrađena u glavni prozor (od 25.12.2026 i 10 pločica koje su ranije otvarale poseban prozor sa `Show` ili `ShowDialog`), 1 sa `Show` (dugme „!!!“ u zaglavlju, NM.02).
- Četiri modula u levom meniju nemaju formu: Logistika uvoza, Logistika direktnih klijenata, PTI i Finansije.
- **Ne menjaju se** (odluka korisnika, jer se forme već koriste): forme TerminalPriv i forme modula Drumski transport. Novi meni ih samo poziva, kao danas.

Najvažnije za fazu 2 i 3 (detalji u odeljku 7):

1. Pet pločica u Drumskom proverava pravo na tuđu karticu. „Platforme“, „Van Gabaritni“ i „Kontrola i obračun transporta“ traže „Cerada“, a „NALOG ZA FAKTURISANJE“ u Ceradi i Platformi traži „UNOS PREVOZNIK/KAMIONER“.
2. Naziv kartice nije uvek tekst pločice. Primeri: „Komercijalni nalozi“ koristi karticu „Radni nalozi“, „Zahtevi za GO“ karticu „Odobravanje zahteva“, a sve pločice Održavanja karticu „Delovi“. Katalog zato mora da čuva naziv kartice odvojeno od teksta.
3. „Početni meni“ ne prazni stek kartica, a prelaz u drugi modul ne briše istoriju. Posle toga pločice traže karticu pod pogrešnim roditeljem ili u pogrešnom modulu.
4. Kapija ne postavlja modul (`_currentMainId`). Danas to ne smeta, jer Kapija ne proverava prava.

## 1. Kako danas radi

### Tabele

| Tabela | Kolone | Značenje |
|---|---|---|
| `MainNovi` | `ID`, `Naziv` | modul; `Naziv` = tekst dugmeta u levom meniju (poređenje `Trim().ToLower()`) |
| `mainNoviKartice` | `ID`, `MainID`, `Parent`, `Naziv` | kartica; `Parent IS NULL` = prvi nivo ispod modula |
| `MainNoviPrava` | `Korisnik`, `MainID`, `KarticaID` | `KarticaID = 0`: pravo na modul; `> 0`: pravo na karticu |

Dodela se radi u `AdministracijaPravoPristupa` (Administracija › Prava). Ekran prikazuje stablo kartica, a „Sačuvaj“ briše sva prava korisnika i upisuje čekirane čvorove.

### Pravila u kodu (`MainLeget\NewMain.cs`)

- **Modul se vidi** ako korisnik ima bilo koji red u `MainNoviPrava` za taj `MainID` (`PravaMain`, [NewMain.cs:166](../Saobracaj/MainLeget/NewMain.cs#L166)). VSD se posle toga uključuje ili isključuje po firmi.
- **Klik na modul** postavlja `_currentMainId`, prazni `_karticaStack` i ugrađuje prvu formu modula kao „početni meni“. Izuzetak je Kapija.
- **`OtvoriFormuSaPravom(naziv, forma)`** traži karticu `naziv` pod `MainID = _currentMainId` i `Parent = _karticaStack.Peek()`. Ako je stek prazan, traži `Parent IS NULL`. Zatim proverava pravo samo na tu karticu, gura je na stek i ugrađuje formu. Naziv se poredi bez razlike velikih i malih slova i sa sabijenim razmacima i prelomima reda, ali dijakritici se razlikuju.
- **`OtvoriFormuBezPrava`, `ShowChild`, `OtvoriIzForme`** ugrađuju formu bez provere i ne guraju karticu.
- Do kartice drugog nivoa danas se stiže samo kroz karticu iznad nje. Kad pretraga (Ctrl+K) otvara stavku direktno, mora proveriti pravo na karticu **i na sve kartice iznad nje**. Upit 1 u SQL fajlu računa baš to (kolona `Dostupna`).

### Kolone u tabelama kataloga

| Kolona | Sadržaj |
|---|---|
| ID | oznaka stavke u katalogu (`LIZ.01`). Pisana je sa tačkom, da se ne pomeša sa oznakama grešaka (`IZV-12`, `PVZ-22`, `OSK-32`) |
| Grupa | podmeni u kome je pločica; „—“ = početni meni modula |
| Stavka | tekst koji korisnik vidi (posle `PrimeniSava`); `\r\n` je zamenjen razmakom |
| Kartica | putanja kartice kao u `mainNoviKartice` (roditelj › kartica); „—“ = nema provere prava. **Podebljano**: kartica čiji naziv nije tekst pločice |
| Forma | klasa i argumenti konstruktora, sa vezom na fajl |
| Otvaranje | `ugrađeno` (u glavnom prozoru), `podmeni` (ugrađen meni sa pločicama), `Show`, `ShowDialog`, `nema funkcije` |
| Kod | handler pločice |

## 2. Levi meni (moduli)

| Modul (tekst dugmeta) | Prva forma | Kod | Stavki | Napomena |
|---|---|---|---|---|
| Logistika uvoza | — | [NewMain.cs:574](../Saobracaj/MainLeget/NewMain.cs#L574) | 0 | samo menja boju; u novom meniju: „Modul je u pripremi“ |
| Logistika izvoza | `LogistikaIzvoza1` | [NewMain.cs:477](../Saobracaj/MainLeget/NewMain.cs#L477) | 15 | |
| Logistika direktnih klijenata | — | [NewMain.cs:579](../Saobracaj/MainLeget/NewMain.cs#L579) | 0 | u pripremi |
| Drumski transport | `Drumski1` | [NewMain.cs:555](../Saobracaj/MainLeget/NewMain.cs#L555) | 30 | **forme se ne menjaju** |
| Železnički transport | `Zeleznicki1` | [NewMain.cs:586](../Saobracaj/MainLeget/NewMain.cs#L586) | 32 | pločice i kartice pravi `ZeleznickiKartice` |
| Operacije skladišta | `SkladistaMain` | [NewMain.cs:602](../Saobracaj/MainLeget/NewMain.cs#L602) | 39 | |
| Intermodalni terminal | `Intermodalni1` | [NewMain.cs:1250](../Saobracaj/MainLeget/NewMain.cs#L1250) | 17 | |
| Prijem i otprema vozova | `PrijemIOtpremaVozova1` | [NewMain.cs:642](../Saobracaj/MainLeget/NewMain.cs#L642) | 26 | vidljive su samo „Prijem“ i „Otprema“, a njihovi podmeniji nemaju funkciju |
| Prijem i otprema kamiona | `frmPrijemIOtpremaKamiona1` | [NewMain.cs:662](../Saobracaj/MainLeget/NewMain.cs#L662) | 10 | |
| Depo | `DepoMain` | [NewMain.cs:1202](../Saobracaj/MainLeget/NewMain.cs#L1202) | 7 | tekst dugmeta je „Depo “, sa razmakom; nijedna pločica nema funkciju |
| Operacije pretovari | `PretovariMain` | [NewMain.cs:622](../Saobracaj/MainLeget/NewMain.cs#L622) | 11 | |
| PTI | — | [NewMain.cs:682](../Saobracaj/MainLeget/NewMain.cs#L682) | 0 | u pripremi |
| Održavanje | `Servis.frmSERMeni` | [NewMain.cs:688](../Saobracaj/MainLeget/NewMain.cs#L688) | 8 | pločice se prave u kodu |
| Kapija | `frmKapija1` | [NewMain.cs:707](../Saobracaj/MainLeget/NewMain.cs#L707) | 6 | ne postavlja `_currentMainId` i ne prazni stek |
| Finansije | — | [NewMain.cs:717](../Saobracaj/MainLeget/NewMain.cs#L717) | 0 | u pripremi |
| HR modul | `HR.frmHRMeni` | [NewMain.cs:517](../Saobracaj/MainLeget/NewMain.cs#L517) | 9 | pločice se prave u kodu |
| Podešavanja sistema | `Podesavanje1` | [NewMain.cs:497](../Saobracaj/MainLeget/NewMain.cs#L497) | 15 | 6 pločica su grupe šifarnika (podmeni, `SifarniciGrupa`), u njima još 29 pločica |
| Administracija | `Administracija.Administracija1` | [NewMain.cs:536](../Saobracaj/MainLeget/NewMain.cs#L536) | 3 | |
| VSD | `VSD.VSDMain` | [NewMain.cs:1222](../Saobracaj/MainLeget/NewMain.cs#L1222) | 6 | samo firma VSD; izlazi iz Leget+ (faza 3a) |

Zaglavlje i početni ekran:

| ID | Stavka | Kartica | Forma | Otvaranje | Kod | Napomena |
|---|---|---|---|---|---|---|
| NM.01 | Dashboard (početni ekran) | — | [`GlavniEkran()`](../Saobracaj/MainLeget/GlavniEkran.cs) sa `Dashboard\TerminalPrivDashboard` | ugrađeno | [NewMain.cs:420](../Saobracaj/MainLeget/NewMain.cs#L420) | otvara se i dugmetom „Dashboard“ |
| NM.02 | !!! | — | [`AdministracijaPravoPristupa(Korisnik)`](../Saobracaj/MainLeget/AdministracijaPravoPristupa.cs) | Show | [NewMain.cs:1196](../Saobracaj/MainLeget/NewMain.cs#L1196) | samo korisnik `test`; zaobilazi karticu Administracija › Prava |

## 3. Stavke po modulima

### 3.1 Logistika izvoza

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| LIZ.01 | — | Porudžbenica | Porudžbenica | [`LogistikaIzvoza0()`](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza0.cs) | podmeni | [LogistikaIzvoza1.cs:81](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza1.cs#L81) |
| LIZ.02 | — | Formiranje naloga za otpremu | Formiranje naloga za otpremu | [`LogistikaIzvoza2()`](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza2.cs) | podmeni | [LogistikaIzvoza1.cs:123](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza1.cs#L123) |
| LIZ.03 | — | Prijem i izdavanje robe | — | — | nema funkcije | [LogistikaIzvoza1.cs:134](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza1.cs#L134) |
| LIZ.04 | — | Izvoz prazne opreme | — | — | nema funkcije | [LogistikaIzvoza1.cs:139](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza1.cs#L139) |
| LIZ.05 | — | Formiranje praznog voza | — | — | nema funkcije | [LogistikaIzvoza1.cs:144](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza1.cs#L144) |
| LIZ.06 | — | Nalog za fakturisanje | — | — | nema funkcije | [LogistikaIzvoza1.cs:149](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza1.cs#L149) |
| LIZ.07 | Porudžbenica | Kreiraj novi | Porudžbenica › Kreiraj novi | [`Izvoz.frmProdajniNalogIzvoz()`](../Saobracaj/Izvoz/frmProdajniNalogIzvoz.cs) | ugrađeno | [LogistikaIzvoza0.cs:20](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza0.cs#L20) |
| LIZ.08 | Porudžbenica | Izmeni postojeći | Porudžbenica › Izmeni postojeći | [`Izvoz.frmPregledPorudzbenica(1)`](../Saobracaj/Izvoz/frmPreglegPorudzbenica.cs) | ugrađeno | [LogistikaIzvoza0.cs:38](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza0.cs#L38) |
| LIZ.09 | Porudžbenica | Otkaži postojeći | Porudžbenica › Otkaži postojeći | [`Izvoz.frmPregledPorudzbenica(2)`](../Saobracaj/Izvoz/frmPreglegPorudzbenica.cs) | ugrađeno | [LogistikaIzvoza0.cs:49](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza0.cs#L49) |
| LIZ.10 | Formiranje naloga za otpremu | Kreiraj novi | Formiranje naloga za otpremu › Kreiraj novi | [`Izvoz.frmProdajniNalogIzvozTabela(0)`](../Saobracaj/Izvoz/frmProdajniNalogIzvozTabela.cs) | ugrađeno | [LogistikaIzvoza2.cs:74](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza2.cs#L74) |
| LIZ.11 | Formiranje naloga za otpremu | Izmeni postojeći | Formiranje naloga za otpremu › Izmeni postojeći | [`Izvoz.frmPregledGrupaKontejneraIzvoz(1)`](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs) | ugrađeno | [LogistikaIzvoza2.cs:105](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza2.cs#L105) |
| LIZ.12 | Formiranje naloga za otpremu | Otkaži postojeći | Formiranje naloga za otpremu › Otkaži postojeći | [`Izvoz.frmPregledGrupaKontejneraIzvoz(2)`](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs) | ugrađeno | [LogistikaIzvoza2.cs:116](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza2.cs#L116) |
| LIZ.13 | Formiranje naloga za otpremu | Lista OTVORENIH naloga | — | — | nema funkcije | [LogistikaIzvoza2.cs:93](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza2.cs#L93) |
| LIZ.14 | Formiranje naloga za otpremu | Lista REALIZOVANIH naloga | — | — | nema funkcije | nema Click |
| LIZ.15 | Formiranje naloga za otpremu | Lista SVIH naloga | Formiranje naloga za otpremu › Lista SVIH naloga | [`Izvoz.frmPregledGrupaKontejneraIzvoz(3)`](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs) | ugrađeno | [LogistikaIzvoza2.cs:132](../Saobracaj/MainLeget/Izvoz/LogistikaIzvoza2.cs#L132) |

LIZ.13: handler sadrži samo zakomentarisan kod. Taj kod bi pločicu otvarao pod karticom „Otkaži postojeći“ (`sfButton3.Text`), pa ga ne treba samo otkomentarisati.

### 3.2 Drumski transport

**Forme ovog modula se ne menjaju.** Novi meni ih otvara kao danas, sa istim argumentima i istim karticama. Pravilo ne važi za forme iz foldera `Drumski\` koje otvaraju drugi moduli (npr. `frmSeniranjeDokumenata` iz Carinskog skladišta): one se menjaju.

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| DRU.01 | — | Cerada | Cerada | [`Cerade()`](../Saobracaj/MainLeget/Drumski/Cerade.cs) | podmeni | [Drumski1.cs:48](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L48) |
| DRU.02 | — | Platforme | **Cerada** | [`Platforma()`](../Saobracaj/MainLeget/Drumski/Platforma.cs) | podmeni | [Drumski1.cs:59](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L59) |
| DRU.03 | — | Van Gabaritni | **Cerada** | [`VanGabaritni()`](../Saobracaj/MainLeget/Drumski/VanGabaritni.cs) | podmeni | [Drumski1.cs:70](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L70) |
| DRU.04 | — | Kontrola i obračun transporta | **Cerada** | [`Drumski.frmObradaUlaznihFaktura()`](../Saobracaj/Drumski/frmObradaUlaznihFaktura.cs) | ugrađeno | [Drumski1.cs:81](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L81) |
| DRU.05 | — | NALOG ZA FAKTURISANJE | NALOG ZA FAKTURISANJE | [`Drumski.frmNalogZaFakturisanje({1,2}, null)`](../Saobracaj/Drumski/frmNalogZaFakturisanje.cs) | ugrađeno | [Drumski1.cs:93](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L93) |
| DRU.06 | — | Terminal temp | Terminal temp | [`RNI.frmTerminalPrivremeni(true)`](../Saobracaj/RNI/frmTerminalPrivremeni.cs), samo pregled | ugrađeno | [Drumski1.cs:34](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L34) |
| DRU.07 | Cerada | STATUSI VOZILA | Cerada › STATUSI VOZILA | [`Drumski.frmStatus({2}, null)`](../Saobracaj/Drumski/frmStatus.cs) | ugrađeno | [Cerade.cs:35](../Saobracaj/MainLeget/Drumski/Cerade.cs#L35) |
| DRU.08 | Cerada | PROVERA RASPOLOŽIVOSTI VOZILA | Cerada › PROVERA RASPOLOŽIVOSTI VOZILA | [`Drumski.frmPodesavanjeRaspolozivosti({2}, null)`](../Saobracaj/Drumski/frmPodesavanjeRaspolozivosti.cs) | ugrađeno | [Cerade.cs:46](../Saobracaj/MainLeget/Drumski/Cerade.cs#L46) |
| DRU.09 | Cerada | FORMIRANJE TRANSPORTNOG NALOGA | Cerada › FORMIRANJE TRANSPORTNOG NALOGA | [`Drumski.PakovanjeKamionaCerade({2}, null)`](../Saobracaj/Drumski/PakovanjeKamionaCerade.cs) | ugrađeno | [Cerade.cs:62](../Saobracaj/MainLeget/Drumski/Cerade.cs#L62) |
| DRU.10 | Cerada | UNOS PREVOZNIK/KAMIONER | Cerada › UNOS PREVOZNIK/KAMIONER | [`Dokumenta.frmAutomobiliDrumski({2}, null)`](../Saobracaj/Drumski/frmAutomobiliDrumski.cs) | ugrađeno | [Cerade.cs:84](../Saobracaj/MainLeget/Drumski/Cerade.cs#L84) |
| DRU.11 | Cerada | NALOG ZA DRUMSKI TRANSPORT | Cerada › NALOG ZA DRUMSKI TRANSPORT | [`NalogZaDrumski({2}, null)`](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs) | podmeni | [Cerade.cs:23](../Saobracaj/MainLeget/Drumski/Cerade.cs#L23) |
| DRU.12 | Cerada | NALOG ZA FAKTURISANJE | **Cerada › UNOS PREVOZNIK/KAMIONER** | [`Drumski.frmNalogZaFakturisanje({2}, null)`](../Saobracaj/Drumski/frmNalogZaFakturisanje.cs) | ugrađeno | [Cerade.cs:73](../Saobracaj/MainLeget/Drumski/Cerade.cs#L73) |
| DRU.13 | Platforme | STATUSI VOZILA | Cerada › STATUSI VOZILA | [`Drumski.frmStatus({1}, null)`](../Saobracaj/Drumski/frmStatus.cs) | ugrađeno | [Platforma.cs:22](../Saobracaj/MainLeget/Drumski/Platforma.cs#L22) |
| DRU.14 | Platforme | PROVERA RASPOLOŽIVOSTI VOZILA | Cerada › PROVERA RASPOLOŽIVOSTI VOZILA | [`Drumski.frmPodesavanjeRaspolozivosti({1}, null)`](../Saobracaj/Drumski/frmPodesavanjeRaspolozivosti.cs) | ugrađeno | [Platforma.cs:33](../Saobracaj/MainLeget/Drumski/Platforma.cs#L33) |
| DRU.15 | Platforme | FORMIRANJE TRANSPORTNOG NALOGA | Cerada › FORMIRANJE TRANSPORTNOG NALOGA | [`Drumski.PakovanjeKamiona1({1}, null)`](../Saobracaj/Drumski/PakovanjeKamiona1.cs) | ugrađeno | [Platforma.cs:48](../Saobracaj/MainLeget/Drumski/Platforma.cs#L48) |
| DRU.16 | Platforme | NALOG ZA DRUMSKI TRANSPORT | Cerada › NALOG ZA DRUMSKI TRANSPORT | [`NalogZaDrumski({1}, null)`](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs) | podmeni | [Platforma.cs:59](../Saobracaj/MainLeget/Drumski/Platforma.cs#L59) |
| DRU.17 | Platforme | UNOS PREVOZNIK/KAMIONER | Cerada › UNOS PREVOZNIK/KAMIONER | [`Dokumenta.frmAutomobiliDrumski({1}, null)`](../Saobracaj/Drumski/frmAutomobiliDrumski.cs) | ugrađeno | [Platforma.cs:70](../Saobracaj/MainLeget/Drumski/Platforma.cs#L70) |
| DRU.18 | Platforme | NALOG ZA FAKTURISANJE | **Cerada › UNOS PREVOZNIK/KAMIONER** | [`Drumski.frmNalogZaFakturisanje({1}, null)`](../Saobracaj/Drumski/frmNalogZaFakturisanje.cs) | ugrađeno | [Platforma.cs:86](../Saobracaj/MainLeget/Drumski/Platforma.cs#L86) |
| DRU.19 | Van Gabaritni | STATUSI VOZILA | Cerada › STATUSI VOZILA | [`Drumski.frmStatus(null, {1,2})`](../Saobracaj/Drumski/frmStatus.cs) | ugrađeno | [VanGabaritni.cs:23](../Saobracaj/MainLeget/Drumski/VanGabaritni.cs#L23) |
| DRU.20 | Van Gabaritni | PROVERA RASPOLOŽIVOSTI VOZILA | Cerada › PROVERA RASPOLOŽIVOSTI VOZILA | [`Drumski.frmPodesavanjeRaspolozivosti(null, {1,2})`](../Saobracaj/Drumski/frmPodesavanjeRaspolozivosti.cs) | ugrađeno | [VanGabaritni.cs:34](../Saobracaj/MainLeget/Drumski/VanGabaritni.cs#L34) |
| DRU.21 | Van Gabaritni | FORMIRANJE TRANSPORTNOG NALOGA | Cerada › FORMIRANJE TRANSPORTNOG NALOGA | [`Drumski.PakovanjeKamiona1(null, {1,2})`](../Saobracaj/Drumski/PakovanjeKamiona1.cs) | ugrađeno | [VanGabaritni.cs:49](../Saobracaj/MainLeget/Drumski/VanGabaritni.cs#L49) |
| DRU.22 | Van Gabaritni | NALOG ZA DRUMSKI TRANSPORT | Cerada › NALOG ZA DRUMSKI TRANSPORT | [`NalogZaDrumski(null, {1,2})`](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs) | podmeni | [VanGabaritni.cs:60](../Saobracaj/MainLeget/Drumski/VanGabaritni.cs#L60) |
| DRU.23 | Van Gabaritni | UNOS PREVOZNIK/KAMIONER | Cerada › UNOS PREVOZNIK/KAMIONER | [`Dokumenta.frmAutomobiliDrumski(null, {1,2})`](../Saobracaj/Drumski/frmAutomobiliDrumski.cs) | ugrađeno | [VanGabaritni.cs:71](../Saobracaj/MainLeget/Drumski/VanGabaritni.cs#L71) |
| DRU.24 | Van Gabaritni | NALOG ZA FAKTURISANJE | — | — | nema funkcije | nema Click |
| DRU.25 | Nalog za drumski transport | Kreiraj novi | — | [`Drumski.frmDrumski1(…, "NOVINALOG", …)`](../Saobracaj/Drumski/frmDrumski1.cs), posle pitanja | ugrađeno | [NalogZaDrumski.cs:38](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L38) |
| DRU.26 | Nalog za drumski transport | Izmeni postojeći | — | [`Drumski.frmPregledNalogaDrumski(…, "Izmeni")`](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs) | ugrađeno | [NalogZaDrumski.cs:149](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L149) |
| DRU.27 | Nalog za drumski transport | Otkaži postojeći | — | [`Drumski.frmPregledNalogaDrumski(…, true, "Otkazi")`](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs) | ugrađeno | [NalogZaDrumski.cs:167](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L167) |
| DRU.28 | Nalog za drumski transport | TRANSPORTNI NALOZI UVOZ | — | [`Drumski.frmPregledNalogaDrumski(…, {1}, "TransportUvoz")`](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs) | ugrađeno | [NalogZaDrumski.cs:155](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L155) |
| DRU.29 | Nalog za drumski transport | TRANSPORTNI NALOZI IZVOZ | — | [`Drumski.frmPregledNalogaDrumski(…, {0}, "TransportIzvoz")`](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs) | ugrađeno | [NalogZaDrumski.cs:32](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L32) |
| DRU.30 | Nalog za drumski transport | TRANSPORTNI NALOZI DIREKTNI (3P) | — | [`Drumski.frmPregledNalogaDrumski(…, {2,3,4,5}, "TransportDirektni")`](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs) | ugrađeno | [NalogZaDrumski.cs:161](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L161) |

- Podmeni „Nalog za drumski transport“ (DRU.25–30) je isti iz Cerade, Platformi i Van Gabaritnog (DRU.11, 16, 22). Tip vozila prosleđuje pozivalac: `{2}`, `{1}` ili `null, {1,2}`. Na steku je uvek `Cerada › NALOG ZA DRUMSKI TRANSPORT`, a pločice otvaraju forme sa `ShowChild`, bez provere.
- DRU.06 i INT.05 otvaraju istu formu TerminalPriv. U Drumskom je to samo pregled (`true`), a u Intermodalnom pun režim.
- Kartica „Terminal temp“ za Drumski se pravi skriptom `Klijent\Izlaz\Drumski_Terminal_temp_prava_2026_12.sql`, koja nije u git-u.

### 3.3 Železnički transport

Pločice pravi `ZeleznickiKartice.Dodaj` ([ZeleznickiKartice.cs:63](../Saobracaj/MainLeget/Zeleznicki/ZeleznickiKartice.cs#L63)). Tekst pločice je i naziv kartice. Kartice pravi [Zeleznicki_Meni_2026_12.sql](../Saobracaj/Zeleznicki/SQL/Zeleznicki_Meni_2026_12.sql) i svih 32 naziva se slaže sa pločicama. Nazivi su namerno bez dijakritika, jer su to nazivi kartica. Sve stavke se otvaraju ugrađeno, sa proverom prava.

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| ZEL.01 | — | Sifarnici | Sifarnici | [`ZeleznickiSifarnici()`](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs) | podmeni | [Zeleznicki1.cs:19](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L19) |
| ZEL.02 | — | Dokumenta | Dokumenta | [`ZeleznickiDokumenta()`](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs) | podmeni | [Zeleznicki1.cs:20](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L20) |
| ZEL.03 | — | Analize | Analize | [`ZeleznickiAnalize()`](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs) | podmeni | [Zeleznicki1.cs:21](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L21) |
| ZEL.04 | Sifarnici | Statusi vozova | Sifarnici › Statusi vozova | [`ZelSifarnikForma(ZelSifarnici.StatusiVozova())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:50](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L50) |
| ZEL.05 | Sifarnici | Tipovi prevoza | Sifarnici › Tipovi prevoza | [`ZelSifarnikForma(ZelSifarnici.TipoviPrevoza())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:51](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L51) |
| ZEL.06 | Sifarnici | Razlozi | Sifarnici › Razlozi | [`ZelSifarnikForma(ZelSifarnici.Razlozi())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:52](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L52) |
| ZEL.07 | Sifarnici | Tipovi telegrama | Sifarnici › Tipovi telegrama | [`ZelSifarnikForma(ZelSifarnici.TipoviTelegrama())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:53](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L53) |
| ZEL.08 | Sifarnici | Serije vagona | Sifarnici › Serije vagona | [`ZelSifarnikForma(ZelSifarnici.SerijeVagona())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:54](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L54) |
| ZEL.09 | Sifarnici | NHM | Sifarnici › NHM | [`Sifarnici.frmNHM()`](../Saobracaj/Sifarnici/frmNHM.cs) | ugrađeno | [Zeleznicki1.cs:55](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L55) |
| ZEL.10 | Sifarnici | Stanice | Sifarnici › Stanice | [`ZelSifarnikForma(ZelSifarnici.Stanice())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:56](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L56) |
| ZEL.11 | Sifarnici | Veze mreze | Sifarnici › Veze mreze | [`ZelSifarnikForma(ZelSifarnici.VezeMreze())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:57](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L57) |
| ZEL.12 | Sifarnici | Serije lokomotiva | Sifarnici › Serije lokomotiva | [`ZelSifarnikForma(ZelSifarnici.SerijeLokomotiva())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:58](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L58) |
| ZEL.13 | Sifarnici | Lokomotive | Sifarnici › Lokomotive | [`ZelSifarnikForma(ZelSifarnici.Lokomotive())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:59](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L59) |
| ZEL.14 | Sifarnici | Zaposleni (pregled) | Sifarnici › Zaposleni (pregled) | [`ZelSifarnikForma(ZelSifarnici.ZaposleniPregled())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:60](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L60) |
| ZEL.15 | Sifarnici | Grupe aktivnosti | Sifarnici › Grupe aktivnosti | [`ZelSifarnikForma(ZelSifarnici.GrupeAktivnosti())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:61](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L61) |
| ZEL.16 | Sifarnici | Vrste aktivnosti | Sifarnici › Vrste aktivnosti | [`ZelSifarnikForma(ZelSifarnici.VrsteAktivnosti())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:62](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L62) |
| ZEL.17 | Sifarnici | Cene rada | Sifarnici › Cene rada | [`ZelSifarnikForma(ZelSifarnici.CeneRada())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:63](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L63) |
| ZEL.18 | Sifarnici | Radna mesta | Sifarnici › Radna mesta | [`ZelSifarnikForma(ZelNalogSifarnici.RadnaMesta())`](../Saobracaj/Zeleznicki/Forme/ZelSifarnikForma.cs) | ugrađeno | [Zeleznicki1.cs:64](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L64) |
| ZEL.19 | Dokumenta | Registar pruga | Dokumenta › Registar pruga | [`frmZelRegistar()`](../Saobracaj/Zeleznicki/Forme/frmZelRegistar.cs) | ugrađeno | [Zeleznicki1.cs:72](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L72) |
| ZEL.20 | Dokumenta | Mreza i stanice | Dokumenta › Mreza i stanice | [`frmZelMreza()`](../Saobracaj/Zeleznicki/Forme/frmZelMreza.cs) | ugrađeno | [Zeleznicki1.cs:73](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L73) |
| ZEL.21 | Dokumenta | Telegrami | Dokumenta › Telegrami | [`frmZelTelegrami()`](../Saobracaj/Zeleznicki/Forme/frmZelTelegrami.cs) | ugrađeno | [Zeleznicki1.cs:74](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L74) |
| ZEL.22 | Dokumenta | Trase | Dokumenta › Trase | [`frmZelTrase()`](../Saobracaj/Zeleznicki/Forme/frmZelTrase.cs) | ugrađeno | [Zeleznicki1.cs:75](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L75) |
| ZEL.23 | Dokumenta | Train | Dokumenta › Train | [`frmZelTrain()`](../Saobracaj/Zeleznicki/Forme/frmZelTrain.cs) | ugrađeno | [Zeleznicki1.cs:76](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L76) |
| ZEL.24 | Dokumenta | Nalozi za prevoz | Dokumenta › Nalozi za prevoz | [`frmZelNalozi()`](../Saobracaj/Zeleznicki/Forme/frmZelNalozi.cs) | ugrađeno | [Zeleznicki1.cs:77](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L77) |
| ZEL.25 | Dokumenta | TrainList | Dokumenta › TrainList | [`frmZelTrainList()`](../Saobracaj/Zeleznicki/Forme/frmZelTrainList.cs) | ugrađeno | [Zeleznicki1.cs:78](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L78) |
| ZEL.26 | Dokumenta | Teretnice | Dokumenta › Teretnice | [`frmZelTeretnice()`](../Saobracaj/Zeleznicki/Forme/frmZelTeretnice.cs) | ugrađeno | [Zeleznicki1.cs:79](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L79) |
| ZEL.27 | Dokumenta | Prijava masinovodje | Dokumenta › Prijava masinovodje | [`frmZelPrijave()`](../Saobracaj/Zeleznicki/Forme/frmZelPrijave.cs) | ugrađeno | [Zeleznicki1.cs:80](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L80) |
| ZEL.28 | Dokumenta | Prijave terenaca | Dokumenta › Prijave terenaca | [`frmZelSmene()`](../Saobracaj/Zeleznicki/Forme/frmZelSmene.cs) | ugrađeno | [Zeleznicki1.cs:81](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L81) |
| ZEL.29 | Analize | Analiza prijava masinovodja | Analize › Analiza prijava masinovodja | [`frmZelPrijaveAnaliza()`](../Saobracaj/Zeleznicki/Forme/frmZelPrijaveAnaliza.cs) | ugrađeno | [Zeleznicki1.cs:89](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L89) |
| ZEL.30 | Analize | Analiza prijava terenaca | Analize › Analiza prijava terenaca | [`frmZelSmeneAnaliza()`](../Saobracaj/Zeleznicki/Forme/frmZelSmeneAnaliza.cs) | ugrađeno | [Zeleznicki1.cs:90](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L90) |
| ZEL.31 | Analize | Pregled zeleznickog saobracaja | Analize › Pregled zeleznickog saobracaja | [`frmZelPregled()`](../Saobracaj/Zeleznicki/Forme/frmZelPregled.cs) | ugrađeno | [Zeleznicki1.cs:91](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L91) |
| ZEL.32 | Analize | Dashboard | Analize › Dashboard | [`frmZelDashboard()`](../Saobracaj/Zeleznicki/Forme/frmZelDashboard.cs) | ugrađeno | [Zeleznicki1.cs:92](../Saobracaj/MainLeget/Zeleznicki/Zeleznicki1.cs#L92) |

### 3.4 Operacije skladišta

Prava se proveravaju samo na tri pločice prvog nivoa. Sve ispod njih se otvara bez provere, a na steku ostaje kartica sa prvog nivoa.

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| SKL.01 | — | Carinsko skladište | Carinsko skladište | [`CarinskoSkladiste()`](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs) | podmeni | [SkladistaMain.cs:33](../Saobracaj/Skladista%20main/SkladistaMain.cs#L33) |
| SKL.02 | — | Komercijalno skladište | Komercijalno skladište | [`KomercijalnoSkladiste()`](../Saobracaj/Skladista%20main/KomercijalnoSkladiste.cs) | podmeni | [SkladistaMain.cs:44](../Saobracaj/Skladista%20main/SkladistaMain.cs#L44) |
| SKL.03 | — | Komercijalni nalozi | **Radni nalozi** | [`NalogZaKomercijalni()`](../Saobracaj/Skladista%20main/NalogZaKomercijalni.cs) | podmeni | [SkladistaMain.cs:22](../Saobracaj/Skladista%20main/SkladistaMain.cs#L22) |
| SKL.04 | — | Fakturisanje | — | — | nema funkcije | nema Click |
| SKL.05 | — | Ostala skladišta | — | — | nema funkcije | nema Click |
| SKL.06 | — | Definisanje / predefinisanje pozicija | — | — | nema funkcije | nema Click |
| SKL.07 | Carinsko skladište | Prijem robe | — | [`CarinskoSkladistePregled("Prijem")`](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs) | ugrađeno | [CarinskoSkladiste.cs:26](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs#L26) |
| SKL.08 | Carinsko skladište | Otprema robe | — | [`CarinskoSkladistePregled("Otprema")`](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs) | ugrađeno | [CarinskoSkladiste.cs:34](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs#L34) |
| SKL.09 | Carinsko skladište | Pretovar robe | — | [`CarinskoSkladistePregled("Pretovar")`](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs) | ugrađeno | [CarinskoSkladiste.cs:42](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs#L42) |
| SKL.10 | Carinsko skladište | Upravljanje skladištem | — | — | nema funkcije | nema Click |
| SKL.11 | Carinsko skladište | Magacinska knjiga | — | [`frmCarinskaKnjiga()`](../Saobracaj/Skladista%20main/frmCarinskaKnjiga.cs) | ugrađeno | [CarinskoSkladiste.cs:50](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs#L50) |
| SKL.12 | Carinsko skladište | Pregled lagera robe | — | [`Dokumenta.PregledLagera("Magacinski broj")`](../Saobracaj/Skladista%20main/Dokumenta/PregledLagera.cs) | ugrađeno | [CarinskoSkladiste.cs:59](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs#L59) |
| SKL.13 | Carinsko skladište | Pregled kartica po klijentu | — | [`Dokumenta.PregledLagera("Partner")`](../Saobracaj/Skladista%20main/Dokumenta/PregledLagera.cs) | ugrađeno | [CarinskoSkladiste.cs:67](../Saobracaj/Skladista%20main/CarinskoSkladiste.cs#L67) |
| SKL.14 | Carinsko skladište | Pregled nerazduženih C7/SD koje uskoro ističu | — | [`frmSkladistenjeC7()`](../Saobracaj/Skladista%20main/frmSkladistenjeC7.cs) | ugrađeno | [CarinskoSkladiste.NerazduzeniC7.cs:9](../Saobracaj/Skladista%20main/CarinskoSkladiste.NerazduzeniC7.cs#L9) |
| SKL.15 | Carinsko skladište | Kartica prometa | — | [`MagacinskaKnjigaCarinska()`](../Saobracaj/Skladista%20main/MagacinskaKnjigaCarinska.cs) | ugrađeno | [CarinskoSkladiste.Knjiga.cs:39](../Saobracaj/Skladista%20main/CarinskoSkladiste.Knjiga.cs#L39) |
| SKL.16 | Carinsko skladište | 3D mapa polja | — | [`Mapa3D.Mapa3DFRM()`](../Saobracaj/Mapa3D/Mapa3DFRM.cs) | ugrađeno | [Mapa3DDugme.cs:37](../Saobracaj/Mapa3D/Mapa3DDugme.cs#L37) |
| SKL.17 | Komercijalno skladište | Prijem robe | — | [`KomercijalnoSkladistePregled("Prijem")`](../Saobracaj/Skladista%20main/KomercijalnoSkladistePregled.cs) | ugrađeno | [KomercijalnoSkladiste.cs:22](../Saobracaj/Skladista%20main/KomercijalnoSkladiste.cs#L22) |
| SKL.18 | Komercijalno skladište | Otprema robe | — | — | nema funkcije | nema Click |
| SKL.19 | Komercijalno skladište | Pretovar robe | — | — | nema funkcije | nema Click |
| SKL.20 | Komercijalno skladište | Upravljanje skladištem | — | — | nema funkcije | nema Click |
| SKL.21 | Komercijalno skladište | Magacinska knjiga | — | — | nema funkcije | nema Click |
| SKL.22 | Komercijalno skladište | Pregled lagera robe | — | — | nema funkcije | nema Click |
| SKL.23 | Komercijalno skladište | Pregled kartica po klijentu | — | — | nema funkcije | nema Click |
| SKL.24 | Komercijalno skladište | Pregled nerazduženih C7/SD koje uskoro ističu | — | — | nema funkcije | nema Click |
| SKL.25 | Komercijalno skladište | 3D mapa polja | — | [`Mapa3D.Mapa3DFRM()`](../Saobracaj/Mapa3D/Mapa3DFRM.cs) | ugrađeno | [Mapa3DDugme.cs:37](../Saobracaj/Mapa3D/Mapa3DDugme.cs#L37) |
| SKL.26 | Komercijalni nalozi | Kreiraj novi | — | [`TipSkladista("Direktni")`](../Saobracaj/Skladista%20main/TipSkladista.cs) | podmeni | [NalogZaKomercijalni.cs:73](../Saobracaj/Skladista%20main/NalogZaKomercijalni.cs#L73) |
| SKL.27 | Komercijalni nalozi | Izmeni postojeći | — | — | nema funkcije | nema Click |
| SKL.28 | Komercijalni nalozi | Otkaži postojeći | — | — | nema funkcije | nema Click |
| SKL.29 | Komercijalni nalozi | Skladišni nalozi uvoz | — | [`PregledKomercijalnihNaloga("Uvoz")`](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs) | ugrađeno | [NalogZaKomercijalni.cs:22](../Saobracaj/Skladista%20main/NalogZaKomercijalni.cs#L22) |
| SKL.30 | Komercijalni nalozi | Skladišni nalozi izvoz | — | [`PregledKomercijalnihNaloga("Izvoz")`](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs) | ugrađeno | [NalogZaKomercijalni.cs:32](../Saobracaj/Skladista%20main/NalogZaKomercijalni.cs#L32) |
| SKL.31 | Komercijalni nalozi | Skladišni nalozi direktni (3P) | — | [`PregledKomercijalnihNaloga("Direktni")`](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs) | ugrađeno | [NalogZaKomercijalni.cs:52](../Saobracaj/Skladista%20main/NalogZaKomercijalni.cs#L52) |
| SKL.32 | Komercijalni nalozi › Kreiraj novi | Carinsko skladište | — | [`RadniNaloziSkladista("Carinsko", "Direktni")`](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs) | podmeni | [TipSkladista.cs:36](../Saobracaj/Skladista%20main/TipSkladista.cs#L36) |
| SKL.33 | Komercijalni nalozi › Kreiraj novi | Komercijalno skladište | — | [`RadniNaloziSkladista("Komercijalno", "Direktni")`](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs) | podmeni | [TipSkladista.cs:59](../Saobracaj/Skladista%20main/TipSkladista.cs#L59) |
| SKL.34 | Kreiraj novi › Carinsko ili Komercijalno | Prijem | — | [`frmNalogPrijem("Novi", "Prijem", Vrsta, Ulaz, 0, null)`](../Saobracaj/Skladista%20main/frmNalogPrijem.cs) | ugrađeno | [RadniNaloziSkladista.cs:42](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs#L42) |
| SKL.35 | Kreiraj novi › Carinsko ili Komercijalno | Otprema | — | [`Dokumenta.Otprema(0, Ulaz, Vrsta, Korisnik)`](../Saobracaj/Skladista%20main/Dokumenta/Otprema.cs) | ugrađeno | [RadniNaloziSkladista.cs:53](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs#L53) |
| SKL.36 | Kreiraj novi › Carinsko ili Komercijalno | Pretovar | — | [`Dokumenta.Pretovar(0, Ulaz, Vrsta)`](../Saobracaj/Skladista%20main/Dokumenta/Pretovar.cs) | ugrađeno | [RadniNaloziSkladista.cs:63](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs#L63) |
| SKL.37 | Kreiraj novi › Carinsko ili Komercijalno | Interni prenos | — | [`Dokumenta.InterniPrenos(0, Ulaz, Vrsta)`](../Saobracaj/Skladista%20main/Dokumenta/InterniPrenos.cs) | ugrađeno | [RadniNaloziSkladista.cs:73](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs#L73) |
| SKL.38 | Kreiraj novi › Carinsko ili Komercijalno | Vanredni poslovi | — | [`Dokumenta.VanredniPoslovi(0, Ulaz, Vrsta)`](../Saobracaj/Skladista%20main/Dokumenta/VanredniPoslovi.cs) | ugrađeno | [RadniNaloziSkladista.cs:83](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs#L83) |
| SKL.39 | Kreiraj novi › Carinsko ili Komercijalno | Interni poslovi | — | [`Dokumenta.InterniPoslovi(0, Ulaz, Vrsta)`](../Saobracaj/Skladista%20main/Dokumenta/InterniPoslovi.cs) | ugrađeno | [RadniNaloziSkladista.cs:93](../Saobracaj/Skladista%20main/RadniNaloziSkladista.cs#L93) |

- SKL.03: pločica piše „Komercijalni nalozi“, a kartica je zakucana na „Radni nalozi“. Na ekranu za prava korisnik vidi drugi naziv nego u meniju.
- SKL.15, SKL.16 i SKL.25 se prave u kodu, SKL.16 i SKL.25 preko `Mapa3DDugme.Plocica`. Uređivanje 3D mape posebno proverava karticu „Mapa – Uređivanje“ (modul Administracija).
- SKL.29 je samo pregled: sve akcije na toj listi javljaju da nisu za uvoz.
- SKL.34–39: isti podmeni (`RadniNaloziSkladista`) za carinsko i komercijalno skladište, sa drugom `Vrsta`.

### 3.5 Intermodalni terminal

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| INT.01 | — | Komercijalni nalozi | Komercijalni nalozi | [`IntermodalniKomN()`](../Saobracaj/MainLeget/Intermodalni/IntermodalniKomN.cs) | podmeni | [Intermodalni1.cs:23](../Saobracaj/MainLeget/Intermodalni/Intermodalni1.cs#L23) |
| INT.02 | — | Booking | — | — | nema funkcije | nema Click |
| INT.03 | — | Vozni planovi | Vozni planovi | [`VozniPlanovi()`](../Saobracaj/MainLeget/Intermodalni/VozniPlanovi.cs) | podmeni | [Intermodalni1.cs:33](../Saobracaj/MainLeget/Intermodalni/Intermodalni1.cs#L33) |
| INT.04 | — | Baza svih kontejnera | — | — | nema funkcije | nema Click |
| INT.05 | — | Terminal temp | Terminal temp | [`RNI.frmTerminalPrivremeni()`](../Saobracaj/RNI/frmTerminalPrivremeni.cs), pun režim | ugrađeno | [Intermodalni1.cs:43](../Saobracaj/MainLeget/Intermodalni/Intermodalni1.cs#L43) |
| INT.06 | Komercijalni nalozi | Kreiraj novi | — | — | nema funkcije | nema Click |
| INT.07 | Komercijalni nalozi | Izmeni postojeći | — | — | nema funkcije | nema Click |
| INT.08 | Komercijalni nalozi | Otkaži postojeći | — | — | nema funkcije | nema Click |
| INT.09 | Komercijalni nalozi | Lista otvorenih naloga | — | [`Uvoz.frmRadniNalogInterniPregled(Korisnik)`](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs) | ugrađeno | [IntermodalniKomN.cs:34](../Saobracaj/MainLeget/Intermodalni/IntermodalniKomN.cs#L34) |
| INT.10 | Komercijalni nalozi | Lista realizovanih naloga | — | — | nema funkcije | nema Click |
| INT.11 | Komercijalni nalozi | Lista svih naloga | Komercijalni nalozi › Lista svih naloga | [`Uvoz.frmRadniNalogInterniPregled(Korisnik)`](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs) | ugrađeno | [IntermodalniKomN.cs:23](../Saobracaj/MainLeget/Intermodalni/IntermodalniKomN.cs#L23) |
| INT.12 | Vozni planovi | Kreiraj novi | — | — | nema funkcije | nema Click |
| INT.13 | Vozni planovi | Izmeni postojeći | — | — | nema funkcije | nema Click |
| INT.14 | Vozni planovi | Otkaži postojeći | — | — | nema funkcije | nema Click |
| INT.15 | Vozni planovi | Lista otvorenih naloga | — | — | nema funkcije | nema Click |
| INT.16 | Vozni planovi | Lista realizovanih naloga | — | — | nema funkcije | nema Click |
| INT.17 | Vozni planovi | Lista svih naloga | — | — | nema funkcije | nema Click |

- INT.05: forma TerminalPriv, **ne menja se**.
- INT.09 i INT.11 otvaraju isti ekran, sa istim argumentima. INT.09 je poseban prozor bez provere prava (MDI-popis M-01), pa zaobilazi pravo na INT.11.
- INT.03: podmeni „Vozni planovi“ ima šest pločica sa tekstovima prepisanim iz Komercijalnih naloga i nijedna nema funkciju.

### 3.6 Prijem i otprema vozova

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| VOZ.01 | — | Prijem | Prijem | [`frmVozPrijem()`](../Saobracaj/MainLeget/Prijemiotpremavozova/frmVozPrijem.cs) | podmeni | [PrijemIOtpremaVozova1.cs:103](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L103) |
| VOZ.02 | — | Otprema | Otprema | [`frmVozOtprema()`](../Saobracaj/MainLeget/Prijemiotpremavozova/frmVozOtprema.cs) | podmeni | [PrijemIOtpremaVozova1.cs:114](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L114) |
| VOZ.03 | — | Zadaci intermodalni dispećer *(skrivena)* | Zadaci intermodalni dispećer | [`Uvoz.frmRadniNalogInterniPregled(Korisnik)`](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs) | ugrađeno | [PrijemIOtpremaVozova1.cs:59](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L59) |
| VOZ.04 | — | Pregled naloga *(skrivena)* | Pregled naloga | [`frmPrijemIOtpremaVozova3()`](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova3.cs) | podmeni | [PrijemIOtpremaVozova1.cs:37](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L37) |
| VOZ.05 | — | Dodatne usluge *(skrivena)* | Dodatne usluge | [`Uvoz.frmDodatneUsluge()`](../Saobracaj/Uvoz/frmDodatneUsluge.cs) | ugrađeno | [PrijemIOtpremaVozova1.cs:92](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L92) |
| VOZ.06 | — | Depo cnt *(skrivena)* | Depo cnt | [`frmPrijemIOtpremaVozova2()`](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova2.cs) | podmeni | [PrijemIOtpremaVozova1.cs:26](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L26) |
| VOZ.07 | — | Voz *(skrivena)* | Voz | [`frmPrijemIOtpremaVozova4()`](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs) | podmeni | [PrijemIOtpremaVozova1.cs:48](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L48) |
| VOZ.08 | — | Terminal central (arhiv) *(skrivena)* | Terminal central (arhiv) | [`Uvoz.frmKontejnerTekuceArhiv()`](../Saobracaj/Uvoz/frmKontejnerTekuceArhiv.cs) | ugrađeno | [PrijemIOtpremaVozova1.cs:79](../Saobracaj/MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs#L79) |
| VOZ.09 | Prijem | Spisak vozova | — | — | nema funkcije | nema Click |
| VOZ.10 | Prijem | Pregledač | — | — | nema funkcije | nema Click |
| VOZ.11 | Prijem | Dodatne usluge | — | — | nema funkcije | nema Click |
| VOZ.12 | Otprema | Spisak vozova | — | — | nema funkcije | nema Click |
| VOZ.13 | Otprema | Pregledač | — | — | nema funkcije | nema Click |
| VOZ.14 | Otprema | Dodatne usluge | — | — | nema funkcije | nema Click |
| VOZ.15 | Depo cnt *(skriven)* | Pregled skladišta | Depo cnt › Pregled skladišta | [`TerminalMap.TerminalMapFRM()`](../Saobracaj/TerminalMap/TerminalMapFRM.cs) | ugrađeno | [frmPrijemIOtpremaVozova2.cs:24](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova2.cs#L24) |
| VOZ.16 | Depo cnt *(skriven)* | Popis cnt | Depo cnt › Popis cnt | [`Dokumenta.frmPopisKonterjnera()`](../Saobracaj/Dokumenta/frmPopisKonterjnera.cs) | ugrađeno | [frmPrijemIOtpremaVozova2.cs:35](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova2.cs#L35) |
| VOZ.17 | Depo cnt *(skriven)* | CIR | Depo cnt › CIR | [`frmCIRPregled()`](../Saobracaj/TrackModal/Dokumeta/frmCIRPregled.cs) | ugrađeno | [frmPrijemIOtpremaVozova2.cs:48](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova2.cs#L48) |
| VOZ.18 | Pregled naloga *(skriven)* | Pregled radnih naloga | Pregled naloga › Pregled radnih naloga | [`RadniNalozi.frmAnalizaRadnihNaloga()`](../Saobracaj/RadniNalozi/frmAnalizaRadnihNaloga.cs) | ugrađeno | [frmPrijemIOtpremaVozova3.cs:23](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova3.cs#L23) |
| VOZ.19 | Pregled naloga *(skriven)* | Dogovoreni poslovi izvoza | Pregled naloga › Dogovoreni poslovi izvoza | [`Izvoz.DogovoreniPosloviIzvoza()`](../Saobracaj/Izvoz/DogovoreniPosloviIzvoza.cs) | ugrađeno | [frmPrijemIOtpremaVozova3.cs:36](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova3.cs#L36) |
| VOZ.20 | Voz *(skriven)* | Dopuna plana praznim cnt | Voz › Dopuna plana praznim cnt | [`Izvoz.frmDopunaPlanaPraznimIzvoz()`](../Saobracaj/Izvoz/frmDopunaPlanaPraznimIzvoz.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:26](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L26) |
| VOZ.21 | Voz *(skriven)* | RN prijem voza | Voz › RN prijem voza | [`RadniNalozi.RN1PrijemVoza()`](../Saobracaj/RadniNalozi/RN1PrijemVoza.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:39](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L39) |
| VOZ.22 | Voz *(skriven)* | RN otprema voza | Voz › RN otprema voza | [`RadniNalozi.RN2OtpremaVoza()`](../Saobracaj/RadniNalozi/RN2OtpremaVoza.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:51](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L51) |
| VOZ.23 | Voz *(skriven)* | Vozovi | Voz › Vozovi | [`frmVoz(Korisnik)`](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:62](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L62) |
| VOZ.24 | Voz *(skriven)* | Pregled vozova | Voz › Pregled vozova | [`frmPregledVozova(Korisnik)`](../Saobracaj/TrackModal/Dokumeta/frmPregledVozova.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:75](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L75) |
| VOZ.25 | Voz *(skriven)* | Gate in voz | Voz › Gate in voz | [`frmPrijemVozomPregled(Korisnik)`](../Saobracaj/Dokumenta/frmPrijemVozomPregled.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:87](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L87) |
| VOZ.26 | Voz *(skriven)* | Gate out voz | Voz › Gate out voz | [`frmPregledOtpreme(Korisnik)`](../Saobracaj/Dokumenta/frmPregledOtpreme.cs) | ugrađeno | [frmPrijemIOtpremaVozova4.cs:99](../Saobracaj/MainLeget/Prijemiotpremavozova/frmPrijemIOtpremaVozova4.cs#L99) |

- VOZ.03–08 su u Designer-u `Visible = false` i nigde se ne uključuju, pa su nedostupni i njihovi podmeniji (VOZ.15–26). Ispravka PVZ-22 je na pločicama do kojih korisnik ne može da stigne. **Odluka:** u novom meniju se prikazuju.
- Jedine vidljive pločice, VOZ.01 i VOZ.02, otvaraju menije u kojima nijedna pločica nema Click (VOZ.09–14). Te pločice nisu ni obojene kao „bez funkcije“. Modul danas u novom izgledu nema nijednu radnu funkciju.
- VOZ.18: kartica se u kodu prosleđuje kao `"Pregled radnih naloga "`, sa razmakom na kraju. `NormalizeKey` taj razmak uklanja.
- VOZ.25 i VOZ.26 koriste klase iz `Dokumenta\` (namespace `TrackModal.Dokumeta`). Istoimeni fajlovi u `TrackModal\Dokumeta\` nisu u `.csproj`.
- Na formi se vidi razvojna napomena „Donju dugmad izmaciti / sačekati radi testiranja…“ (PrijemIOtpremaVozova1.Designer.cs:250).

### 3.7 Depo

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| DEP.01 | — | Premeštanje kontejnera | — | — | nema funkcije | nema Click |
| DEP.02 | — | Određivanje pozicija | — | — | nema funkcije | nema Click |
| DEP.03 | — | Pregled depoa | — | — | nema funkcije | nema Click |
| DEP.04 | — | Popis | — | — | nema funkcije | nema Click |
| DEP.05 | — | Pregledač | — | — | nema funkcije | nema Click |
| DEP.06 | — | Dodatne usluge | — | — | nema funkcije | nema Click |
| DEP.07 | — | Baza svih kontejnera | — | — | nema funkcije | nema Click |

Pločice nisu obojene kao „bez funkcije“. U folderu `MainLeget\Depocnt` postoje meniji `frmDepoCnt1` do `frmDepocnt4` sa povezanim formama, ali ih niko ne otvara (odeljak 5).

### 3.8 Prijem i otprema kamiona

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| KAM.01 | — | PLATFORMA | PLATFORMA | [`frmPrijemIOtpremaPlatforma()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs) | podmeni | [frmPrijemIOtpremaKamiona1.cs:79](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaKamiona1.cs#L79) |
| KAM.02 | — | CERADA | CERADA | [`frmPrijemIOtpremaCerada()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs) | podmeni | [frmPrijemIOtpremaKamiona1.cs:96](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaKamiona1.cs#L96) |
| KAM.03 | — | KAPIJA | — | — | nema funkcije | nema Click |
| KAM.04 | — | PREGLEDAČ | — | [`Pregledac()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/Pregledac.cs) | ugrađeno | [frmPrijemIOtpremaKamiona1.cs:63](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaKamiona1.cs#L63) |
| KAM.05 | PLATFORMA | Prijem | — | [`frmPlatforma()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPlatforma.cs) | ugrađeno | [frmPrijemIOtpremaPlatforma.cs:23](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs#L23) |
| KAM.06 | PLATFORMA | Otprema | — | [`frmPlatformaOtprema()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPlatformaOtprema.cs) | ugrađeno | [frmPrijemIOtpremaPlatforma.cs:33](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs#L33) |
| KAM.07 | PLATFORMA | Vaga | — | [`Izvoz.VaganjePregled()`](../Saobracaj/Izvoz/VaganjePregled.cs) | ugrađeno | [frmPrijemIOtpremaPlatforma.cs:28](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs#L28) |
| KAM.08 | CERADA | Prijem | — | [`frmCerada()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmCerada.cs) | ugrađeno | [frmPrijemIOtpremaCerada.cs:22](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs#L22) |
| KAM.09 | CERADA | Otprema | — | [`frmCeradaOtprema()`](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmCeradaOtprema.cs) | ugrađeno | [frmPrijemIOtpremaCerada.cs:28](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs#L28) |
| KAM.10 | CERADA | Vaga | — | [`Izvoz.VaganjePregled(2)`](../Saobracaj/Izvoz/VaganjePregled.cs) | ugrađeno | [frmPrijemIOtpremaCerada.cs:34](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs#L34) |

- KAM.04 (MDI-popis M-05): od 25.12.2026 ugrađena preko `OtvoriIzForme`, bez provere prava (kartica PREGLEDAČ nije proverena u bazi).
- KAM.05–07 su ugrađene 17.12.2026 (M-06 do M-08), bez sopstvene kartice. KAM.08–10 rade iste radnje za ceradu, ali kao prozor ili dijalog.

### 3.9 Operacije pretovari

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| PRE.01 | — | Pretovar | Pretovar | [`PretovariPrijem()`](../Saobracaj/MainLeget/Pretovari/PretovariPrijem.cs) | podmeni | [PretovariMain.cs:33](../Saobracaj/MainLeget/Pretovari/PretovariMain.cs#L33) |
| PRE.02 | — | Skladišta | Skladišta | [`frmPretovariSkladista()`](../Saobracaj/MainLeget/Pretovari/frmPretovariSkladista.cs) | podmeni | [PretovariMain.cs:22](../Saobracaj/MainLeget/Pretovari/PretovariMain.cs#L22) |
| PRE.03 | Pretovar | Prijem | — | [`frmPretovarPrijem()`](../Saobracaj/MainLeget/Pretovari/frmPretovarPrijem.cs) | ugrađeno | [PretovariPrijem.cs:21](../Saobracaj/MainLeget/Pretovari/PretovariPrijem.cs#L21) |
| PRE.04 | Pretovar | Otprema | — | — | nema funkcije | nema Click |
| PRE.05 | Pretovar | Komercijalni nalozi | — | — | nema funkcije | nema Click |
| PRE.06 | Skladišta | Carinsko skladište | — | — | nema funkcije | nema Click |
| PRE.07 | Skladišta | Komercijalno skladište | — | — | nema funkcije | nema Click |
| PRE.08 | Skladišta | Komercijalni nalozi | — | — | nema funkcije | nema Click |
| PRE.09 | Skladišta | Fakturisanje | — | — | nema funkcije | nema Click |
| PRE.10 | Skladišta | Ostala skladišta | — | — | nema funkcije | nema Click |
| PRE.11 | Skladišta | Predefinisanje pozicija | — | — | nema funkcije | nema Click |

PRE.02 proverava pravo da bi se ušlo u meni u kome nijedna pločica nema funkciju. PRE.03: MDI-popis M-04.

### 3.10 Kapija

Kapija nema nijednu proveru prava. Modul se vidi samo uz pravo na modul „Kapija“, ali klik na njega ne postavlja `_currentMainId`.

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| KPA.01 | — | Novi dolazak | — | [`Kapija.frmKamionDetalji()`](../Saobracaj/Kapija/frmKamionDetalji.cs) | ugrađeno | [frmKapija1.cs:22](../Saobracaj/MainLeget/Kapija/frmKapija1.cs#L22) |
| KPA.02 | — | Izmeni postojeći | — | — | nema funkcije | nema Click |
| KPA.03 | — | Izbriši postojeći | — | — | nema funkcije | nema Click |
| KPA.04 | — | Lista naloga u najavi | — | [`Kapija.frmKapijaOtvoreniNalozi()`](../Saobracaj/Kapija/frmKapijaOtvoreniNalozi.cs) | ugrađeno | [frmKapija1.cs:34](../Saobracaj/MainLeget/Kapija/frmKapija1.cs#L34) |
| KPA.05 | — | Lista naloga Parking | — | — | nema funkcije | nema Click |
| KPA.06 | — | Lista svih naloga | — | [`Kapija.frmPregledKamiona()`](../Saobracaj/Kapija/frmPregledKamiona.cs) | ugrađeno | [frmKapija1.cs:28](../Saobracaj/MainLeget/Kapija/frmKapija1.cs#L28) |

KPA.04 (MDI-popis M-02) i KPA.06 imaju u Designer-u velika slova („u NAJAVI“, „SVIH“). Tekst menja `frmKapija1.Sava.cs`.

### 3.11 Održavanje

Pločice se prave u kodu ([frmSERMeni.cs:32](../Saobracaj/Servis/frmSERMeni.cs#L32)). Sve proveravaju istu karticu, **Delovi** (`SERPrava.Pregled`). Uža prava (magacioner, nabavka, korekcija, odobravanja) proveravaju se u samim formama. Kartice pravi [SER_MagacinDelova_2026_11.sql](../Saobracaj/Servis/SER_MagacinDelova_2026_11.sql).

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| ODR.01 | — | Zalihe i šifarnik | **Delovi** | [`Servis.frmSERZalihe()`](../Saobracaj/Servis/frmSERZalihe.cs) | ugrađeno | [frmSERMeni.cs:32](../Saobracaj/Servis/frmSERMeni.cs#L32) |
| ODR.02 | — | Izdatnice i prijemi | **Delovi** | [`Servis.frmSERPromet()`](../Saobracaj/Servis/frmSERPromet.cs) | ugrađeno | [frmSERMeni.cs:33](../Saobracaj/Servis/frmSERMeni.cs#L33) |
| ODR.03 | — | Potrebe za nabavkom (n) | **Delovi** | [`Servis.frmSERNabavka()`](../Saobracaj/Servis/frmSERNabavka.cs) | ugrađeno | [frmSERMeni.cs:34](../Saobracaj/Servis/frmSERMeni.cs#L34) |
| ODR.04 | — | Popis zaliha | **Delovi** | [`Servis.frmSERPopis()`](../Saobracaj/Servis/frmSERPopis.cs) | ugrađeno | [frmSERMeni.cs:35](../Saobracaj/Servis/frmSERMeni.cs#L35) |
| ODR.05 | — | Radni nalozi | **Delovi** | [`Servis.frmSERNalozi()`](../Saobracaj/Servis/frmSERNalozi.cs) | ugrađeno | [frmSERMeni.cs:36](../Saobracaj/Servis/frmSERMeni.cs#L36) |
| ODR.06 | — | Korekcije zaliha (n) | **Delovi** | [`Servis.frmSERKorekcije()`](../Saobracaj/Servis/frmSERKorekcije.cs) | ugrađeno | [frmSERMeni.cs:37](../Saobracaj/Servis/frmSERMeni.cs#L37) |
| ODR.07 | — | Obaveštenja (n) | **Delovi** | [`Servis.frmSERObavestenja()`](../Saobracaj/Servis/frmSERObavestenja.cs) | ugrađeno | [frmSERMeni.cs:38](../Saobracaj/Servis/frmSERMeni.cs#L38) |
| ODR.08 | — | Sredstva i plan održavanja | **Delovi** | [`Servis.frmSERSifarnici()`](../Saobracaj/Servis/frmSERSifarnici.cs) | ugrađeno | [frmSERMeni.cs:39](../Saobracaj/Servis/frmSERMeni.cs#L39) |

„(n)“ je broj otvorenih stavki. Dodaje se na tekst samo kad je veći od nule.

### 3.12 HR modul

Pločice se prave u kodu ([frmHRMeni.cs:32](../Saobracaj/HR/frmHRMeni.cs#L32)). Kartice pravi skripta [HR_Modul_2026_10.sql](../Saobracaj/HR/HR_Modul_2026_10.sql), a dopunjuje [HR_Modul_Faza2_2026_10.sql](../Saobracaj/HR/HR_Modul_Faza2_2026_10.sql).

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| HRM.01 | — | Zaposleni | Zaposleni | [`HR.frmHRZaposleniLista()`](../Saobracaj/HR/frmHRZaposleniLista.cs) | ugrađeno | [frmHRMeni.cs:32](../Saobracaj/HR/frmHRMeni.cs#L32) |
| HRM.02 | — | Evidencija rada | Evidencija rada | [`HR.frmHREvidencijaRada()`](../Saobracaj/HR/frmHREvidencijaRada.cs) | ugrađeno | [frmHRMeni.cs:33](../Saobracaj/HR/frmHRMeni.cs#L33) |
| HRM.03 | — | Zahtevi za GO (n) | **Odobravanje zahteva** | [`HR.frmHRGOZahtevi()`](../Saobracaj/HR/frmHRGOZahtevi.cs) | ugrađeno | [frmHRMeni.cs:34](../Saobracaj/HR/frmHRMeni.cs#L34) |
| HRM.04 | — | Godišnji odmori | Godišnji odmori | [`HR.frmHRGOPravo()`](../Saobracaj/HR/frmHRGOPravo.cs) | ugrađeno | [frmHRMeni.cs:35](../Saobracaj/HR/frmHRMeni.cs#L35) |
| HRM.05 | — | Kontrolna tabla rokova | Kontrolna tabla rokova | [`HR.frmHRKontrolnaTabla()`](../Saobracaj/HR/frmHRKontrolnaTabla.cs) | ugrađeno | [frmHRMeni.cs:36](../Saobracaj/HR/frmHRMeni.cs#L36) |
| HRM.06 | — | Zahtevi za nabavku | Zahtevi za nabavku | [`HR.frmHRZahteviLista()`](../Saobracaj/HR/frmHRZahteviLista.cs) | ugrađeno | [frmHRMeni.cs:37](../Saobracaj/HR/frmHRMeni.cs#L37) |
| HRM.07 | — | Pravila odobravanja | Pravila odobravanja | [`HR.frmHRSifarnici(true)`](../Saobracaj/HR/frmHRSifarnici.cs) | ugrađeno | [frmHRMeni.cs:38](../Saobracaj/HR/frmHRMeni.cs#L38) |
| HRM.08 | — | Šifarnici HR | Šifarnici HR | [`HR.frmHRSifarnici(false)`](../Saobracaj/HR/frmHRSifarnici.cs) | ugrađeno | [frmHRMeni.cs:39](../Saobracaj/HR/frmHRMeni.cs#L39) |
| HRM.09 | — | HR log | HR log | [`HR.frmHRLog()`](../Saobracaj/HR/frmHRLog.cs) | ugrađeno | [frmHRMeni.cs:40](../Saobracaj/HR/frmHRMeni.cs#L40) |

Kartice „Osetljivi podaci“, „Obrada nabavke“, „Zaključavanje meseca“ i „Beleške o radu“ nemaju pločicu. To su samo prava koja se proveravaju u formama.

### 3.13 Podešavanja sistema

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| POD.01 | — | Zone | Zone | [`TrackModal.Sifarnici.frmZone()`](../Saobracaj/TrackModal/Sifarnici/frmZone.cs) | ugrađeno | [Podesavanje1.cs:85](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L85) |
| POD.02 | — | Lokacije | Lokacije | [`TrackModal.Sifarnici.SkladisteGrupa()`](../Saobracaj/TrackModal/Sifarnici/SkladisteGrupa.cs) | ugrađeno | [Podesavanje1.cs:102](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L102) |
| POD.03 | — | Objekti | Objekti | [`TrackModal.Sifarnici.frmSkladisteObjekat()`](../Saobracaj/TrackModal/Sifarnici/frmSkladisteObjekat.cs) | ugrađeno | [Podesavanje1.cs:114](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L114) |
| POD.04 | — | Polja | Polja | [`frmSkladista(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmSkladista.cs) | ugrađeno | [Podesavanje1.cs:126](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L126) |
| POD.05 | — | Pozicije | Pozicije | [`frmPozicija(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmPozicija.cs) | ugrađeno | [Podesavanje1.cs:137](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L137) |
| POD.06 | — | Tipovi kontejnera | Tipovi kontejnera | [`frmTipKontejnera(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmTipKontejnera.cs) | ugrađeno | [Podesavanje1.cs:148](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L148) |
| POD.07 | — | Partneri | Partneri | [`Sifarnici.frmPartnerji()`](../Saobracaj/Sifarnici/frmPartnerji.cs) | ugrađeno | [Podesavanje1.cs:165](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.cs#L165) |
| POD.08 | — | Jedinice mere | Jedinice mere | [`Sifarnici.frmJediniceMere()`](../Saobracaj/Sifarnici/frmJediniceMere.cs) | ugrađeno | [Podesavanje1.Sifarnici.cs:15](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.Sifarnici.cs#L15) |
| POD.09 | — | Valute | Valute | [`Izvoz.frmValute()`](../Saobracaj/Izvoz/frmValute.cs) | ugrađeno | [Podesavanje1.Sifarnici.cs:16](../Saobracaj/MainLeget/Podesavanjesistema/Podesavanje1.Sifarnici.cs#L16) |
| — | — | Carina | Carina | [`SifarniciGrupa`](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs) | podmeni | [SifarniciGrupa.cs:46](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L46) |
| — | — | Usluge i scenariji | Usluge i scenariji | [`SifarniciGrupa`](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs) | podmeni | [SifarniciGrupa.cs:52](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L52) |
| — | — | Kontejneri i roba | Kontejneri i roba | [`SifarniciGrupa`](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs) | podmeni | [SifarniciGrupa.cs:57](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L57) |
| — | — | Transport | Transport | [`SifarniciGrupa`](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs) | podmeni | [SifarniciGrupa.cs:66](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L66) |
| — | — | Skladište | Skladište | [`SifarniciGrupa`](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs) | podmeni | [SifarniciGrupa.cs:74](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L74) |
| — | — | CIR | CIR | [`SifarniciGrupa`](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs) | podmeni | [SifarniciGrupa.cs:78](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L78) |
| POD.10 | Carina | Carinarnice | Carina › Carinarnice | [`Uvoz.Carinarnice()`](../Saobracaj/Uvoz/Carinarnice.cs) | ugrađeno | [SifarniciGrupa.cs:47](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L47) |
| POD.11 | Carina | Vrste carinskih postupaka | Carina › Vrste carinskih postupaka | [`Uvoz.frmVrstaCarinskogPostupka()`](../Saobracaj/Uvoz/frmVrstaCarinskogPostupka.cs) | ugrađeno | [SifarniciGrupa.cs:48](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L48) |
| POD.12 | Carina | Vrste postupaka uvoza | Carina › Vrste postupaka uvoza | [`Uvoz.frmVrstePostupakaUvoz()`](../Saobracaj/Uvoz/frmVrstePostupakaUvoz.cs) | ugrađeno | [SifarniciGrupa.cs:49](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L49) |
| POD.13 | Carina | Inspekcijski tretman | Carina › Inspekcijski tretman | [`Izvoz.frmInspekciskiTretman()`](../Saobracaj/Izvoz/frmInspekciskiTretman.cs) | ugrađeno | [SifarniciGrupa.cs:50](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L50) |
| POD.14 | Carina | Tipovi komercijalnih dokumenata | Carina › Tipovi komercijalnih dokumenata | [`Sifarnici.frmTipKomercijalnogDokumenta()`](../Saobracaj/Sifarnici/frmTipKomercijalnogDokumenta.cs) | ugrađeno | [SifarniciGrupa.cs:51](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L51) |
| POD.15 | Usluge i scenariji | Vrste manipulacija | Usluge i scenariji › Vrste manipulacija | [`Testiranje.Sifarnici.frmVrstaManipulacije(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmVrstaManipulacije.cs) | ugrađeno | [SifarniciGrupa.cs:53](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L53) |
| POD.16 | Usluge i scenariji | Grupe manipulacija | Usluge i scenariji › Grupe manipulacija | [`TrackModal.Sifarnici.frmGrupaVrsteManipulacije()`](../Saobracaj/TrackModal/Sifarnici/frmGrupaVrsteManipulacije.cs) | ugrađeno | [SifarniciGrupa.cs:54](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L54) |
| POD.17 | Usluge i scenariji | Scenariji | Usluge i scenariji › Scenariji | [`Sifarnici.frmScenario()`](../Saobracaj/Sifarnici/frmScenario.cs) | ugrađeno | [SifarniciGrupa.cs:55](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L55) |
| POD.18 | Usluge i scenariji | Organizacione jedinice | Usluge i scenariji › Organizacione jedinice | [`Testiranje.Sifarnici.frmOrganizacionaJedinica(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmOrganizacionaJedinica.cs) | ugrađeno | [SifarniciGrupa.cs:56](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L56) |
| POD.19 | Kontejneri i roba | Kvalitet kontejnera | Kontejneri i roba › Kvalitet kontejnera | [`Uvoz.frmuvKvalitetKontejnera()`](../Saobracaj/Uvoz/frmuvKvalitetKontejnera.cs) | ugrađeno | [SifarniciGrupa.cs:58](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L58) |
| POD.20 | Kontejneri i roba | Statusi kontejnera | Kontejneri i roba › Statusi kontejnera | [`Sifarnici.frmKontejnerStatus()`](../Saobracaj/Sifarnici/frmKontejnerStatus.cs) | ugrađeno | [SifarniciGrupa.cs:59](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L59) |
| POD.21 | Kontejneri i roba | Načini pakovanja | Kontejneri i roba › Načini pakovanja | [`Uvoz.fruvNacinPakovanja()`](../Saobracaj/Uvoz/fruvNacinPakovanja.cs) | ugrađeno | [SifarniciGrupa.cs:60](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L60) |
| POD.22 | Kontejneri i roba | Vrste robe ADR | Kontejneri i roba › Vrste robe ADR | [`Uvoz.frmVrstaRobeADR()`](../Saobracaj/Uvoz/frmVrstaRobeADR.cs) | ugrađeno | [SifarniciGrupa.cs:61](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L61) |
| POD.23 | Kontejneri i roba | Vrste robe HS | Kontejneri i roba › Vrste robe HS | [`Uvoz.frmVrstaRobeHS()`](../Saobracaj/Uvoz/frmVrstaRobeHS.cs) | ugrađeno | [SifarniciGrupa.cs:62](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L62) |
| POD.24 | Kontejneri i roba | Dirigacija kontejnera | Kontejneri i roba › Dirigacija kontejnera | [`Uvoz.frmDirigacijaKontejneraZa()`](../Saobracaj/Uvoz/frmDirigacijaKontejneraZa.cs) | ugrađeno | [SifarniciGrupa.cs:63](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L63) |
| POD.25 | Kontejneri i roba | Napomene za pozicioniranje | Kontejneri i roba › Napomene za pozicioniranje | [`Uvoz.frmNapomenaZaPozicioniranje()`](../Saobracaj/Uvoz/frmNapomenaZaPozicioniranje.cs) | ugrađeno | [SifarniciGrupa.cs:64](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L64) |
| POD.26 | Kontejneri i roba | Predefinisane poruke | Kontejneri i roba › Predefinisane poruke | [`Testiranje.Sifarnici.frmPredefinisanePoruke()`](../Saobracaj/TrackModal/Sifarnici/frmPredefinisanePoruke.cs) | ugrađeno | [SifarniciGrupa.cs:65](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L65) |
| POD.27 | Transport | Vrste vozila | Transport › Vrste vozila | [`Drumski.frmVrstaVozila()`](../Saobracaj/Drumski/frmVrstaVozila.cs) | ugrađeno | [SifarniciGrupa.cs:67](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L67) |
| POD.28 | Transport | Statusi vozila | Transport › Statusi vozila | [`Drumski.frmStatusVozila()`](../Saobracaj/Drumski/frmStatusVozila.cs) | ugrađeno | [SifarniciGrupa.cs:68](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L68) |
| POD.29 | Transport | Kontejnerski terminali | Transport › Kontejnerski terminali | [`Uvoz.frmKontejnerskiTerminali()`](../Saobracaj/Uvoz/frmKontejnerskiTerminali.cs) | ugrađeno | [SifarniciGrupa.cs:69](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L69) |
| POD.30 | Transport | Brodovi | Transport › Brodovi | [`Uvoz.Brodovi()`](../Saobracaj/Uvoz/Brodovi.cs) | ugrađeno | [SifarniciGrupa.cs:70](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L70) |
| POD.31 | Transport | Krajnje destinacije | Transport › Krajnje destinacije | [`Sifarnici.KrajnjeDestinacije()`](../Saobracaj/Sifarnici/KrajnjeDestinacije.cs) | ugrađeno | [SifarniciGrupa.cs:71](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L71) |
| POD.32 | Transport | Stanice | Transport › Stanice | [`Sifarnici.frmStanice()`](../Saobracaj/Sifarnici/frmStanice.cs) | ugrađeno | [SifarniciGrupa.cs:72](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L72) |
| POD.33 | Transport | Serije kola | Transport › Serije kola | [`Uvoz.frmSerijeKola()`](../Saobracaj/Uvoz/frmSerijeKola.cs) | ugrađeno | [SifarniciGrupa.cs:73](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L73) |
| POD.34 | Skladište | Tipovi zona | Skladište › Tipovi zona | [`TrackModal.Sifarnici.frmTipZone(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmTipZone.cs) | ugrađeno | [SifarniciGrupa.cs:75](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L75) |
| POD.35 | Skladište | Tipovi skladišta | Skladište › Tipovi skladišta | [`TrackModal.Sifarnici.frmTipSkladista(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmTipSkladista.cs) | ugrađeno | [SifarniciGrupa.cs:76](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L76) |
| POD.36 | Skladište | Matični podaci | Skladište › Matični podaci | [`Sifarnici.frmMaticniPodatki()`](../Saobracaj/Sifarnici/frmMaticniPodatki.cs) | ugrađeno | [SifarniciGrupa.cs:77](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L77) |
| POD.37 | CIR | Greške | CIR › Greške | [`Testiranje.Sifarnici.frmGreske(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmGreske.cs) | ugrađeno | [SifarniciGrupa.cs:79](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L79) |
| POD.38 | CIR | Delovi | CIR › Delovi | [`Testiranje.Sifarnici.frmDelovi(Korisnik)`](../Saobracaj/TrackModal/Sifarnici/frmDelovi.cs) | ugrađeno | [SifarniciGrupa.cs:80](../Saobracaj/MainLeget/Podesavanjesistema/SifarniciGrupa.cs#L80) |

- Kartice POD.08 i POD.09 pravi `Podesavanja_JM_Valute_2026_12.sql` (kartice 210 i 211 na TESTIRANJE).
- Grupe (podmeni) i kartice POD.10–POD.38 pravi `Podesavanja_Sifarnici_2026_12.sql` (28.12.2026; na TESTIRANJE grupe su kartice 251–256, šifarnici 257–285): grupa je kartica prvog nivoa, šifarnik je kartica u grupi. To su šifarnici koje Leget forme koriste, a ranije su bili samo u starom meniju (MainP).
- Kartice POD.03–05 pravi `HijerarhijaSkladista_2026_10.sql`, pored svake kartice „Lokacije“.
- Za Zone, Lokacije, Tipove kontejnera i Partnere skripta u repou ne postoji. Pretpostavka je da već postoje u bazi.

### 3.14 Administracija

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| ADM.01 | — | Korisnici | Korisnici | [`Administracija.frmKorisnici()`](../Saobracaj/Administracija/frmKorisnici.cs) | ugrađeno | [Administracija1.cs:18](../Saobracaj/Administracija/Administracija1.cs#L18) |
| ADM.02 | — | Prava | Prava | [`AdministracijaPravoPristupa(Korisnik)`](../Saobracaj/MainLeget/AdministracijaPravoPristupa.cs) | ugrađeno | [Administracija1.cs:28](../Saobracaj/Administracija/Administracija1.cs#L28) |
| ADM.03 | — | Podešavanja | Podešavanja | [`Administracija.frmPodesavanja()`](../Saobracaj/Administracija/frmPodesavanja.cs) | ugrađeno | [Administracija1.cs:39](../Saobracaj/Administracija/Administracija1.cs#L39) |

Kartica „Mapa – Uređivanje“ (modul Administracija) nema pločicu. To je samo pravo za uređivanje 3D mape. Oznaka ADM.01 iz kataloga nije ista stvar kao ispravka ADM-01 u `AdministracijaPravoPristupa.cs`.

### 3.15 VSD (izlazi iz Leget+, faza 3a)

Modul se vidi samo kad je firma VSD. Tri forme ispod otvaraju se **samo** iz `VSDMain`. Nema ih u `Main.cs`, `MainP.cs`, `Main2.cs` ni u `TrackModal\Main.cs`, pa pre uklanjanja iz `NewMain` moraju dobiti ulaz u starom izgledu.

| ID | Grupa | Stavka | Kartica | Forma | Otvaranje | Kod |
|---|---|---|---|---|---|---|
| VSD.01 | — | Planovi mesečni | — | [`VSD.frmPlan()`](../Saobracaj/VSD/frmPlan.cs) | ugrađeno | [VSDMain.cs:26](../Saobracaj/VSD/VSDMain.cs#L26) |
| VSD.02 | — | Dnevni uvoz | — | [`VSD.frmDnevniExcel()`](../Saobracaj/VSD/frmDnevniExcel.cs) | ugrađeno | [VSDMain.cs:20](../Saobracaj/VSD/VSDMain.cs#L20) |
| VSD.03 | — | Dnevne analize | — | [`VSD.DnevniAnaliza()`](../Saobracaj/VSD/DnevniAnaliza.cs) | ugrađeno | [VSDMain.cs:32](../Saobracaj/VSD/VSDMain.cs#L32) |
| VSD.04 | — | E mail | — | — | nema funkcije | nema Click |
| VSD.05 | — | Brendovi | — | — | nema funkcije | nema Click |
| VSD.06 | — | Kadrovi | — | — | nema funkcije | nema Click |

## 4. Ekrani koje radne forme otvaraju u glavnom prozoru

Ovo nisu stavke menija. To su dugmad u radnim formama koja otvaraju drugu formu ugrađenu (`OtvoriFormuBezPrava`, `ShowChild`, `OtvoriIzForme`), bez provere prava i bez nove kartice. U fazi 2 svaki od ovih poziva otvara nov jezičak. Forma otvorena za drugi zapis dobija svoj jezičak.

| Modul | Izvorna forma | Dugme | Ciljna forma | Kod |
|---|---|---|---|---|
| Op. skladišta | `CarinskoSkladistePregled` | Magacinski predmet (na listi Otprema: „Otvori nalog“) | `frmNalogPrijem(…)` ili `Dokumenta.Otprema(…)`, po tipu reda | [CarinskoSkladistePregled.cs:105](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs#L105) |
| Op. skladišta | `CarinskoSkladistePregled` | Radni nalozi | `ViljuskaristiPregled(ID)` | [CarinskoSkladistePregled.cs:161](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs#L161) |
| Op. skladišta | `CarinskoSkladistePregled` | Prijemnica | `Dokumenta.Prijemnica(Tip, Vrsta, ID)` | [CarinskoSkladistePregled.cs:175](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs#L175) |
| Op. skladišta | `CarinskoSkladistePregled` | Novi nalog otpreme | `Dokumenta.Otprema(0, "Direktni", "Carinsko", …)` | [CarinskoSkladistePregled.Otprema.cs:45](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.Otprema.cs#L45) |
| Op. skladišta | `KomercijalnoSkladistePregled` | Magacinski predmet | `frmNalogPrijem(…)` ili `Dokumenta.Otprema(…)` | [KomercijalnoSkladistePregled.cs:75](../Saobracaj/Skladista%20main/KomercijalnoSkladistePregled.cs#L75) |
| Op. skladišta | `KomercijalnoSkladistePregled` | Prijemnica | `Dokumenta.Prijemnica(Tip, Vrsta, ID)` | [KomercijalnoSkladistePregled.cs:133](../Saobracaj/Skladista%20main/KomercijalnoSkladistePregled.cs#L133) |
| Op. skladišta | `PregledKomercijalnihNaloga` | Otvori | `frmNalogPrijem(…)`, `Dokumenta.Otprema(…)`, `TipSkladista(ID, Ulaz)` | [PregledKomercijalnihNaloga.cs:197](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs#L197) |
| Op. skladišta | `Dokumenta.Otprema` | Izaberi sa lagera | `OtpremaLager(…)` | [Otprema.cs:1851](../Saobracaj/Skladista%20main/Dokumenta/Otprema.cs#L1851) |
| Op. skladišta | `Dokumenta.Otprema` | Idi na otpremnicu | `Dokumenta.Otpremnica(Tip, Vrsta, ID)` | [Otprema.cs:1904](../Saobracaj/Skladista%20main/Dokumenta/Otprema.cs#L1904) |
| Op. skladišta | `Dokumenta.Otprema` | Prikaži na mapi | `Mapa3DFRM.ZaPalete(…)` | [Otprema.Mapa3D.cs:35](../Saobracaj/Skladista%20main/Dokumenta/Otprema.Mapa3D.cs#L35) |
| Op. skladišta | `Dokumenta.Prijemnica` | Mapa pozicija | `TerminalMap.TerminalMapFRM()` | [Prijemnica.cs:1489](../Saobracaj/Skladista%20main/Dokumenta/Prijemnica.cs#L1489) |
| više modula | `TerminalMapFRM` | 3D prikaz (stavka menija) | `Mapa3D.Mapa3DFRM` | [TerminalMapFRM.Sava.cs:23](../Saobracaj/TerminalMap/TerminalMapFRM.Sava.cs#L23) |
| Podešavanja | `frmSkladista` (Polja) | 3D mapa | `Mapa3D.Mapa3DFRM(planId)` | [Mapa3DPoljeVeza.cs:71](../Saobracaj/Mapa3D/Mapa3DPoljeVeza.cs#L71) |
| Vozovi | `frmVoz` | UVOZ-FORMIRANJE PLANA | `Uvoz.frmFormiranjePlana(plan)` | [frmVoz.cs:1220](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1220) |
| Vozovi | `frmVoz` | IZVOZ - FORMIRANJE PLANA | `Izvoz.frmFormiranjePlanaIzvoz(plan)` | [frmVoz.cs:1254](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1254) |
| Vozovi | `frmFormiranjePlana` | Otvori plan | `Uvoz.frmUvozKonacna(plan, kor)` | [frmFormiranjePlana.cs:638](../Saobracaj/Uvoz/frmFormiranjePlana.cs#L638) |
| Vozovi | `frmFormiranjePlanaIzvoz` | Otvori plan | `Izvoz.frmIzvozKonacna(plan)` | [frmFormiranjePlanaIzvoz.cs:772](../Saobracaj/Izvoz/frmFormiranjePlanaIzvoz.cs#L772) |
| Vozovi | `frmUvozKonacna` | DRUMSKE USLUGE | `Uvoz.frmPregledKontejneraDrumskeUsluge(…)` | [UvozKonacna.cs:4256](../Saobracaj/Uvoz/UvozKonacna.cs#L4256) |
| Vozovi | `frmIzvozKonacna` | Otprema kontejnera Terminal | `Izvoz.frmOtpremaVozaIzPlana()` | [frmIzvozKonacna.cs:2784](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2784) |
| Vozovi | `frmIzvozKonacna` | Drumske usluge | `Izvoz.frmIzvozPregledKontejneraDrumskeUsluge(…)` | [frmIzvozKonacna.cs:2905](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2905) |
| Logistika izvoza | `frmGrupniUnosPoljaIzvoz` | Pusti Drumski uslugu | `Izvoz.frmIzvozPregledKontejneraDrumskeUsluge(0, …)` | [frmGrupniUnosPoljaIzvoz.cs:3930](../Saobracaj/Izvoz/frmGrupniUnosPoljaIzvoz.cs#L3930) |
| HR | `frmHRZaposleniLista`, `frmHRGOPravo`, `frmHRKontrolnaTabla`, `frmHRZahteviLista`, `frmHRZahtev`, `frmHRZaposleni` | novi, dupli klik, Zahtevi, Kopiraj | `frmHRZaposleni`, `frmHRGOZahtevi`, `frmHRZahtev` | preko [HRStil.cs:190](../Saobracaj/HR/HRStil.cs#L190) (9 mesta) |
| Održavanje | `frmSERZalihe`, `frmSERNalozi`, `frmSERNabavka`, `frmSERObavestenja` | novi, dupli klik, Otvori deo | `frmSERDeo`, `frmSERNalog`, `frmSERNarudzbenica` | preko [SERStil.cs:219](../Saobracaj/Servis/SERStil.cs#L219) (6 mesta) |

- Lanac „Vozovi“ počinje u `frmVoz` (VOZ.23), a ta pločica je danas skrivena.
- `frmGrupniUnosPoljaIzvoz` je uvek poseban prozor, pa `OtvoriIzForme` u njemu otvara prozor.
- Svi ostali pozivi (`Show`, `ShowDialog`) iz radnih formi su u [MDI-popis.md](MDI-popis.md).

## 5. Meniji do kojih se iz NewMain ne stiže

| Forma | Fajl | Šta ima |
|---|---|---|
| `frmDepoCnt1`, `frmDepocnt2`, `frmDepocnt4` | `MainLeget\Depocnt\` | ne otvara ih nijedan kod; pločice sa `OtvoriFormuSaPravom` (Pregled skladišta, Popis cnt, CIR, Interni prenos…) i poruke „U izradi…“ |
| `frmDepocnt3` | `MainLeget\Depocnt\frmDepocnt3.cs` | otvara ga samo `frmDepoCnt1` |
| `frmPrijemIOtpremaVozova2/3/4` | `MainLeget\Prijemiotpremavozova\` | dostupni samo kroz skrivene pločice VOZ.06, VOZ.04, VOZ.07 |
| `frmPrijemIOtpremaKamiona2/3/4` | `MainLeget\PrijemIOtpremaKamiona\` | Izvoz, Brodar, RN; ne otvara ih nijedan kod. U `…Kamiona4.cs:39` pločica „Prijem platforme “ šalje tuđu karticu |
| `Pretovari1`, `Pretovari2` | `MainLeget\Pretovari\` | `Pretovari1` ne otvara niko, a `Pretovari2` otvara samo `Pretovari1` |
| `NalogIzvozaZaOtpremu` | `MainLeget\Izvoz\NalogIzvozaZaOtpremu.cs` | nije meni, nego dijalog za izbor (ShowDialog iz `frmProdajniNalogIzvozTabela`) |
| `ZeleznickiUIzradi`, `ZeleznickiKartice.DodajUIzradi` | `MainLeget\Zeleznicki\ZeleznickiKartice.cs:93` | ne koriste se |
| ceo folder `Skladista\` (stari `Skladista`, `CarinskoSkladiste`, `MainRN`, `TipRN`, `RnCS`, `RNCSPregled`, …) | `Skladista\` | `Saobracaj.Skladista.Skladista` ne pravi niko. Klase se zovu isto kao nove u `Skladista main\` |
| `Skladista main\Dokumenta\Prijem.cs` | | svi pozivi su zakomentarisani |

## 6. Kartice koje kod traži

Svaka stavka sa proverom prava zahteva karticu na tačno ovoj putanji. Upit 5 u [MENI-PRAVA-PREGLED.sql](MENI-PRAVA-PREGLED.sql) ispisuje celo stablo iz baze radi poređenja.

| Modul | Prvi nivo (Parent NULL) | Drugi nivo | Skripta u repou |
|---|---|---|---|
| Logistika izvoza | Porudžbenica; Formiranje naloga za otpremu | Porudžbenica › Kreiraj novi, Izmeni postojeći, Otkaži postojeći; Formiranje naloga za otpremu › Kreiraj novi, Izmeni postojeći, Otkaži postojeći, Lista SVIH naloga | nema |
| Drumski transport | Cerada; NALOG ZA FAKTURISANJE; Terminal temp | Cerada › STATUSI VOZILA, PROVERA RASPOLOŽIVOSTI VOZILA, FORMIRANJE TRANSPORTNOG NALOGA, NALOG ZA DRUMSKI TRANSPORT, UNOS PREVOZNIK/KAMIONER | samo „Terminal temp“ (`Klijent\Izlaz`, van git-a) |
| Železnički transport | Sifarnici; Dokumenta; Analize | 29 kartica, kao u tabeli 3.3 | `Zeleznicki_Meni_2026_12.sql` |
| Operacije skladišta | Carinsko skladište; Komercijalno skladište; Radni nalozi | — | nema |
| Intermodalni terminal | Komercijalni nalozi; Vozni planovi; Terminal temp | Komercijalni nalozi › Lista svih naloga | nema |
| Prijem i otprema vozova | Prijem; Otprema; Zadaci intermodalni dispećer; Pregled naloga; Dodatne usluge; Depo cnt; Voz; Terminal central (arhiv) | Depo cnt › 3; Pregled naloga › 2; Voz › 7 (tabela 3.6) | samo provera: `PVZ_KarticeVoz_Provera_2026_12.sql` |
| Prijem i otprema kamiona | PLATFORMA; CERADA | — | nema |
| Operacije pretovari | Pretovar; Skladišta | — | nema |
| Održavanje | Delovi | — | `SER_MagacinDelova_2026_11.sql` |
| HR modul | Zaposleni; Evidencija rada; Odobravanje zahteva; Godišnji odmori; Kontrolna tabla rokova; Zahtevi za nabavku; Pravila odobravanja; Šifarnici HR; HR log | — | `HR_Modul_2026_10.sql`, `HR_Modul_Faza2_2026_10.sql` |
| Podešavanja sistema | Zone; Lokacije; Objekti; Polja; Pozicije; Tipovi kontejnera; Partneri; Jedinice mere; Valute; Carina; Usluge i scenariji; Kontejneri i roba; Transport; Skladište; CIR | grupe › 29 šifarnika (POD.10–POD.38) | delimično (JM/Valute; Objekti/Polja/Pozicije; `Podesavanja_Sifarnici_2026_12.sql` za grupe) |
| Administracija | Korisnici; Prava; Podešavanja | — | `Administracija1.sql`, `HR_Modul_Faza2_2026_10.sql` |

Kapija i VSD ne traže kartice, samo pravo na modul. Dijakritici se ne izjednačavaju: „Carinsko skladiste“ bez š se ne poklapa sa pločicom.

## 7. Uočeni problemi

Sve je nađeno čitanjem koda, ništa nije pokretano. Ništa od ovoga nije ispravljeno.

### 7.1 Utiču na novi meni (faze 2 i 3)

| # | Problem | Kod | Predlog za redizajn |
|---|---|---|---|
| P1 | Pet pločica u Drumskom proverava tuđu karticu (DRU.02–04 → „Cerada“; DRU.12 i DRU.18 → „UNOS PREVOZNIK/KAMIONER“). Prava za Platforme, Van Gabaritni i fakturisanje zato ne mogu da se dodele posebno | [Drumski1.cs:65](../Saobracaj/MainLeget/Drumski/Drumski1.cs#L65), [Cerade.cs:79](../Saobracaj/MainLeget/Drumski/Cerade.cs#L79), [Platforma.cs:92](../Saobracaj/MainLeget/Drumski/Platforma.cs#L92) | katalog zadržava današnje kartice; ispravka je odluka korisnika (Drumski se ne menja) |
| P2 | Naziv kartice nije tekst pločice (SKL.03, HRM.03, ODR.01–08) | | katalog čuva tekst i naziv kartice odvojeno |
| P3 | „Početni meni“ ne prazni `_karticaStack` ni istoriju. Posle dubljeg ulaska pločica traži karticu pod pogrešnim roditeljem i javlja „Kartica … nije pronađena“ | [NewMain.cs:465](../Saobracaj/MainLeget/NewMain.cs#L465) | u fazi 2 svaki jezičak pamti svoj modul i putanju kartice |
| P4 | Prelaz u drugi modul ne briše istoriju. „Nazad“ vraća meni starog modula, a `_currentMainId` je već novog. Primer: Intermodalni › Drumski › Nazad › „Terminal temp“ proverava Drumski karticu (samo pregled), a otvara pun režim | [NewMain.cs:1263](../Saobracaj/MainLeget/NewMain.cs#L1263) | isto kao P3 |
| P5 | `OtvoriFormuSaPravom` gura karticu pre pravljenja forme. Ako konstruktor baci izuzetak, kartica ostaje na steku | [NewMain.cs:347](../Saobracaj/MainLeget/NewMain.cs#L347) | gurati tek kad je forma napravljena |
| P6 | Kapija ne postavlja `_currentMainId` i ne prazni stek | [NewMain.cs:707](../Saobracaj/MainLeget/NewMain.cs#L707) | novi meni postavlja modul za svaki ulaz |
| P7 | Isti ekran sa i bez prava: INT.09 (Show, bez prava) i INT.11 (sa pravom). KAM.05–07 nemaju sopstvenu karticu | [IntermodalniKomN.cs:34](../Saobracaj/MainLeget/Intermodalni/IntermodalniKomN.cs#L34) | zadržati kako je (pravilo plana), prijaviti korisniku |
| P8 | Skrivene pločice VOZ.03–08 i podmeniji iza njih (18 stavki) | PrijemIOtpremaVozova1.Designer.cs | **odluka:** u novom meniju se prikazuju, uz proveru prava |
| P9 | 60 pločica nema funkciju, a samo deo je narandžast. Neobojeni su ceo Depo, VOZ.09–14, KAM.03, KPA.02/03/05 i PRE.04–11 | | **odluka:** u novom meniju sve dobijaju istu drugu boju, bez oznake u tekstu |
| P10 | Mešani načini otvaranja za iste radnje: CERADA (Show/ShowDialog) prema PLATFORMI (ugrađeno); PRE.03, KPA.04, INT.09 i KAM.04 su `Show` | | faza 5 (ugradnja po MDI-popisu); KAM.04: prvo utvrditi zašto je ugradnja vraćena |
| P11 | VSD dugme se vidi po firmi, preko prava: za VSD i bez prava, za druge firme nikad. Klik boji dugme Depo | [NewMain.cs:105](../Saobracaj/MainLeget/NewMain.cs#L105), [NewMain.cs:1241](../Saobracaj/MainLeget/NewMain.cs#L1241) | faza 3a |
| P12 | „!!!“ zaobilazi karticu Administracija › Prava. Korisnik se prosleđuje različito: malim slovima ovde, a nenormalizovan iz ADM.02 | [NewMain.cs:1196](../Saobracaj/MainLeget/NewMain.cs#L1196), [Administracija1.cs:35](../Saobracaj/Administracija/Administracija1.cs#L35) | ostaje za korisnika `test`, kao danas |
| P13 | „Dashboard“ i `ShowHome` sakrivaju forme iz istorije i brišu istoriju, ali forme ne zatvaraju. One ostaju otvorene u pozadini do odjave, a tada ih zatvara petlja kroz `Application.OpenForms`. Korisnik tada može da dobije pitanje o nesačuvanim izmenama na formi koju odavno ne vidi. Nije probano | [NewMain.cs:428](../Saobracaj/MainLeget/NewMain.cs#L428), [NewMain.cs:1010](../Saobracaj/MainLeget/NewMain.cs#L1010) | faza 2: forma se zatvara kad se zatvori njen jezičak; pri odjavi svaki jezičak dobija `FormClosing` |
| P14 | Za kartice Zone, Lokacije, Tipovi kontejnera i Partneri nema skripte. `HijerarhijaSkladista_2026_10.sql` dodaje Objekti/Polja/Pozicije pored **svake** kartice „Lokacije“, bez filtera po modulu | `TrackModal\Sifarnici\HijerarhijaSkladista_2026_10.sql:423` | proveriti upitom 5 pre faze 3 |

### 7.2 Ostalo uočeno (van redizajna, za posebne zadatke)

- Drumski (ne menja se, samo za evidenciju):
  - Van Gabaritni › NALOG ZA DRUMSKI TRANSPORT › Kreiraj novi pada sa NullReferenceException, jer je `_tipVozila` null ([NalogZaDrumski.cs:44](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L44)).
  - Izbor „B. 3PU“ ne postavlja `DaLiJeUvoz` ([NalogZaDrumski.cs:57](../Saobracaj/MainLeget/Drumski/NalogZaDrumski.cs#L57)); proveriti da li je namerno.
- Operacije skladišta:
  - `KomercijalnoSkladistePregled`: dugmad „Radni nalozi“, „Štampaj“ i „Skeniraj“ imaju handlere, ali nisu povezani u Designer-u.
  - `OJIzdavanja == 4` umesto 7 ([KomercijalnoSkladistePregled.cs:103](../Saobracaj/Skladista%20main/KomercijalnoSkladistePregled.cs#L103)).
  - „Prijemnica“ bez izabranog reda pada (:148).
  - Na listi „Pretovar robe“ dugme „Magacinski predmet“ za red tipa Pretovar ne radi ništa ([CarinskoSkladistePregled.cs:149](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs#L149)).
  - „Osveži“, „Protokol“ i „Završi proces“ nemaju Click.
  - „Idi na otpremnicu“ na novom, nesnimljenom nalogu pada ([Otprema.cs:1909](../Saobracaj/Skladista%20main/Dokumenta/Otprema.cs#L1909)).
  - Vrsta naloga se šalje velikim slovima, „CARINSKO“, a `frmNalogPrijem` poredi „Carinsko“ ([PregledKomercijalnihNaloga.cs:222](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs#L222)); treba proveriti.
  - Grana Otprema za izvoz je mrtva, jer je `tipRN = "Prijem"` zakucan ([PregledKomercijalnihNaloga.cs:241](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs#L241)).
- Vozovi:
  - Kad izvozni plan već postoji, `frmVoz` napravi formu i ne prikaže je; uz to prosleđuje ID voza umesto ID plana ([frmVoz.cs:1271](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1271)).
  - `con.Open()` bez zatvaranja ([frmVoz.cs:1220](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1220)).
  - `toolStripButton7_Click` nije vezan ni za jednu kontrolu ([UvozKonacna.cs:3561](../Saobracaj/Uvoz/UvozKonacna.cs#L3561)).
- Duplikati klasa `frmPrijemVozomPregled` i `frmPregledOtpreme` u `TrackModal\Dokumeta\` nisu u `.csproj`. Kad bi se dodali, build bi pao. `FORME-LEGET.md` navodi baš te fajlove.
- Poruke u `NewMain`:
  - Depo javlja „Modul 'Podešavanje sistema' nije pronađen“ ([NewMain.cs:1208](../Saobracaj/MainLeget/NewMain.cs#L1208)).
  - Intermodalni javlja poruku bez zatvorenog navodnika (:1256).
- Naslovi:
  - `Pretovari2` ima naslov „Prijem i otprema kamiona“.
  - Modul se u levom meniju zove „Operacije pretovari“, meni „Operacije pretovara“, a naslov „Pretovari“.
- Skripte u `Klijent\Izlaz` za Drumski upisuju bez kolone ID. Proveriti da li su `mainNoviKartice.ID` i `MainNoviPrava.ID` identity.

## 8. Provera popisa

- Skripta je iz 34 `.Designer.cs` fajla dostupnih menija izvukla sva dugmad (`SfButton` i `Button`), njih **173**. Svako dugme je u tabelama iznad, uključujući skrivena i ona bez Click-a. Tekst se razlikuje samo tamo gde ga menja `PrimeniSava` („SKLADIŠNI NALOZI…“ → „Skladišni nalozi…“, „Definisanje/predefinisanje“ → „Definisanje / predefinisanje“) i gde je `\r\n` zamenjen razmakom.
- Brojke iz odeljka „Ukratko“ su prebrojane iz tabela: radi 152 (106 sa pravom, 46 bez), 60 nema funkciju, 18 skrivenih; ugrađeno 141 (116 formi, 25 podmenija), `Show` 8, `ShowDialog` 3.
- U kodu se pravi **55** pločica, i sve su u tabelama:

  | Modul | Pločica | Izvor |
  |---|---|---|
  | Železnički | 32 | `ZeleznickiKartice` |
  | HR | 9 | `frmHRMeni` |
  | Održavanje | 8 | `frmSERMeni` |
  | Podešavanja | 2 | `Podesavanje1.Sifarnici` |
  | Skladišta | 1 | Kartica prometa |
  | Skladišta | 2 | 3D mapa polja |
  | Drumski | 1 | Terminal temp |

- U zaglavlju su još 2 stavke (Dashboard i „!!!“).
- Ukupno: 173 + 55 + 2 = **230**, koliko ima i redova u katalogu.
- Svaka veza na fajl u ovom dokumentu je proverena: fajl postoji.
- Nije provereno, jer traži bazu: da li kartice iz odeljka 6 postoje i ko ima prava. Za to služi [MENI-PRAVA-PREGLED.sql](MENI-PRAVA-PREGLED.sql).

## 9. SQL za pregled prava

[MENI-PRAVA-PREGLED.sql](MENI-PRAVA-PREGLED.sql) sadrži samo `SELECT` upite. Pokreće se ručno u SSMS-u, nad TESTIRANJE. Promenljiva `@Korisnik` na vrhu bira korisnika, a `NULL` znači sve korisnike.

| Upit | Daje |
|---|---|
| 1 | za korisnika i svaku karticu: da li vidi modul, da li ima pravo na karticu i da li ima pravo i na sve kartice iznad nje (`Dostupna`, pravilo za Ctrl+K) |
| 2 | sažetak po korisniku i modulu: broj kartica, broj sa pravom, pravo na modul, vidljivost |
| 3a–3d | neobični redovi: pravo na karticu koja ne postoji ili je u drugom modulu, pravo bez prava na roditelja, dupli redovi, korisnik koga nema u `Korisnici` |
| 4 | kartice istog naziva pod istim roditeljem (kod uvek uzme prvu) |
| 5 | celo stablo kartica sa brojem korisnika i kartice bez roditelja |

## 10. Odluke i otvorena pitanja

Odluke od 25.12.2026:

1. **Pločice bez funkcije (60)** se u novom meniju prikazuju, obeležene **samo drugom bojom**, bez oznake u tekstu. Klik i dalje ne radi ništa, kao danas.
2. **Skrivene pločice u Prijemu i otpremi vozova** (VOZ.03–08 i podmeniji iza njih, 18 stavki) se u novom meniju **prikazuju** i otvaraju se uz proveru prava, kao što piše u kodu. Njihove kartice moraju postojati u bazi (odeljak 6).
3. **„Drumski se ne menja“** važi samo za forme modula Drumski transport (odeljak 3.2). Forme iz foldera `Drumski\` koje otvaraju drugi moduli **se menjaju** kad dođu na red. Takva je `frmSeniranjeDokumenata`, koju otvara Carinsko skladište.

Otvoreno:

4. **Tuđe kartice u Drumskom (P1):** novi meni ih zadržava, pa se prava ponašaju kao danas. Ispravka traži nove kartice u bazi i odluku korisnika.
5. **Pre faze 3** treba pokrenuti upite 1 i 5 nad TESTIRANJE i poslati rezultat. Tako se vidi da li kartice iz odeljka 6 postoje, uključujući kartice za VOZ.03–26.

## 11. Stanje u kodu (25.12.2026, faze 1–3)

- Klik na modul otvara njegov stari meni sa pločicama (`LogistikaIzvoza1`, `Drumski1`, `SkladistaMain`…), kao pre redizajna. Pločica podmenija otvara sledeći meni u jezičku. Prava se proveravaju isto kao ranije (`OtvoriFormuSaPravom` u menijima). Tako je odlučeno 25.12.2026 („vratiti dugmad“). Ostaju i brojači „(n)“ (Održavanje, HR) i natpis „Podaci modula…“ (Železnički).
- Jezičak nosi tekst pločice. Ista pločica istog menija ne otvara drugi jezičak, nego prikazuje već otvoren.
- Pločice bez Click-a u starim menijima dobijaju narandžastu boju (`SavaTheme.BezFunkcije`), kao ostale pločice bez funkcije (npr. ceo Depo, Prijem › Spisak vozova).
- Pretraga (Ctrl K) traži iz kataloga u [NewMain.Katalog.cs](../Saobracaj/MainLeget/NewMain.Katalog.cs). Proverava pravo na celu putanju kartice. Izmena stavke tamo menja samo pretragu, ne meni modula.
- Pretraga ne nalazi podmenije trećeg nivoa: DRU.25–30 i SKL.32–39.
- Skrivene pločice VOZ.03–08 u starom meniju ostaju skrivene. Pretraga ih nalazi.
