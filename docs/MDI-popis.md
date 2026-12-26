# Forme koje se otvaraju kao poseban prozor (popis za ugradnju u NewMain)

Verzija 1, 14.12.2026. Specifikacija „Comboboxovi-i-MDI“, Zadatak 2 (tačke 2.3 i 2.5). Ovaj dokument ne menja kod.

„Ugraditi“ znači otvoriti formu u glavnom prozoru (`splitContainer3.Panel1`) preko `NewMain.OtvoriFormuSaPravom` ili `OtvoriFormuBezPrava`, sa povratkom na prethodni ekran. Ne uvodi se WinForms `MdiParent`.

## Ukratko

- Iz formi dostupnih u novom izgledu za Leget postoji **297 mesta** na kojima se otvara druga forma sa `Show()` ili `ShowDialog()`. Ciljnih formi je 128.
- Predlog: **20 ugraditi**, **269 ostaviti kao prozor**, **6 odlučuješ ti** (evidencije vozila).
- Od 20 za ugradnju, 10 su pločice menija iz tačke 2.3, a 10 su ekrani otvoreni iz drugih formi (deo B).
- Forme TerminalPriv (`frmTerminalPrivremeni*`, `TerminalPriv*`) nisu u popisu i ne menjaju se.

## A. Pločice menija (tačka 2.3): stanje u kodu

| Br. | Meni | Pločica | Forma | Sada | Napomena |
|---|---|---|---|---|---|
| M-01 | `IntermodalniKomN` | Lista otvorenih naloga | `frmRadniNalogInterniPregled` | **ugrađena 25.12.2026.** | Ista forma se sa susedne pločice (`btmKomercijalni6`) već otvara ugrađena, sa pravom |
| M-02 | `frmKapija1` | Lista naloga u NAJAVI | `frmKapijaOtvoreniNalozi` | **ugrađena 25.12.2026.** | Susedne pločice koriste `ShowChild`, bez provere prava |
| M-03 | `Podesavanje1` | Partneri | `frmPartnerji` | **već ugrađena** | `OtvoriFormuSaPravom`; stari `Show()` je u komentaru. Nema izmene |
| M-04 | `PretovariPrijem` | Prijem | `frmPretovarPrijem` | **ugrađena 25.12.2026.** | |
| M-05 | `frmPrijemIOtpremaKamiona1` | PREGLEDAČ | `Pregledac` | **ugrađena 25.12.2026.** | `OtvoriIzForme`, bez provere prava. Zakomentarisana ugradnja sa pravom i `Show()` su nastali u istom commit-u (feefc8fe), razlog nije zapisan |
| M-06 | `frmPrijemIOtpremaPlatforma` | Prijem | `frmPlatforma` | **ugrađena 17.12.2026.** | `OtvoriIzForme`, bez provere prava (kartica nije proverena) |
| M-07 | isti | Otprema | `frmPlatformaOtprema` | **ugrađena 17.12.2026.** | isto |
| M-08 | isti | Vaga | `VaganjePregled` | **ugrađena 17.12.2026.** | isto; tabela je sada Syncfusion `GridGroupingControl` sa Excel filterom |
| M-09 | `frmPrijemIOtpremaCerada` | Prijem | `frmCerada` | **ugrađena 25.12.2026.** | |
| M-10 | isti | Otprema | `frmCeradaOtprema` | **ugrađena 25.12.2026.** | |
| M-11 | isti | Vaga | `VaganjePregled(2)` | **ugrađena 25.12.2026.** | Posle `ShowDialog` nema koda koji čeka rezultat, pa ugradnja ne menja ponašanje |
| M-12 | `VSD/VSDMain` | Planovi mesečni | `frmPlan` | **ugrađena 25.12.2026.** | Samo za firmu VSD. Ugrađeni su i `frmDnevniExcel` i `DnevniAnaliza` (ranije `ShowDialog`, bez koda koji čeka rezultat) |

**Urađeno 25.12.2026.** Sve pločice menija iz ove tabele otvaraju formu u glavnom prozoru preko `NewMain.OtvoriIzForme(this, () => new X())`, u jezičku sa tekstom pločice. Prava se ne proveravaju, kao ni ranije sa `Show()`. Pretraga menija (Ctrl K, `NewMain.Katalog.cs`) za iste stavke takođe otvara jezičak. Kad se kartice iz upita ispod potvrde, pločica može da pređe na `OtvoriFormuSaPravom`.

**Prava nisu proverena.** Za proveru kartica i prava pristupa nije bilo dozvoljeno čitanje baze, pa upit treba pokrenuti ručno u SSMS-u, nad bazom TESTIRANJE:

```sql
SELECT k.ID, k.MainID, k.Parent, p.Naziv AS Roditelj, k.Naziv,
       (SELECT COUNT(*) FROM MainNoviPrava pr WHERE pr.MainID = k.MainID AND pr.KarticaID = k.ID) AS Korisnika
FROM mainNoviKartice k
LEFT JOIN mainNoviKartice p ON p.ID = k.Parent
WHERE k.Naziv IN (N'Lista otvorenih naloga', N'Lista naloga u NAJAVI', N'Prijem', N'Otprema',
                  N'Vaga', N'PREGLEDAČ', N'Planovi mesečni', N'Partneri')
ORDER BY k.MainID, k.Parent, k.Naziv;
```

Pločica čija kartica postoji dobija `OtvoriFormuSaPravom`. Ostale dobijaju `OtvoriFormuBezPrava` i to se navodi u izveštaju. Kartice i prava se u bazi ne dodaju bez odobrenja.

## B. Predlog: ekrani otvoreni iz drugih formi koje treba ugraditi (10)

| Br. | Izvorna forma | Dugme | Ciljna forma | Zašto |
|---|---|---|---|---|
| F-019 | `frmFormiranjePlana` | Otvori plan | `frmUvozKonacna` | Otvara plan, samostalan ekran |
| F-116 | `frmFormiranjePlanaIzvoz` | Otvori plan | `frmIzvozKonacna` | Isto, za izvoz |
| F-049, F-050 | `frmVoz` | UVOZ-FORMIRANJE PLANA | `frmFormiranjePlana` | Formiranje plana je samostalan ekran |
| F-051 | `frmVoz` | IZVOZ - FORMIRANJE PLANA | `frmFormiranjePlanaIzvoz` | Isto, za izvoz |
| F-040 | `frmUvozKonacna` | (traka, `toolStripButton7`) | `frmPrijemVozaIzPlana` | Sledeći korak procesa |
| F-128 | `frmIzvozKonacna` | Otprema kontejnera Terminal | `frmOtpremaVozaIzPlana` | Sledeći korak procesa |
| F-048 | `frmUvozKonacna` | DRUMSKE USLUGE | `frmPregledKontejneraDrumskeUsluge` | Pregled, samostalan ekran |
| F-130 | `frmIzvozKonacna` | Drumske usluge | `frmIzvozPregledKontejneraDrumskeUsluge` | Pregled, samostalan ekran |
| F-103 | `frmGrupniUnosPoljaIzvoz` | Pusti Drumski uslugu | `frmIzvozPregledKontejneraDrumskeUsluge` | Pregled, samostalan ekran |

Povratak („Povratak na prethodni meni“) vraća na izvornu formu u stanju u kom je ostavljena.

**Urađeno 14.12.2026.** Svih 10 ide preko `NewMain.OtvoriIzForme(this, () => new X(...))`, bez provere prava, jer to su dugmad unutar formi, a ne kartice menija. Ciljna forma se ugrađuje samo kad je i izvorna forma u glavnom prozoru. Kad je izvorna forma poseban prozor (ili stari izgled), ciljna se otvara kao poseban prozor, kao i do sada. Zato:

- Lanac uvoza je ceo u glavnom prozoru: meni → `frmVoz` → Formiranje plana → Otvori plan → Prijem voza iz plana / Drumske usluge.
- Za izvoz važi isto kad se ide preko `frmVoz`. `frmIzvozKonacna` otvoren iz liste planova (`frmPlanoviIzvoza`) je poseban prozor, pa i njegovi ekrani ostaju prozori.
- F-103 za sada nema efekta: `frmGrupniUnosPoljaIzvoz` se uvek otvara kao poseban prozor.

Uočeno usput, nije menjano: u `frmVoz` (`toolStripButton2_Click`), kad plan izvoza već postoji, `frmFormiranjePlanaIzvoz` se napravi, ali se ne prikaže.

## C. Odlučuješ ti (6)

`frmAutomobiliDrumski` otvara Evidenciju servisa, registracija, troškova iz UF, kvarova i Raspoloživost (F-056 do F-062). To su posebni ekrani, ali vezani za vozilo izabrano u listi. Ugradnja ima smisla ako se lista ne koristi dok su oni otvoreni.

## D. Šta ostaje prozor (269) i zašto

| Razlog | Broj |
|---|---|
| Pomoćna forma uz dokument koji ostaje otvoren (radni nalozi RN*, manipulacije, usluge, dokumenta, CIR, dodela skladišta, zapisnik, carinski postupak, relacija) | 123 |
| Dijalog: pozivalac čeka rezultat (`ShowDialog`) | 50 |
| Unos ili detalj uz otvorenu listu | 26 |
| Izbor ili pomoćni prikaz (pronađi, kontakt osobe, log) | 17 |
| Dokument otvoren iz liste naloga ili plana | 15 |
| Štampa, izveštaj ili prikaz fajla (tovarni i dodatni list, pregledač) | 10 |
| Pozivalac osvežava podatke kad se forma zatvori (`FormClosed`) | 9 |
| Drugi dokument uz otvoren dokument | 8 |
| Ostalo (dopuna šifarnika, dodavanje u plan, mapa terminala) | 11 |

Dugme „!!!“ u zaglavlju (`AdministracijaPravoPristupa`) ostaje prozor, prema predlogu iz pitanja 2 specifikacije.

## Kako je popis napravljen

- Polazi od 198 formi koje su za Leget dostupne iz `NewMain` (`docs/FORME-LEGET.md`, analiza od 24.10.2026).
- Prati `x.Show()`, `x.ShowDialog()` i `new X(...).Show()` gde je `X` forma. Komentarisan kod se ne računa.
- Dugme je nađeno po metodi zakačenoj za događaj kontrole. Gde nema natpisa, navodi se ime kontrole ili metode.
- Predlog je dat po pravilima iz specifikacije (ugraditi: pregledi i liste koji su samostalan ekran; prozor: izbor, unos uz otvorenu listu, štampa, dijalozi). Kod formi sa neobičnim imenima predlog treba proveriti.
- Statička analiza ne vidi forme do kojih se stiže samo iz starog menija `MainP` ni grane drugih firmi.

## Svi pozivi po modulima

Broj u koloni „Br.“ (F-xxx) služi da se u odgovoru navede šta se prebacuje.

### Administracija (1)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-001 | `AdministracijaPravoPristupa` ([AdministracijaPravoPristupa.cs:262](../Saobracaj/MainLeget/AdministracijaPravoPristupa.cs#L262)) | metoda `PromptNaziv` | `Form` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |

### Operacije skladišta (15)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-002 | `CarinskoSkladistePregled` ([CarinskoSkladistePregled.cs:231](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs#L231)) | „Štampaj“ | `frmIzvestajCarinskoObelezje` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-003 | `CarinskoSkladistePregled` ([CarinskoSkladistePregled.cs:249](../Saobracaj/Skladista%20main/CarinskoSkladistePregled.cs#L249)) | „Skeniraj“ | `frmSeniranjeDokumenata` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-004 | `frmDefinisiPoziciju` ([frmDefinisiPoziciju.cs:619](../Saobracaj/Tehnologija/frmDefinisiPoziciju.cs#L619)) | „Vrati sve“ | `frmDefinisiPoziciju` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-005 | `frmDodatneUsluge` ([frmDodatneUsluge.cs:573](../Saobracaj/Uvoz/frmDodatneUsluge.cs#L573)) | „Dodeli slike“ | `frmIzvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-006 | `frmDodatneUsluge` ([frmDodatneUsluge.cs:580](../Saobracaj/Uvoz/frmDodatneUsluge.cs#L580)) | „Dodeli slike“ | `UvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-007 | `Otpremnica` ([Otpremnica.Izlaz.cs:161](../Saobracaj/Skladista%20main/Dokumenta/Otpremnica.Izlaz.cs#L161)) | metoda `OtvoriRazduzenje` | `frmRazduzenje` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-008 | `PregledKomercijalnihNaloga` ([PregledKomercijalnihNaloga.cs:730](../Saobracaj/Skladista%20main/PregledKomercijalnihNaloga.cs#L730)) | „Pregledaj podatke“ | `frmScenarioSCI` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-009 | `TerminalMapFRM` ([TerminalMapFRM.cs:733](../Saobracaj/TerminalMap/TerminalMapFRM.cs#L733)) | „Terminal central“ | `frmKontejnerTekuce` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-010 | `TerminalMapFRM` ([TerminalMapFRM.cs:740](../Saobracaj/TerminalMap/TerminalMapFRM.cs#L740)) | „Interni prenos“ | `frmRN12InterniPrenos` | Show | **prozor** | unos uz otvorenu mapu terminala |
| F-011 | `TerminalMapFRM` ([TerminalMapFRM.cs:746](../Saobracaj/TerminalMap/TerminalMapFRM.cs#L746)) | „Dodatne usluge“ | `frmDodatneUsluge` | Show | **prozor** | unos uz otvorenu mapu terminala |
| F-012 | `TerminalMapFRM` ([TerminalMapFRM.cs:755](../Saobracaj/TerminalMap/TerminalMapFRM.cs#L755)) | „Definiši/Predefiniši“ | `frmDefinisiPoziciju` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-013 | `TerminalMapFRM` ([TerminalMapFRM.cs:782](../Saobracaj/TerminalMap/TerminalMapFRM.cs#L782)) | „Definiši/Predefiniši“ | `frmDefinisiPoziciju` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-014 | `TerminalMapFRM` ([TerminalMapFRM.Mapa3D.cs:341](../Saobracaj/TerminalMap/TerminalMapFRM.Mapa3D.cs#L341)) | metoda `M3DUrediISnimi` | `Mapa3DElementDlg` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-015 | `TerminalMapFRM` ([TerminalMapFRM.Mapa3D.cs:403](../Saobracaj/TerminalMap/TerminalMapFRM.Mapa3D.cs#L403)) | metoda `M3DNizPolja` | `Mapa3DNizDlg` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-016 | `TerminalMapFRM` ([TerminalMapFRM.Mapa3D.cs:462](../Saobracaj/TerminalMap/TerminalMapFRM.Mapa3D.cs#L462)) | metoda `M3DPozicije` | `Mapa3DPozicijeDlg` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |

### Prijem i otprema vozova (35)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-017 | `frmAnalizaRadnihNaloga` ([frmAnalizaRadnihNaloga.cs:515](../Saobracaj/RadniNalozi/frmAnalizaRadnihNaloga.cs#L515)) | „OTVORI RN“ | `RN1PrijemVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-018 | `frmCIRPregled` ([frmCIRPregled.cs:217](../Saobracaj/TrackModal/Dokumeta/frmCIRPregled.cs#L217)) | „Pozovi postojeći“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-019 | `frmFormiranjePlana` ([frmFormiranjePlana.cs:641](../Saobracaj/Uvoz/frmFormiranjePlana.cs#L641)) | „Otvori plan“ | `frmUvozKonacna` | Show | **ugraditi** | otvara plan, samostalan ekran |
| F-020 | `frmPopisKonterjnera` ([frmPopisKonterjnera.cs:767](../Saobracaj/Dokumenta/frmPopisKonterjnera.cs#L767)) | „Štampa“ | `frmPopisKontejneraStampa` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-021 | `frmPregledOtpreme` ([frmPregledOtpreme.cs:179](../Saobracaj/TrackModal/Dokumeta/frmPregledOtpreme.cs#L179)) | metoda `toolStripButton1_Click` | `frmOtpremaKontejnera` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-022 | `frmPregledOtpreme` ([frmPregledOtpreme.cs:195](../Saobracaj/TrackModal/Dokumeta/frmPregledOtpreme.cs#L195)) | „Otvori voz“ | `frmOtpremaKontejnera` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-023 | `frmPregledOtpreme` ([frmPregledOtpreme.cs:224](../Saobracaj/TrackModal/Dokumeta/frmPregledOtpreme.cs#L224)) | „Novi voz“ | `frmOtpremaKontejnera` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-024 | `frmPregledVozova` ([frmPregledVozova.cs:286](../Saobracaj/TrackModal/Dokumeta/frmPregledVozova.cs#L286)) | „Vozovi otvori“ | `frmVoz` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-025 | `frmPrijemVozomPregled` ([frmPrijemVozomPregled.cs:245](../Saobracaj/TrackModal/Dokumeta/frmPrijemVozomPregled.cs#L245)) | „Otvori prevoz“ | `frmPrijemKontejneraVoz` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-026 | `frmPrijemVozomPregled` ([frmPrijemVozomPregled.cs:256](../Saobracaj/TrackModal/Dokumeta/frmPrijemVozomPregled.cs#L256)) | „Novi voz“ | `frmPrijemKontejneraVoz` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-027 | `frmUnosManipulacija` ([frmUnosManipulacija.cs:3914](../Saobracaj/Uvoz/frmUnosManipulacija.cs#L3914)) | „Kamion za uslugu“ | `frmVoziloUsluga` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-028 | `frmUnosManipulacija` ([frmUnosManipulacija.cs:4363](../Saobracaj/Uvoz/frmUnosManipulacija.cs#L4363)) | „Kopiraj usluge“ | `frmUvozKopirajUslugeKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-029 | `frmUnosManipulacija` ([frmUnosManipulacija.cs:4368](../Saobracaj/Uvoz/frmUnosManipulacija.cs#L4368)) | „Kopiraj usluge“ | `frmUvozKopirajUslugeKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-030 | `frmUvozKonacna` ([UvozKonacna.cs:317](../Saobracaj/Uvoz/UvozKonacna.cs#L317)) | metoda `toolStripButton4_Click` | `Uvoz` | Show | **prozor** | detalj kontejnera uz otvoren plan |
| F-031 | `frmUvozKonacna` ([UvozKonacna.cs:2190](../Saobracaj/Uvoz/UvozKonacna.cs#L2190)) | „Dokumentacija-SHD“ | `UvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-032 | `frmUvozKonacna` ([UvozKonacna.cs:2985](../Saobracaj/Uvoz/UvozKonacna.cs#L2985)) | „Ubacivanje nerasporedjenih u plan“ | `frmFormiranjePlana` | Show | **prozor** | dodavanje u plan uz otvoren plan |
| F-033 | `frmUvozKonacna` ([UvozKonacna.cs:3153](../Saobracaj/Uvoz/UvozKonacna.cs#L3153)) | `button19` (Click) | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-034 | `frmUvozKonacna` ([UvozKonacna.cs:3425](../Saobracaj/Uvoz/UvozKonacna.cs#L3425)) | „Usluge-SHU“ | `frmUnosManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-035 | `frmUvozKonacna` ([UvozKonacna.cs:3432](../Saobracaj/Uvoz/UvozKonacna.cs#L3432)) | „Tabela - SHT“ | `frmUvozKonacnaTable` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-036 | `frmUvozKonacna` ([UvozKonacna.cs:3449](../Saobracaj/Uvoz/UvozKonacna.cs#L3449)) | `this` (KeyDown) | `UvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-037 | `frmUvozKonacna` ([UvozKonacna.cs:3455](../Saobracaj/Uvoz/UvozKonacna.cs#L3455)) | `this` (KeyDown) | `frmUvozKonacnaTable` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-038 | `frmUvozKonacna` ([UvozKonacna.cs:3474](../Saobracaj/Uvoz/UvozKonacna.cs#L3474)) | `this` (KeyDown) | `frmUnosManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-039 | `frmUvozKonacna` ([UvozKonacna.cs:3495](../Saobracaj/Uvoz/UvozKonacna.cs#L3495)) | `button14` (Click) | `frmKontaktOsobeMU` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-040 | `frmUvozKonacna` ([UvozKonacna.cs:3564](../Saobracaj/Uvoz/UvozKonacna.cs#L3564)) | metoda `toolStripButton7_Click` | `frmPrijemVozaIzPlana` | Show | **ugraditi** | sledeći korak procesa, samostalan ekran |
| F-041 | `frmUvozKonacna` ([UvozKonacna.cs:3599](../Saobracaj/Uvoz/UvozKonacna.cs#L3599)) | `button20` (Click) | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-042 | `frmUvozKonacna` ([UvozKonacna.cs:3637](../Saobracaj/Uvoz/UvozKonacna.cs#L3637)) | „Dokumentacija“ | `UvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-043 | `frmUvozKonacna` ([UvozKonacna.cs:3728](../Saobracaj/Uvoz/UvozKonacna.cs#L3728)) | „Usluge“ | `frmUnosManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-044 | `frmUvozKonacna` ([UvozKonacna.cs:3739](../Saobracaj/Uvoz/UvozKonacna.cs#L3739)) | „Tabela“ | `frmUvozKonacnaTable` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-045 | `frmUvozKonacna` ([UvozKonacna.cs:3939](../Saobracaj/Uvoz/UvozKonacna.cs#L3939)) | „Dodaj nerasporedjene u plan“ | `frmFormiranjePlana` | Show | **prozor** | dodavanje u plan uz otvoren plan |
| F-046 | `frmUvozKonacna` ([UvozKonacna.cs:4175](../Saobracaj/Uvoz/UvozKonacna.cs#L4175)) | „NHM/HS KODOVI“ | `UvozNHM` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-047 | `frmUvozKonacna` ([UvozKonacna.cs:4181](../Saobracaj/Uvoz/UvozKonacna.cs#L4181)) | „Uvezi spisak“ | `frmUvozUvoznici` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-048 | `frmUvozKonacna` ([UvozKonacna.cs:4260](../Saobracaj/Uvoz/UvozKonacna.cs#L4260)) | „DRUMSKE USLUGE“ | `frmPregledKontejneraDrumskeUsluge` | Show | **ugraditi** | pregled ili lista, samostalan ekran |
| F-049 | `frmVoz` ([frmVoz.cs:1235](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1235)) | „UVOZ-FORMIRANJE PLANA“ | `frmFormiranjePlana` | Show | **ugraditi** | formiranje plana, samostalan ekran |
| F-050 | `frmVoz` ([frmVoz.cs:1247](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1247)) | „UVOZ-FORMIRANJE PLANA“ | `frmFormiranjePlana` | Show | **ugraditi** | formiranje plana, samostalan ekran |
| F-051 | `frmVoz` ([frmVoz.cs:1286](../Saobracaj/TrackModal/Dokumeta/frmVoz.cs#L1286)) | „IZVOZ - FORMIRANJE PLANA“ | `frmFormiranjePlanaIzvoz` | Show | **ugraditi** | formiranje plana, samostalan ekran |

### Drumski transport (46)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-052 | `frmAutomobilEdit` ([frmAutomobilEdit.cs:396](../Saobracaj/Drumski/frmAutomobilEdit.cs#L396)) | „Novi prevoznik/kamioner“ | `frmPartnerji` | Show | **prozor** | dopuna šifarnika uz otvoren unos |
| F-053 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:237](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L237)) | „Novi“ | `frmAutomobilEdit` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-054 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:243](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L243)) | „Novi“ | `frmAutomobilEdit` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-055 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:729](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L729)) | „Skenirana dokumentacija“ | `frmAutomobiliDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-056 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:734](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L734)) | „Evidencija Servisa“ | `frmAutomobiliServis` | Show | **proveriti** | evidencija za izabrano vozilo: i ugradnja i prozor imaju smisla |
| F-057 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:739](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L739)) | „Evidencija registracija“ | `frmAutomobiliRegistracija` | Show | **proveriti** | evidencija za izabrano vozilo: i ugradnja i prozor imaju smisla |
| F-058 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:744](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L744)) | „Evidencija troškova iz UF“ | `frmEvidencijaTroskova` | Show | **proveriti** | evidencija za izabrano vozilo: i ugradnja i prozor imaju smisla |
| F-059 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:749](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L749)) | „Evidencija kvarova“ | `frmEvidencijaKvarova` | Show | **proveriti** | evidencija za izabrano vozilo: i ugradnja i prozor imaju smisla |
| F-060 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:775](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L775)) | metoda `dataGridView1_SelectionChanged` | `frmAutomobilEdit` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-061 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:781](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L781)) | metoda `dataGridView1_SelectionChanged` | `frmAutomobilEdit` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-062 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:906](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L906)) | „Raspoloživost“ | `frmPodesavanjeRaspolozivosti` | Show | **proveriti** | evidencija za izabrano vozilo: i ugradnja i prozor imaju smisla |
| F-063 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:935](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L935)) | „Detalji“ | `frmAutomobilEdit` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-064 | `frmAutomobiliDrumski` ([frmAutomobiliDrumski.cs:941](../Saobracaj/Drumski/frmAutomobiliDrumski.cs#L941)) | „Detalji“ | `frmAutomobilEdit` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-065 | `frmDrumski` ([frmDrumski.cs:2031](../Saobracaj/Drumski/frmDrumski.cs#L2031)) | metoda `btnKontaktOsobe_Click` | `frmKontaktOsobeMU` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-066 | `frmDrumski` ([frmDrumski.cs:2350](../Saobracaj/Drumski/frmDrumski.cs#L2350)) | „Otvori dokumenta“ | `frmPregledFajlova` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-067 | `frmDrumski` ([frmDrumski.cs:2476](../Saobracaj/Drumski/frmDrumski.cs#L2476)) | „Nova špedicija“ | `frmPartnerji` | Show | **prozor** | dopuna šifarnika uz otvoren unos |
| F-068 | `frmDrumski1` ([frmDrumski1.cs:2618](../Saobracaj/Drumski/frmDrumski1.cs#L2618)) | `button2` (Click) | `frmDrumski` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-069 | `frmDrumski1` ([frmDrumski1.cs:2993](../Saobracaj/Drumski/frmDrumski1.cs#L2993)) | „Otvori dokumenta“ | `frmPregledFajlova` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-070 | `frmDrumski1` ([frmDrumski1.cs:3002](../Saobracaj/Drumski/frmDrumski1.cs#L3002)) | „Nova špedicija“ | `frmPartnerji` | Show | **prozor** | dopuna šifarnika uz otvoren unos |
| F-071 | `frmListaProtokola` ([frmListaProtokola.cs:145](../Saobracaj/Drumski/frmListaProtokola.cs#L145)) | `subOstali` (Click) | `frmProtokolTransportnogNaloga` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-072 | `frmListaProtokola` ([frmListaProtokola.cs:152](../Saobracaj/Drumski/frmListaProtokola.cs#L152)) | `subDodatnaRuta` (Click) | `frmProtokolTransportnogNaloga` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-073 | `frmListaProtokola` ([frmListaProtokola.cs:159](../Saobracaj/Drumski/frmListaProtokola.cs#L159)) | `subAutodan` (Click) | `frmProtokolTransportnogNaloga` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-074 | `frmListaProtokola` ([frmListaProtokola.cs:301](../Saobracaj/Drumski/frmListaProtokola.cs#L301)) | „Otvori“ | `frmProtokolTransportnogNaloga` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-075 | `frmListaProtokola` ([frmListaProtokola.cs:355](../Saobracaj/Drumski/frmListaProtokola.cs#L355)) | „Otvori“ | `frmProtokolTransportnogNaloga` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-076 | `frmNalogZaFakturisanje` ([frmNalogZaFakturisanje.cs:1196](../Saobracaj/Drumski/frmNalogZaFakturisanje.cs#L1196)) | „Objedinjena dokumenta po izlaznoj fakturi“ | `frmBrojFaktureModal` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-077 | `frmNalogZaFakturisanje` ([frmNalogZaFakturisanje.cs:1246](../Saobracaj/Drumski/frmNalogZaFakturisanje.cs#L1246)) | „Objedinjena dokument po broju naloga“ | `frmBrojFaktureModal` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-078 | `frmPartnerji` ([frmPartnerji.cs:1106](../Saobracaj/Sifarnici/frmPartnerji.cs#L1106)) | „Kontakt osobe“ | `frmKontaktOsobe` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-079 | `frmPartnerji` ([frmPartnerji.cs:1545](../Saobracaj/Sifarnici/frmPartnerji.cs#L1545)) | „Firme“ | `frmPartnerjiFirme` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-080 | `frmPregledNalogaDrumski` ([frmPregledNalogaDrumski.cs:673](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs#L673)) | „Otvori“ | `frmDrumski1` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-081 | `frmPregledNalogaDrumski` ([frmPregledNalogaDrumski.cs:679](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs#L679)) | „Otvori“ | `frmDrumski` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-082 | `frmPregledNalogaDrumski` ([frmPregledNalogaDrumski.cs:696](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs#L696)) | „Otvori“ | `frmDrumski` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-083 | `frmPregledNalogaDrumski` ([frmPregledNalogaDrumski.cs:711](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs#L711)) | „Otvori“ | `frmDrumski` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-084 | `frmPregledNalogaDrumski` ([frmPregledNalogaDrumski.cs:751](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs#L751)) | „Dodeli kamion“ | `PakovanjeKamiona1` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-085 | `frmPregledNalogaDrumski` ([frmPregledNalogaDrumski.cs:1514](../Saobracaj/Drumski/frmPregledNalogaDrumski.cs#L1514)) | „Vozac“ | `frmFormaZaVozace` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-086 | `frmStatus` ([frmStatus.cs:870](../Saobracaj/Drumski/frmStatus.cs#L870)) | `dataGridView3` (CellClick) | `frmPregledFajlova` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-087 | `PakovanjeKamiona1` ([PakovanjeKamiona1.cs:1729](../Saobracaj/Drumski/PakovanjeKamiona1.cs#L1729)) | `dataGridView3` (CellClick) | `frmPregledPorukeVozacu` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-088 | `PakovanjeKamiona1` ([PakovanjeKamiona1.cs:1794](../Saobracaj/Drumski/PakovanjeKamiona1.cs#L1794)) | `dataGridView3` (CellClick) | `frmPregledFajlova` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-089 | `PakovanjeKamiona1` ([PakovanjeKamiona1.cs:1891](../Saobracaj/Drumski/PakovanjeKamiona1.cs#L1891)) | „Pregled naloga“ | `frmPregledNalogaDrumski` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-090 | `PakovanjeKamiona1` ([PakovanjeKamiona1.cs:2105](../Saobracaj/Drumski/PakovanjeKamiona1.cs#L2105)) | „Kreiraj nov nalog“ | `frmDrumski1` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-091 | `PakovanjeKamiona1` ([PakovanjeKamiona1.cs:3565](../Saobracaj/Drumski/PakovanjeKamiona1.cs#L3565)) | metoda `btnInstrukcije_Click_1` | `frmPregledPorukeVozacu` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-092 | `PakovanjeKamiona1` ([PakovanjeKamiona1.cs:3688](../Saobracaj/Drumski/PakovanjeKamiona1.cs#L3688)) | „PROTOKOL“ | `frmListaProtokola` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-093 | `PakovanjeKamionaCerade` ([PakovanjeKamionaCerade.cs:1680](../Saobracaj/Drumski/PakovanjeKamionaCerade.cs#L1680)) | `dataGridView3` (CellClick) | `frmPregledPorukeVozacu` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-094 | `PakovanjeKamionaCerade` ([PakovanjeKamionaCerade.cs:1745](../Saobracaj/Drumski/PakovanjeKamionaCerade.cs#L1745)) | `dataGridView3` (CellClick) | `frmPregledFajlova` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-095 | `PakovanjeKamionaCerade` ([PakovanjeKamionaCerade.cs:1842](../Saobracaj/Drumski/PakovanjeKamionaCerade.cs#L1842)) | „Pregled naloga“ | `frmPregledNalogaDrumski` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-096 | `PakovanjeKamionaCerade` ([PakovanjeKamionaCerade.cs:2045](../Saobracaj/Drumski/PakovanjeKamionaCerade.cs#L2045)) | „Kreiraj nov nalog“ | `frmDrumski1` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-097 | `PakovanjeKamionaCerade` ([PakovanjeKamionaCerade.cs:3420](../Saobracaj/Drumski/PakovanjeKamionaCerade.cs#L3420)) | „PROTOKOL“ | `frmListaProtokola` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |

### Logistika izvoza (15)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-098 | `frmCarinskiPostupak` ([frmCarinskiPostupak.cs:281](../Saobracaj/Izvoz/frmCarinskiPostupak.cs#L281)) | `btnPolazna` (Click) | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-099 | `frmCarinskiPostupak` ([frmCarinskiPostupak.cs:290](../Saobracaj/Izvoz/frmCarinskiPostupak.cs#L290)) | `btnOdredisna` (Click) | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-100 | `frmGrupniUnosPoljaIzvoz` ([frmGrupniUnosPoljaIzvoz.cs:2254](../Saobracaj/Izvoz/frmGrupniUnosPoljaIzvoz.cs#L2254)) | „Carinski postupak“ | `frmCarinskiPostupak` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-101 | `frmGrupniUnosPoljaIzvoz` ([frmGrupniUnosPoljaIzvoz.cs:2289](../Saobracaj/Izvoz/frmGrupniUnosPoljaIzvoz.cs#L2289)) | „Relacija“ | `frmRelacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-102 | `frmGrupniUnosPoljaIzvoz` ([frmGrupniUnosPoljaIzvoz.cs:2661](../Saobracaj/Izvoz/frmGrupniUnosPoljaIzvoz.cs#L2661)) | „Dodaj usluge“ | `frmIzvozUslugeNaloga` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-103 | `frmGrupniUnosPoljaIzvoz` ([frmGrupniUnosPoljaIzvoz.cs:3938](../Saobracaj/Izvoz/frmGrupniUnosPoljaIzvoz.cs#L3938)) | „Pusti Drumski uslugu“ | `frmIzvozPregledKontejneraDrumskeUsluge` | Show | **ugraditi** | pregled ili lista, samostalan ekran |
| F-104 | `frmPregledGrupaKontejneraIzvoz` ([frmPregledGrupaKontejneraIzvoz.cs:276](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs#L276)) | „Otvori“ | `frmLogTokaProcesa` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-105 | `frmPregledGrupaKontejneraIzvoz` ([frmPregledGrupaKontejneraIzvoz.cs:283](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs#L283)) | „Otvori“ | `frmGrupniUnosPoljaIzvoz` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-106 | `frmPregledGrupaKontejneraIzvoz` ([frmPregledGrupaKontejneraIzvoz.cs:410](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs#L410)) | „Otvori“ | `frmLogTokaProcesa` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-107 | `frmPregledGrupaKontejneraIzvoz` ([frmPregledGrupaKontejneraIzvoz.cs:422](../Saobracaj/Izvoz/frmPregledGrupaKontejneraIzvoz.cs#L422)) | „Otvori“ | `frmGrupniUnosPoljaIzvoz` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-108 | `frmPregledPorudzbenica` ([frmPreglegPorudzbenica.cs:228](../Saobracaj/Izvoz/frmPreglegPorudzbenica.cs#L228)) | „Otvori“ | `frmProdajniNalogIzvoz` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-109 | `frmPregledPorudzbenica` ([frmPreglegPorudzbenica.cs:332](../Saobracaj/Izvoz/frmPreglegPorudzbenica.cs#L332)) | „Otvori“ | `frmProdajniNalogIzvoz` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-110 | `frmProdajniNalogIzvoz` ([frmProdajniNalogIzvoz.cs:723](../Saobracaj/Izvoz/frmProdajniNalogIzvoz.cs#L723)) | „Izmeni količinu stavke porudžbenice“ | `frmProdajniNalogIzvozTabela` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-111 | `frmProdajniNalogIzvozTabela` ([frmProdajniNalogIzvozTabela.cs:359](../Saobracaj/Izvoz/frmProdajniNalogIzvozTabela.cs#L359)) | „gridGroupingControl1“ | `NalogIzvozaZaOtpremu` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-112 | `frmProdajniNalogIzvozTabela` ([frmProdajniNalogIzvozTabela.cs:563](../Saobracaj/Izvoz/frmProdajniNalogIzvozTabela.cs#L563)) | „gridGroupingControl1“ | `frmGrupniUnosPoljaIzvoz` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |

### Intermodalni terminal (146)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-113 | `frmCIR` ([frmCIR.cs:1508](../Saobracaj/Dokumenta/frmCIR.cs#L1508)) | „ODREDI PRIVREMENU POZICIJU“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-114 | `frmDodelaSkladista` ([frmDodelaSkladista.cs:858](../Saobracaj/RadniNalozi/frmDodelaSkladista.cs#L858)) | metoda `button1_Click` | `frmPregledSkladistaNovi` | Show | **prozor** | pomoćni prikaz uz otvoren unos |
| F-115 | `frmDodelaSkladista` ([frmDodelaSkladista.cs:864](../Saobracaj/RadniNalozi/frmDodelaSkladista.cs#L864)) | „MAPA SKLADISTA“ | `frmPregledSkladistaNovi` | Show | **prozor** | pomoćni prikaz uz otvoren unos |
| F-116 | `frmFormiranjePlanaIzvoz` ([frmFormiranjePlanaIzvoz.cs:790](../Saobracaj/Izvoz/frmFormiranjePlanaIzvoz.cs#L790)) | „Otvori plan“ | `frmIzvozKonacna` | Show | **ugraditi** | otvara plan, samostalan ekran |
| F-117 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:1943](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L1943)) | „Unos usluga“ | `frmIzvozUnosManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-118 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2090](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2090)) | `button16` (Click) | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-119 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2099](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2099)) | „?“ | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-120 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2408](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2408)) | „Dokumentacija-SHD“ | `frmIzvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-121 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2414](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2414)) | „Dodavanje nerasporedjenih u plan“ | `frmFormiranjePlanaIzvoz` | Show | **prozor** | dodavanje u plan uz otvoren plan |
| F-122 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2454](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2454)) | `button22` (Click) | `frmKontaktOsobeMU` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-123 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2512](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2512)) | „Tabela - SH-T“ | `frmIzvozKonacnaTable` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-124 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2553](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2553)) | „Usluge - SH - U“ | `frmIzvozUnosManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-125 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2767](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2767)) | `this` (KeyDown) | `frmIzvozDokumenta` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-126 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2773](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2773)) | `this` (KeyDown) | `frmIzvozKonacnaTable` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-127 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2791](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2791)) | `this` (KeyDown) | `frmIzvozUnosManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-128 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2805](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2805)) | „Otprema kontejnera Terminal“ | `frmOtpremaVozaIzPlana` | Show | **ugraditi** | sledeći korak procesa, samostalan ekran |
| F-129 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2921](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2921)) | „Pakovanje voza“ | `frmPovezivanjeKontejneraIVagona` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-130 | `frmIzvozKonacna` ([frmIzvozKonacna.cs:2927](../Saobracaj/Izvoz/frmIzvozKonacna.cs#L2927)) | „Drumske usluge“ | `frmIzvozPregledKontejneraDrumskeUsluge` | Show | **ugraditi** | pregled ili lista, samostalan ekran |
| F-131 | `frmIzvozUnosManipulacije` ([frmIzvozUnosManipulacije.cs:3742](../Saobracaj/Izvoz/frmIzvozUnosManipulacije.cs#L3742)) | „Kopiraj usluge“ | `frmIzvozKopiranjeUslugaKontejnera1` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-132 | `frmIzvozUnosManipulacije` ([frmIzvozUnosManipulacije.cs:3747](../Saobracaj/Izvoz/frmIzvozUnosManipulacije.cs#L3747)) | „Kopiraj usluge“ | `frmIzvozKopiranjeUslugaKontejnera1` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-133 | `frmManipulacije` ([frmManipulacije.cs:943](../Saobracaj/Dokumenta/frmManipulacije.cs#L943)) | „Nalog komitenta“ | `frmNajavaKomitemtaDokument` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-134 | `frmNalogZaPrevoz` ([frmNalogZaPrevoz.cs:443](../Saobracaj/Dokumenta/frmNalogZaPrevoz.cs#L443)) | „Otvori putni nalog“ | `frmPutniNalog` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-135 | `frmNalogZaPrevoz` ([frmNalogZaPrevoz.cs:550](../Saobracaj/Dokumenta/frmNalogZaPrevoz.cs#L550)) | „?“ | `frmKontaktOsobe` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-136 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:1449](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L1449)) | „Dokumenta otpreme“ | `frmDokumentaOtpremaKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-137 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3320](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3320)) | „Štampa dodatni list“ | `frmDodatniList` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-138 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3336](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3336)) | „CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-139 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3391](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3391)) | „Nalog Za Prevoz“ | `frmNalogZaPrevoz` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-140 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3481](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3481)) | „Raspored usluga“ | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-141 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3486](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3486)) | „Raspored usluga“ | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-142 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3493](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3493)) | „Tovarni list“ | `frmTovarniList` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-143 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3579](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3579)) | „Usluge pregled“ | `frmPregledNarucenihManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-144 | `frmOtpremaKontejnera` ([frmOtpremaKontejnera.cs:3584](../Saobracaj/Dokumenta/frmOtpremaKontejnera.cs#L3584)) | „Usluge pregled“ | `frmPregledNarucenihManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-145 | `frmOtpremaKontejneraIzvozKamion` ([frmOtpremaKontejneraIzvozKamion.cs:2148](../Saobracaj/Dokumenta/frmOtpremaKontejneraIzvozKamion.cs#L2148)) | „DOKUMENTA OTPREME“ | `frmDokumentaOtpremaKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-146 | `frmOtpremaKontejneraIzvozKamion` ([frmOtpremaKontejneraIzvozKamion.cs:2159](../Saobracaj/Dokumenta/frmOtpremaKontejneraIzvozKamion.cs#L2159)) | „CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-147 | `frmOtpremaKontejneraIzvozKamion` ([frmOtpremaKontejneraIzvozKamion.cs:2190](../Saobracaj/Dokumenta/frmOtpremaKontejneraIzvozKamion.cs#L2190)) | „USLUGE RASPORED“ | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-148 | `frmOtpremaKontejneraIzvozKamion` ([frmOtpremaKontejneraIzvozKamion.cs:2195](../Saobracaj/Dokumenta/frmOtpremaKontejneraIzvozKamion.cs#L2195)) | „USLUGE RASPORED“ | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-149 | `frmOtpremaKontejneraIzvozKamion` ([frmOtpremaKontejneraIzvozKamion.cs:2297](../Saobracaj/Dokumenta/frmOtpremaKontejneraIzvozKamion.cs#L2297)) | „RN NALOG OTPREMU PLATFORMA“ | `RN6OtpremaPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-150 | `frmOtpremaKontejneraIzvozKamion` ([frmOtpremaKontejneraIzvozKamion.cs:2317](../Saobracaj/Dokumenta/frmOtpremaKontejneraIzvozKamion.cs#L2317)) | „RN OTPREMU PLAT BRODAR“ | `RN7OtpremaPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-151 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:362](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L362)) | „tsSave“ | `RN6OtpremaPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-152 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:383](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L383)) | „tsSave“ | `RN6OtpremaPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-153 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:417](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L417)) | metoda `PrenesiRN7` | `RN7OtpremaPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-154 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:466](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L466)) | „OTVORI“ | `frmOtpremaKontejneraIzvozKamion` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-155 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:471](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L471)) | „OTVORI“ | `frmOtpremaKontejneraUvozKamion` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-156 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:476](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L476)) | „OTVORI“ | `frmOtpremaKontejneraIzvozKamion` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-157 | `frmOtpremaKontejneraKamionomIzKontejnera` ([frmOtpremaKontejneraKamionomIzKontejnera.cs:484](../Saobracaj/Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs#L484)) | „OTVORI“ | `frmOtpremaKontejnera` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-158 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1587](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1587)) | „DOKUMENTA OTPREME“ | `frmDokumentaOtpremaKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-159 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1599](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1599)) | „ŠTAPMA DODATNI LIST“ | `frmDodatniList` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-160 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1610](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1610)) | „CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-161 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1667](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1667)) | metoda `toolStripButton3_Click` | `frmNalogZaPrevoz` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-162 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1698](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1698)) | „RASPORED USLUGA“ | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-163 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1703](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1703)) | „RASPORED USLUGA“ | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-164 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:1710](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L1710)) | metoda `toolStripButton6_Click` | `frmTovarniList` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-165 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:2140](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L2140)) | „OTPREMA VOZA“ | `RN2OtpremaVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-166 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:2146](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L2146)) | „PREGLEDI I POSTAVKA KONTEJNERA“ | `RN11PreglediPostavkaKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-167 | `frmOtpremaKontejneraLegetIZVOZ` ([frmOtpremaKontejneraLegetIZVOZ.cs:2167](../Saobracaj/Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs#L2167)) | „POVEŽI VAGONE“ | `frmPovezivanjeKontejneraIVagona` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-168 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:1683](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L1683)) | „DOKUMENTA OTPREME“ | `frmDokumentaOtpremaKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-169 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3625](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3625)) | „CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-170 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3633](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3633)) | metoda `toolStripButton4_Click` | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-171 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3638](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3638)) | metoda `toolStripButton4_Click` | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-172 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3645](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3645)) | „MAPA SKLADIŠTA“ | `frmLagerOperater` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-173 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3665](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3665)) | „OTPREMA PLATFORME“ | `RN6OtpremaPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-174 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3671](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3671)) | „OTPREMA PLATFORME - BRODAR“ | `RN7OtpremaPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-175 | `frmOtpremaKontejneraUvozKamion` ([frmOtpremaKontejneraUvozKamion.cs:3686](../Saobracaj/Dokumenta/frmOtpremaKontejneraUvozKamion.cs#L3686)) | „OTPREMA CIRADE“ | `RN8OtpremaCirade` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-176 | `frmOtpremaVozaIzPlana` ([frmOtpremaVozaIzPlana.cs:365](../Saobracaj/Izvoz/frmOtpremaVozaIzPlana.cs#L365)) | „Prenesi stavke iz plana“ | `RN2OtpremaVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-177 | `frmOtpremaVozaIzPlana` ([frmOtpremaVozaIzPlana.cs:529](../Saobracaj/Izvoz/frmOtpremaVozaIzPlana.cs#L529)) | „OTVORI VOZ“ | `frmOtpremaKontejneraLegetIZVOZ` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-178 | `frmOtpremaVozaIzPlana` ([frmOtpremaVozaIzPlana.cs:536](../Saobracaj/Izvoz/frmOtpremaVozaIzPlana.cs#L536)) | „OTVORI VOZ“ | `frmOtpremaKontejnera` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-179 | `frmPrijemKontejneraKamionLegetIzvoz` ([frmPrijemKontejneraKamionLegetIzvoz.cs:1550](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetIzvoz.cs#L1550)) | „RN ZA PRIJEM PLATFORME“ | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-180 | `frmPrijemKontejneraKamionLegetIzvoz` ([frmPrijemKontejneraKamionLegetIzvoz.cs:1561](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetIzvoz.cs#L1561)) | „RN ZA PRIJEM PLATFORME“ | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-181 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1088](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1088)) | „DOKUMENTA PRIJEMA“ | `frmDokumentaPrijemKontejneraKamion` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-182 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1099](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1099)) | „CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-183 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1155](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1155)) | „toolStripButton4“ | `frmNalogZaPrevoz` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-184 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1211](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1211)) | metoda `toolStripButton8_Click` | `frmPregledNarucenihManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-185 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1216](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1216)) | metoda `toolStripButton8_Click` | `frmPregledNarucenihManipulacija` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-186 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1225](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1225)) | metoda `toolStripButton9_Click` | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-187 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1230](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1230)) | metoda `toolStripButton9_Click` | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-188 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:1309](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L1309)) | „?“ | `frmKontejneriNaPrijemnici` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-189 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:2204](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L2204)) | „PRIJEM PLATFORME - UVOZ“ | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-190 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:2215](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L2215)) | „PRIJEM PLATFORME - UVOZ“ | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-191 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:2222](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L2222)) | „PRIJEM  CIRADE“ | `RN9PrijemCirade` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-192 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:2228](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L2228)) | „PREGLED ISPRAZNJENJOG KONTEJNERA“ | `RN10PregledIspraznjenogKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-193 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:2653](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L2653)) | „PRIJEM PLATFORME BRODAR“ | `RN5PrijemPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-194 | `frmPrijemKontejneraKamionLegetUvoz` ([frmPrijemKontejneraKamionLegetUvoz.cs:2664](../Saobracaj/Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs#L2664)) | „PRIJEM PLATFORME BRODAR“ | `RN5PrijemPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-195 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:507](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L507)) | „DOKUMENTACIJA PRIJEMA“ | `frmDokumentaPrijemKontejneraVoz` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-196 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:518](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L518)) | „CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-197 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:573](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L573)) | „PREGLED RN“ | `frmAnalizaRadnihNaloga` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-198 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:594](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L594)) | metoda `toolStripButton9_Click` | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-199 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:599](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L599)) | metoda `toolStripButton9_Click` | `frmManipulacije` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-200 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:682](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L682)) | „?“ | `frmKontejneriNaPrijemnici` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-201 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1623](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1623)) | „toolStripButton4“ | `frmNalogZaPrevoz` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-202 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1865](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1865)) | metoda `radniNaoziPrijemVozaToolStripMenuItem_Click` | `RN1PrijemVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-203 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1888](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1888)) | „RN - Prijem voza“ | `RN1PrijemVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-204 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1899](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1899)) | „RN - Prijem voza“ | `RN1PrijemVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-205 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1929](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1929)) | metoda `formirajRadneNalogePunjenjeToolStripMenuItem_Click` | `RN3PrijemVoza2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-206 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1940](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1940)) | metoda `formirajRadneNalogePunjenjeToolStripMenuItem_Click` | `RN3PrijemVoza2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-207 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1966](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1966)) | metoda `formirajRadneNalogePREGLEDUVOZToolStripMenuItem_Click` | `RN10PregledIspraznjenogKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-208 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:1977](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L1977)) | metoda `formirajRadneNalogePREGLEDUVOZToolStripMenuItem_Click` | `RN10PregledIspraznjenogKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-209 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:2013](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L2013)) | „OTPREMA KAMIONOM - PLAT“ | `frmOtpremaKontejneraKamionomIzKontejnera` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-210 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:2024](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L2024)) | „OTPREMA KAMIONOM - PLAT“ | `frmOtpremaKontejneraKamionomIzKontejnera` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-211 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:2048](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L2048)) | „PRIJEM KAMIONOM - PLAT“ | `frmPrijemKontejneraKamionLegetUvoz` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-212 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:2079](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L2079)) | „ODREDI POZICIJE“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-213 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:2090](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L2090)) | „TEKUCE STANJE“ | `frmKontejnerTekuce` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-214 | `frmPrijemKontejneraLegetVozUvoz` ([frmPrijemKontejneraLegetVozUvoz.cs:2096](../Saobracaj/Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs#L2096)) | „POVEZIVANJE VAGONA“ | `frmPovezivanjeKontejneraIVagona` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-215 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:602](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L602)) | metoda `PrenesiStavkeIRN` | `RN1PrijemVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-216 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:637](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L637)) | metoda `PrenesiStavkeIRN` | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-217 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:660](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L660)) | metoda `PrenesiStavkeIRN` | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-218 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:675](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L675)) | metoda `PrenesiStavkeIRN` | `RN5PrijemPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-219 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:876](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L876)) | „OTVORI - GATE IN VOZ“ | `frmPrijemKontejneraLegetVozUvoz` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-220 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:901](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L901)) | „OTVORI - GATE IN KAMION IZVOZ“ | `frmPrijemKontejneraKamionLegetIzvoz` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-221 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:910](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L910)) | „OTVORI - GATE IN KAMION UVOZ“ | `frmPrijemKontejneraKamionLegetUvoz` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-222 | `frmPrijemVozaIzPlana` ([frmPrijemVozaIzPlana.cs:918](../Saobracaj/Uvoz/frmPrijemVozaIzPlana.cs#L918)) | „OTVORI GATE IN - TERMINAL“ | `frmPrijemKontejneraKamionLegetIzvoz` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-223 | `frmPutniNalog` ([frmPutniNalog.cs:1163](../Saobracaj/Dokumenta/frmPutniNalog.cs#L1163)) | „Radni nalog“ | `frmRadniNalogTransport` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-224 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1145](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1145)) | „Formiraj prijem kamionom“ | `frmPrijemKamionaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-225 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1158](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1158)) | „Formiraj otpremu kamionom“ | `frmOtpremaKontejneraKamionomIzKontejnera` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-226 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1248](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1248)) | metoda `toolStripButton5_Click` | `frmOtpremaKontejneraIzvozKamion` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-227 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1268](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1268)) | metoda `toolStripButton6_Click` | `frmPrijemKontejneraKamionLegetIzvoz` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-228 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1281](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1281)) | metoda `toolStripButton7_Click` | `frmPrijemVozaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-229 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1670](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1670)) | „Potvrdi“ | `frmPrijemVozaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-230 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1719](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1719)) | „Potvrdi“ | `frmPrijemVozaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-231 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1774](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1774)) | „Potvrdi“ | `frmPrijemVozaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-232 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1793](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1793)) | „Potvrdi“ | `frmPrijemVozaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-233 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1815](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1815)) | „Potvrdi“ | `frmOtpremaKontejneraKamionomIzKontejnera` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-234 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1823](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1823)) | „Potvrdi“ | `frmPrijemKontejneraKamionLegetUvoz` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-235 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1858](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1858)) | „Potvrdi“ | `frmOtpremaVozaIzPlana` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-236 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:1888](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L1888)) | „Potvrdi“ | `RN12MedjuskladisniKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-237 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2066](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2066)) | „Zapisnik o nepravilnosti“ | `ZapisnikONepravilnosti` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-238 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2072](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2072)) | „Dodaj izvoznom vozu iz uvoza“ | `frmFormiranjePlanaIzvoz` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-239 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2289](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2289)) | „Otvori RN“ | `RN1PrijemVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-240 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2294](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2294)) | „Otvori RN“ | `RN2OtpremaVoza` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-241 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2301](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2301)) | „Otvori RN“ | `RN4PrijemPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-242 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2306](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2306)) | „Otvori RN“ | `RN5PrijemPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-243 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2312](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2312)) | „Otvori RN“ | `RN6OtpremaPlatforme` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-244 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2318](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2318)) | „Otvori RN“ | `RN7OtpremaPlatforme2` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-245 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2327](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2327)) | „Otvori RN“ | `RN12MedjuskladisniKontejnera` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-246 | `frmRadniNalogInterniPregled` ([frmRadniNalogInterniPregled.cs:2350](../Saobracaj/Uvoz/frmRadniNalogInterniPregled.cs#L2350)) | „Pregledaj podatke“ | `frmScenarioSCI` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-247 | `frmRadniNalogTransport` ([frmRadniNalogTransport.cs:398](../Saobracaj/Dokumenta/frmRadniNalogTransport.cs#L398)) | „Autoprevozni list“ | `frmAutoprevozniList2` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-248 | `IntermodalniKomN` ([IntermodalniKomN.cs:36](../Saobracaj/MainLeget/Intermodalni/IntermodalniKomN.cs#L36)) | „Lista otvorenih naloga“ | `frmRadniNalogInterniPregled` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-249 | `RN12MedjuskladisniKontejnera` ([RN12MedjuskladisniKontejnera.cs:533](../Saobracaj/RadniNalozi/RN12MedjuskladisniKontejnera.cs#L533)) | „KONTEJNER NA SKLADIŠTU“ | `frmKontejnerTekuce` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-250 | `RN12MedjuskladisniKontejnera` ([RN12MedjuskladisniKontejnera.cs:605](../Saobracaj/RadniNalozi/RN12MedjuskladisniKontejnera.cs#L605)) | „Dodela polja“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-251 | `RN1PrijemVoza` ([RN1PrijemVoza.cs:576](../Saobracaj/RadniNalozi/RN1PrijemVoza.cs#L576)) | „Dodela polja“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-252 | `RN1PrijemVoza` ([RN1PrijemVoza.cs:784](../Saobracaj/RadniNalozi/RN1PrijemVoza.cs#L784)) | „Pregled radnih naloga Central“ | `frmAnalizaRadnihNaloga` | Show | **prozor** | izbor ili pomoćni prikaz |
| F-253 | `RN1PrijemVoza` ([RN1PrijemVoza.cs:817](../Saobracaj/RadniNalozi/RN1PrijemVoza.cs#L817)) | metoda `button4_Click` | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-254 | `RN4PrijemPlatforme` ([RN4PrijemPlatforme.cs:710](../Saobracaj/RadniNalozi/RN4PrijemPlatforme.cs#L710)) | metoda `button1_Click` | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-255 | `RN4PrijemPlatforme` ([RN4PrijemPlatforme.cs:718](../Saobracaj/RadniNalozi/RN4PrijemPlatforme.cs#L718)) | „Dodela polja“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-256 | `RN4PrijemPlatforme` ([RN4PrijemPlatforme.cs:724](../Saobracaj/RadniNalozi/RN4PrijemPlatforme.cs#L724)) | „Dodela polja“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-257 | `RN5PrijemPlatforme2` ([RN5PrijemPlatforme2.cs:568](../Saobracaj/RadniNalozi/RN5PrijemPlatforme2.cs#L568)) | metoda `button2_Click` | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-258 | `RN6OtpremaPlatforme` ([RN6OtpremaPlatforme.cs:751](../Saobracaj/RadniNalozi/RN6OtpremaPlatforme.cs#L751)) | metoda `button2_Click` | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |

### Kapija (8)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-259 | `frmKapija1` ([frmKapija1.cs:36](../Saobracaj/MainLeget/Kapija/frmKapija1.cs#L36)) | „Lista naloga u NAJAVI“ | `frmKapijaOtvoreniNalozi` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-260 | `frmKapijaOtvoreniNalozi` ([frmKapijaOtvoreniNalozi.cs:483](../Saobracaj/Kapija/frmKapijaOtvoreniNalozi.cs#L483)) | metoda `FormirajRadniNalog` | `frmPrijemVozaIzPlana` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-261 | `frmKapijaOtvoreniNalozi` ([frmKapijaOtvoreniNalozi.cs:491](../Saobracaj/Kapija/frmKapijaOtvoreniNalozi.cs#L491)) | metoda `FormirajRadniNalog` | `frmOtpremaKontejneraKamionomIzKontejnera` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-262 | `frmKapijaOtvoreniNalozi` ([frmKapijaOtvoreniNalozi.cs:508](../Saobracaj/Kapija/frmKapijaOtvoreniNalozi.cs#L508)) | metoda `FormirajRadniNalog` | `frmPrijemVozaIzPlana` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-263 | `frmKapijaOtvoreniNalozi` ([frmKapijaOtvoreniNalozi.cs:561](../Saobracaj/Kapija/frmKapijaOtvoreniNalozi.cs#L561)) | metoda `FormirajRadniNalog` | `frmPrijemVozaIzPlana` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-264 | `frmKapijaOtvoreniNalozi` ([frmKapijaOtvoreniNalozi.cs:580](../Saobracaj/Kapija/frmKapijaOtvoreniNalozi.cs#L580)) | metoda `FormirajRadniNalog` | `frmPrijemVozaIzPlana` | Show | **prozor** | dokument otvoren iz liste naloga ili plana |
| F-265 | `frmPregledKamiona` ([frmPregledKamiona.cs:185](../Saobracaj/Kapija/frmPregledKamiona.cs#L185)) | „Otvori“ | `frmKamionDetalji` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |
| F-266 | `frmPregledKamiona` ([frmPregledKamiona.cs:192](../Saobracaj/Kapija/frmPregledKamiona.cs#L192)) | „Otvori“ | `frmKamionDetalji` | Show | **prozor** | pozivalac osvežava podatke kad se forma zatvori |

### Prijem i otprema kamiona (20)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-267 | `frmPlatforma` ([frmPlatforma.cs:287](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPlatforma.cs#L287)) | „Radni nalog kalmar“ | `frmDodelaSkladista` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-268 | `frmPlatforma` ([frmPlatforma.cs:325](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPlatforma.cs#L325)) | „Pregled“ | `frmPrijemKamionaDetalji` | Show | **proveriti** |  |
| F-269 | `frmPlatforma` ([frmPlatforma.cs:560](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPlatforma.cs#L560)) | „Potvrdi pregled“ | `frmPregledacPlatforma` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-270 | `frmPlatformaOtprema` ([frmPlatformaOtprema.cs:304](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPlatformaOtprema.cs#L304)) | „Radni nalog kalmar“ | `frmDodelaSkladista` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-271 | `frmPrijemIOtpremaCerada` ([frmPrijemIOtpremaCerada.cs:24](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs#L24)) | „Prijem“ | `frmCerada` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-272 | `frmPrijemIOtpremaCerada` ([frmPrijemIOtpremaCerada.cs:30](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs#L30)) | „Otprema“ | `frmCeradaOtprema` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-273 | `frmPrijemIOtpremaCerada` ([frmPrijemIOtpremaCerada.cs:36](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs#L36)) | „Vaga“ | `VaganjePregled` | ShowDialog | **ugraditi** | pločica menija (tačka 2.3) |
| F-274 | `frmPrijemIOtpremaKamiona1` ([frmPrijemIOtpremaKamiona1.cs:74](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaKamiona1.cs#L74)) | „PREGLEDAČ“ | `Pregledac` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-275 | `frmPrijemIOtpremaPlatforma` ([frmPrijemIOtpremaPlatforma.cs:24](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs#L24)) | „Prijem“ | `frmPlatforma` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-276 | `frmPrijemIOtpremaPlatforma` ([frmPrijemIOtpremaPlatforma.cs:30](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs#L30)) | „Vaga“ | `VaganjePregled` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-277 | `frmPrijemIOtpremaPlatforma` ([frmPrijemIOtpremaPlatforma.cs:36](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs#L36)) | „Otprema“ | `frmPlatformaOtprema` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-278 | `Pregledac` ([Pregledac.cs:394](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/Pregledac.cs#L394)) | „Evidencija nepravilnosti“ | `frmNepravilnostPregledac` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-279 | `Pregledac` ([Pregledac.cs:461](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/Pregledac.cs#L461)) | „Izradi CIR“ | `frmCIR` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |
| F-280 | `Pregledac` ([Pregledac.cs:511](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/Pregledac.cs#L511)) | „Dodatne usluge“ | `frmDodatneUsluge` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-281 | `Pregledac` ([Pregledac.cs:534](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/Pregledac.cs#L534)) | „Fotografije“ | `frmFotografijePregledac` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-282 | `Pregledac` ([Pregledac.cs:551](../Saobracaj/MainLeget/PrijemIOtpremaKamiona/Pregledac.cs#L551)) | „Tara kontejnera“ | `frmTaraKontejnera` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-283 | `Vaganje` ([Vaganje.cs:514](../Saobracaj/Izvoz/Vaganje.cs#L514)) | „Izveštaj“ | `IzvestajVaganja` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-284 | `Vaganje` ([Vaganje.cs:671](../Saobracaj/Izvoz/Vaganje.cs#L671)) | metoda `button2_Click` | `IzvestajVaganja` | Show | **prozor** | štampa, izveštaj ili prikaz fajla |
| F-285 | `VaganjePregled` ([VaganjePregled.cs:208](../Saobracaj/Izvoz/VaganjePregled.cs#L208)) | „Otvori“ | `Vaganje` | Show | **prozor** | unos ili detalj uz otvorenu listu |
| F-286 | `VaganjePregled` ([VaganjePregled.cs:276](../Saobracaj/Izvoz/VaganjePregled.cs#L276)) | „Otvori“ | `Vaganje` | Show | **prozor** | unos ili detalj uz otvorenu listu |

### Operacije pretovari (9)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-287 | `frmPretovarPrijem` ([frmPretovarPrijem.cs:158](../Saobracaj/MainLeget/Pretovari/frmPretovarPrijem.cs#L158)) | „Radni nalog kalmar“ | `RN12MedjuskladisniKontejnera` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-288 | `frmPretovarPrijem` ([frmPretovarPrijem.cs:168](../Saobracaj/MainLeget/Pretovari/frmPretovarPrijem.cs#L168)) | „Radni nalog kalmar“ | `frmPrijemKontejneraKamionLegetUvoz` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-289 | `frmPretovarPrijem` ([frmPretovarPrijem.cs:332](../Saobracaj/MainLeget/Pretovari/frmPretovarPrijem.cs#L332)) | „Radni nalog pretovar“ | `Prijemnica` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-290 | `frmPretovarPrijem` ([frmPretovarPrijem.cs:346](../Saobracaj/MainLeget/Pretovari/frmPretovarPrijem.cs#L346)) | „Radni nalog pretovar“ | `Otpremnica` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-291 | `frmPretovarPrijem` ([frmPretovarPrijem.cs:364](../Saobracaj/MainLeget/Pretovari/frmPretovarPrijem.cs#L364)) | „Radni nalog pretovar“ | `RN12MedjuskladisniKontejnera` | ShowDialog | **prozor** | dijalog: pozivalac čeka rezultat |
| F-292 | `PretovariPrijem` ([PretovariPrijem.cs:24](../Saobracaj/MainLeget/Pretovari/PretovariPrijem.cs#L24)) | „Prijem“ | `frmPretovarPrijem` | Show | **ugraditi** | pločica menija (tačka 2.3) |
| F-293 | `Prijemnica` ([Prijemnica.cs:489](../Saobracaj/RadniNalozi/Prijemnica.cs#L489)) | „POTVRDA PRETOVARA“ | `PrijemnicaPregled` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-294 | `Prijemnica` ([Prijemnica.cs:600](../Saobracaj/RadniNalozi/Prijemnica.cs#L600)) | „PRETOVAR PREGLED“ | `PrijemnicaPregled` | Show | **prozor** | drugi dokument uz otvoren dokument |
| F-295 | `Prijemnica` ([Prijemnica.cs:688](../Saobracaj/RadniNalozi/Prijemnica.cs#L688)) | „Zapisnik o oštećenju“ | `ZapisnikOOstecenjuRobe` | Show | **prozor** | pomoćna forma uz dokument koji ostaje otvoren |

### Glavni prozor NewMain (2)

| Br. | Izvorna forma | Dugme | Ciljna forma | Način | Predlog | Razlog |
|---|---|---|---|---|---|---|
| F-296 | `NewMain` ([NewMain.cs:433](../Saobracaj/MainLeget/NewMain.cs#L433)) | metoda `ShowHome` | `GlavniEkran` | Show | **—** | glavni prozor (Dashboard, dugme „!!!“), van ovog popisa |
| F-297 | `NewMain` ([NewMain.cs:1186](../Saobracaj/MainLeget/NewMain.cs#L1186)) | „!!!“ | `AdministracijaPravoPristupa` | Show | **—** | glavni prozor (Dashboard, dugme „!!!“), van ovog popisa |

