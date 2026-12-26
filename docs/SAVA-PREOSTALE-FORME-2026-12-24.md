# Forme bez Sava izgleda – Leget, novi izgled (stanje 24.12.2026.)

Forme koje korisnik firme Leget može da otvori iz `NewMain`, a nemaju stil Sava. Statička analiza koda (commit 4d0bc981). Sakrivena dugmad se ne računaju.

## Ukratko

- Dostupnih formi: **241**. Bez Sava izgleda: **128**. Sa Sava izgledom: **112**, bez kontrola za stil: **1** (`frmIzvestajCarinskoObelezje`).
- U odnosu na spisak od 27.11. (162): **5** formi je novo na spisku, **1** je dobilo stil, **38** se više ne pojavljuje.

| Modul | Bez Sava izgleda |
|---|---|
| Glavni prozor | 1 |
| Početni ekran (Dashboard) | 1 |
| Logistika izvoza | 14 |
| Drumski transport | 32 |
| Železnički transport | 1 |
| Intermodalni terminal | 42 |
| Prijem i otprema vozova | 3 |
| Prijem i otprema kamiona | 14 |
| Depo | 1 |
| Operacije pretovari | 9 |
| Kapija | 4 |
| Podešavanja sistema | 4 |
| Administracija | 2 |
| **Ukupno** | **128** |

Svaka forma se broji jednom, u prvom modulu po redosledu levog menija. Ostali su u koloni „Otvara se i iz“.

Napomene: **novo** = nije bila na spisku od 27.11. **delimično** = koristi nešto iz stila Sava, ali forma nije sređena.

## Glavni prozor (1)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 1 | NewMain | `MainLeget/NewMain.cs` |  | delimično: samo donji deo levog menija |

## Početni ekran (Dashboard) (1)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 2 | GlavniEkran | `MainLeget/GlavniEkran.cs` |  |  |

## Logistika izvoza (14)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 3 | frmCarinskiPostupak | `Izvoz/frmCarinskiPostupak.cs` |  |  |
| 4 | frmGrupniUnosPoljaIzvoz | `Izvoz/frmGrupniUnosPoljaIzvoz.cs` |  |  |
| 5 | frmIzvozPregledKontejneraDrumskeUsluge | `Izvoz/frmIzvozPregledKontejneraDrumskeUsluge.cs` | Intermodalni terminal |  |
| 6 | frmKontaktOsobe | `Dokumenta/frmKontaktOsobe.cs` | Drumski transport, Intermodalni terminal, Kapija, Podešavanja sistema |  |
| 7 | frmLogTokaProcesa | `Izvoz/frmLogTokaProcesa.cs` |  |  |
| 8 | frmPregledGrupaKontejneraIzvoz | `Izvoz/frmPregledGrupaKontejneraIzvoz.cs` |  |  |
| 9 | frmPregledPorudzbenica | `Izvoz/frmPreglegPorudzbenica.cs` |  |  |
| 10 | frmProdajniNalogIzvoz | `Izvoz/frmProdajniNalogIzvoz.cs` |  | delimično: samo provera boje dugmeta |
| 11 | frmProdajniNalogIzvozTabela | `Izvoz/frmProdajniNalogIzvozTabela.cs` |  |  |
| 12 | frmRelacija | `Izvoz/frmRelacija.cs` |  |  |
| 13 | LogistikaIzvoza0 | `MainLeget/Izvoz/LogistikaIzvoza0.cs` |  |  |
| 14 | LogistikaIzvoza1 | `MainLeget/Izvoz/LogistikaIzvoza1.cs` |  |  |
| 15 | LogistikaIzvoza2 | `MainLeget/Izvoz/LogistikaIzvoza2.cs` |  |  |
| 16 | NalogIzvozaZaOtpremu | `MainLeget/Izvoz/NalogIzvozaZaOtpremu.cs` |  |  |

## Drumski transport (32)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 17 | Cerade | `MainLeget/Drumski/Cerade.cs` |  |  |
| 18 | Drumski1 | `MainLeget/Drumski/Drumski1.cs` |  |  |
| 19 | frmAutomobilEdit | `Drumski/frmAutomobilEdit.cs` |  |  |
| 20 | frmAutomobiliDrumski | `Drumski/frmAutomobiliDrumski.cs` |  |  |
| 21 | frmBrojFaktureModal | `Drumski/frmBrojFaktureModal.cs` |  |  |
| 22 | frmDrumski | `Drumski/frmDrumski.cs` |  |  |
| 23 | frmDrumski1 | `Drumski/frmDrumski1.cs` |  |  |
| 24 | frmFormaZaVozace | `DrumskiApp/frmFormaZaVozace.cs` |  |  |
| 25 | frmListaProtokola | `Drumski/frmListaProtokola.cs` |  |  |
| 26 | frmNalogZaFakturisanje | `Drumski/frmNalogZaFakturisanje.cs` |  |  |
| 27 | frmObradaUlaznihFaktura | `Drumski/frmObradaUlaznihFaktura.cs` |  |  |
| 28 | frmPartnerji | `Sifarnici/frmPartnerji.cs` | Podešavanja sistema |  |
| 29 | frmPartnerjiFirme | `Sifarnici/frmPartnerjiFirme.cs` | Podešavanja sistema |  |
| 30 | frmPodesavanjeRaspolozivosti | `Drumski/frmPodesavanjeRaspolozivosti.cs` |  |  |
| 31 | frmPregledFajlova | `Drumski/frmPregledFajlova.cs` |  |  |
| 32 | frmPregledNalogaDrumski | `Drumski/frmPregledNalogaDrumski.cs` |  |  |
| 33 | frmPregledPorukeVozacu | `Drumski/frmPregledPorukeVozacu.cs` |  |  |
| 34 | frmProtokolTransportnogNaloga | `Drumski/frmProtokolTransportnogNaloga.cs` |  |  |
| 35 | frmStatus | `Drumski/frmStatus.cs` |  |  |
| 36 | frmTerminalPrivremeni | `RNI/frmTerminalPrivremeni.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 37 | frmTerminalPrivremeniArhiva | `RNI/frmTerminalPrivremeniArhiva.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 38 | frmTerminalPrivremeniDokumenta | `RNI/frmTerminalPrivremeniDokumenta.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 39 | frmTerminalPrivremeniExcel | `RNI/frmTerminalPrivremeniExcel.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 40 | frmTerminalPrivremeniLog | `RNI/frmTerminalPrivremeniLog.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 41 | frmTerminalPrivremeniOpstiIzvoz | `RNI/frmTerminalPrivremeniOpstiIzvoz.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 42 | frmTerminalPrivremeniPromeni | `RNI/frmTerminalPrivremeniPromeni.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 43 | frmTerminalPrivremeniSlike | `RNI/frmTerminalPrivremeniSlike.cs` | Intermodalni terminal | ne radi se: forma u upotrebi (dogovor 25.12.) |
| 44 | NalogZaDrumski | `MainLeget/Drumski/NalogZaDrumski.cs` |  |  |
| 45 | PakovanjeKamiona1 | `Drumski/PakovanjeKamiona1.cs` |  |  |
| 46 | PakovanjeKamionaCerade | `Drumski/PakovanjeKamionaCerade.cs` |  |  |
| 47 | Platforma | `MainLeget/Drumski/Platforma.cs` |  |  |
| 48 | VanGabaritni | `MainLeget/Drumski/VanGabaritni.cs` |  |  |

## Železnički transport (1)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 49 | frmNHM | `Sifarnici/frmNHM.cs` |  | novo; **Sava urađen 24.12.** (`frmNHM.Sava.cs`) |

## Intermodalni terminal (42)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 50 | frmCIR | `Dokumenta/frmCIR.cs` | Prijem i otprema kamiona, Kapija | **Sava urađen 25.12.** (`frmCIR.Sava.cs`) |
| 51 | frmDodatniList | `Izvestaji/frmDodatniList.cs` | Kapija | **Sava urađen 25.12.** (`frmDodatniList.Sava.cs`) |
| 52 | frmDodelaSkladista | `RadniNalozi/frmDodelaSkladista.cs` | Prijem i otprema kamiona, Operacije pretovari, Kapija | **Sava urađen 25.12.** (`frmDodelaSkladista.Sava.cs`) |
| 53 | frmDokumentaOtpremaKontejnera | `Dokumenta/frmDokumentaOtpremaKontejnera.cs` | Kapija | **Sava urađen 25.12.** (`frmDokumentaOtpremaKontejnera.Sava.cs`) |
| 54 | frmDokumentaPrijemKontejneraKamion | `Dokumenta/frmDokumentaPrijemKontejneraKamion.cs` | Operacije pretovari, Kapija | **Sava urađen 25.12.** (`frmDokumentaPrijemKontejneraKamion.Sava.cs`) |
| 55 | frmDokumentaPrijemKontejneraVoz | `Dokumenta/frmDokumentaPrijemKontejneraVoz.cs` | Kapija | **Sava urađen 25.12.** (`frmDokumentaPrijemKontejneraVoz.Sava.cs`) |
| 56 | frmFormiranjePlanaIzvoz | `Izvoz/frmFormiranjePlanaIzvoz.cs` |  | **Sava urađen 25.12.** (`frmFormiranjePlanaIzvoz.Sava.cs`) |
| 57 | frmIzvozKonacna | `Izvoz/frmIzvozKonacna.cs` |  | **Sava urađen 25.12.** (`frmIzvozKonacna.Sava.cs`) |
| 58 | frmIzvozKonacnaTable | `Izvoz/frmIzvozKonacnaTable.cs` |  | **Sava urađen 25.12.** (`frmIzvozKonacnaTable.Sava.cs`) |
| 59 | frmIzvozKopiranjeUslugaKontejnera1 | `Izvoz/frmIzvozKopiranjeUslugaKontejnera1.cs` |  | **Sava urađen 25.12.** (`frmIzvozKopiranjeUslugaKontejnera1.Sava.cs`) |
| 60 | frmIzvozUnosManipulacije | `Izvoz/frmIzvozUnosManipulacije.cs` |  | **Sava urađen 25.12.** (`frmIzvozUnosManipulacije.Sava.cs`) |
| 61 | frmKontaktOsobeMU | `Izvoz/frmKontaktOsobeMU.cs` |  | **Sava urađen 25.12.** (`frmKontaktOsobeMU.Sava.cs`) |
| 62 | frmKontejneriNaPrijemnici | `Dokumenta/frmKontejneriNaPrijemnici.cs` | Operacije pretovari, Kapija | **Sava urađen 25.12.** (`frmKontejneriNaPrijemnici.Sava.cs`) |
| 63 | frmLagerOperater | `Promet/frmLagerOperater.cs` | Kapija | **Sava urađen 25.12.** (`frmLagerOperater.Sava.cs`) |
| 64 | frmManipulacije | `Dokumenta/frmManipulacije.cs` | Kapija | **Sava urađen 25.12.** (`frmManipulacije.Sava.cs`) |
| 65 | frmNalogZaPrevoz | `Dokumenta/frmNalogZaPrevoz.cs` | Kapija | **Sava urađen 25.12.** (`frmNalogZaPrevoz.Sava.cs`) |
| 66 | frmOtpremaKontejnera | `Dokumenta/frmOtpremaKontejnera.cs` | Kapija | **Sava urađen 25.12.** (`frmOtpremaKontejnera.Sava.cs`) |
| 67 | frmOtpremaKontejneraIzvozKamion | `Dokumenta/frmOtpremaKontejneraIzvozKamion.cs` | Kapija | **Sava urađen 25.12.** (`frmOtpremaKontejneraIzvozKamion.Sava.cs`) |
| 68 | frmOtpremaKontejneraKamionomIzKontejnera | `Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs` | Kapija | **Sava urađen 25.12.** (`frmOtpremaKontejneraKamionomIzKontejnera.Sava.cs`) |
| 69 | frmOtpremaKontejneraLegetIZVOZ | `Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs` |  | **Sava urađen 25.12.** (`frmOtpremaKontejneraLegetIZVOZ.Sava.cs`) |
| 70 | frmOtpremaKontejneraUvozKamion | `Dokumenta/frmOtpremaKontejneraUvozKamion.cs` | Kapija | **Sava urađen 25.12.** (`frmOtpremaKontejneraUvozKamion.Sava.cs`) |
| 71 | frmOtpremaVozaIzPlana | `Izvoz/frmOtpremaVozaIzPlana.cs` |  | **Sava urađen 25.12.** (`frmOtpremaVozaIzPlana.Sava.cs`) |
| 72 | frmPovezivanjeKontejneraIVagona | `Dokumenta/frmPovezivanjeKontejneraIVagona.cs` | Kapija | **Sava urađen 25.12.** (`frmPovezivanjeKontejneraIVagona.Sava.cs`) |
| 73 | frmPregledNarucenihManipulacija | `Dokumenta/frmPregledNarucenihManipulacija.cs` | Kapija | **Sava urađen 25.12.** (`frmPregledNarucenihManipulacija.Sava.cs`) |
| 74 | frmPregledSkladistaNovi | `RadniNalozi/frmPregledSkladistaNovi.cs` | Prijem i otprema kamiona, Operacije pretovari, Kapija | **Sava urađen 25.12.** (`frmPregledSkladistaNovi.Sava.cs`) |
| 75 | frmPrijemKontejneraKamionLegetIzvoz | `Dokumenta/frmPrijemKontejneraKamionLegetIzvoz.cs` | Kapija | **Sava urađen 25.12.** (`frmPrijemKontejneraKamionLegetIzvoz.Sava.cs`) |
| 76 | frmPrijemKontejneraKamionLegetUvoz | `Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs` | Operacije pretovari, Kapija | **Sava urađen 25.12.** (`frmPrijemKontejneraKamionLegetUvoz.Sava.cs`) |
| 77 | frmPrijemKontejneraLegetVozUvoz | `Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs` | Kapija | **Sava urađen 25.12.** (`frmPrijemKontejneraLegetVozUvoz.Sava.cs`) |
| 78 | frmPrijemVozaIzPlana | `Uvoz/frmPrijemVozaIzPlana.cs` | Kapija | **Sava urađen 25.12.** (`frmPrijemVozaIzPlana.Sava.cs`) |
| 79 | frmRadniNalogInterniPregled | `Uvoz/frmRadniNalogInterniPregled.cs` |  | **Sava urađen 25.12.** (`frmRadniNalogInterniPregled.Sava.cs`) |
| 80 | frmTovarniList | `Testiranje/frmTovarniList.cs` | Kapija | **Sava urađen 25.12.** (`frmTovarniList.Sava.cs`) |
| 81 | Intermodalni1 | `MainLeget/Intermodalni/Intermodalni1.cs` |  | **Sava urađen 25.12.** (`Intermodalni1.Sava.cs`) |
| 82 | IntermodalniKomN | `MainLeget/Intermodalni/IntermodalniKomN.cs` |  | **Sava urađen 25.12.** (`IntermodalniKomN.Sava.cs`) |
| 83 | RN12MedjuskladisniKontejnera | `RadniNalozi/RN12MedjuskladisniKontejnera.cs` | Operacije pretovari | **Sava urađen 25.12.** (`RN12MedjuskladisniKontejnera.Sava.cs`) |
| 84 | RN1PrijemVoza | `RadniNalozi/RN1PrijemVoza.cs` | Kapija | **Sava urađen 25.12.** (`RN1PrijemVoza.Sava.cs`) |
| 85 | RN2OtpremaVoza | `RadniNalozi/RN2OtpremaVoza.cs` |  | **Sava urađen 25.12.** (`RN2OtpremaVoza.Sava.cs`) |
| 86 | RN4PrijemPlatforme | `RadniNalozi/RN4PrijemPlatforme.cs` | Kapija | **Sava urađen 25.12.** (`RN4PrijemPlatforme.Sava.cs`) |
| 87 | RN5PrijemPlatforme2 | `RadniNalozi/RN5PrijemPlatforme2.cs` | Kapija | **Sava urađen 25.12.** (`RN5PrijemPlatforme2.Sava.cs`) |
| 88 | RN6OtpremaPlatforme | `RadniNalozi/RN6OtpremaPlatforme.cs` | Kapija | **Sava urađen 25.12.** (`RN6OtpremaPlatforme.Sava.cs`) |
| 89 | RN7OtpremaPlatforme2 | `RadniNalozi/RN7OtpremaPlatforme2.cs` | Kapija | **Sava urađen 25.12.** (`RN7OtpremaPlatforme2.Sava.cs`) |
| 90 | VozniPlanovi | `MainLeget/Intermodalni/VozniPlanovi.cs` |  | **Sava urađen 25.12.** (`VozniPlanovi.Sava.cs`) |
| 91 | ZapisnikONepravilnosti | `Uvoz/ZapisnikONepravilnosti.cs` |  | **Sava urađen 25.12.** (`ZapisnikONepravilnosti.Sava.cs`) |

## Prijem i otprema vozova (3)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 92 | frmVozOtprema | `MainLeget/Prijemiotpremavozova/frmVozOtprema.cs` |  |  |
| 93 | frmVozPrijem | `MainLeget/Prijemiotpremavozova/frmVozPrijem.cs` |  |  |
| 94 | PrijemIOtpremaVozova1 | `MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs` |  |  |

## Prijem i otprema kamiona (14)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 95 | frmCerada | `MainLeget/PrijemIOtpremaKamiona/frmCerada.cs` |  | **Sava urađen 25.12.** (`frmCerada.Sava.cs`) |
| 96 | frmCeradaOtprema | `MainLeget/PrijemIOtpremaKamiona/frmCeradaOtprema.cs` |  | **Sava urađen 25.12.** (`frmCeradaOtprema.Sava.cs`) |
| 97 | frmPlatforma | `MainLeget/PrijemIOtpremaKamiona/frmPlatforma.cs` |  | **Sava urađen 25.12.** (`frmPlatforma.Sava.cs`) |
| 98 | frmPlatformaOtprema | `MainLeget/PrijemIOtpremaKamiona/frmPlatformaOtprema.cs` |  | **Sava urađen 25.12.** (`frmPlatformaOtprema.Sava.cs`) |
| 99 | frmPregledacSlike | `MainLeget/PrijemIOtpremaKamiona/frmPregledacSlike.cs` |  | novo; **Sava urađen 25.12.** (`frmPregledacSlike.Sava.cs`) |
| 100 | frmPrijemIOtpremaCerada | `MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs` |  | **Sava urađen 25.12.** (`frmPrijemIOtpremaCerada.Sava.cs`) |
| 101 | frmPrijemIOtpremaKamiona1 | `MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaKamiona1.cs` |  | **Sava urađen 25.12.** (`frmPrijemIOtpremaKamiona1.Sava.cs`) |
| 102 | frmPrijemIOtpremaPlatforma | `MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs` |  | **Sava urađen 25.12.** (`frmPrijemIOtpremaPlatforma.Sava.cs`) |
| 103 | frmPrijemKamionaDetalji | `MainLeget/PrijemIOtpremaKamiona/frmPrijemKamionaDetalji.cs` |  | **Sava urađen 25.12.** (`frmPrijemKamionaDetalji.Sava.cs`) |
| 104 | frmTaraKontejnera | `MainLeget/PrijemIOtpremaKamiona/frmTaraKontejnera.cs` |  | novo; **Sava urađen 25.12.** (`frmTaraKontejnera.Sava.cs`) |
| 105 | IzvestajVaganja | `Izvoz/IzvestajVaganja.cs` |  | **Sava urađen 25.12.** (`IzvestajVaganja.Sava.cs`) |
| 106 | Pregledac | `MainLeget/PrijemIOtpremaKamiona/Pregledac.cs` |  | **Sava urađen 25.12.** (`Pregledac.Sava.cs`) |
| 107 | Vaganje | `Izvoz/Vaganje.cs` |  | **Sava urađen 25.12.** (`Vaganje.Sava.cs`) |
| 108 | VaganjePregled | `Izvoz/VaganjePregled.cs` |  | **Sava urađen 25.12.** (`VaganjePregled.Sava.cs`) |

## Depo (1)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 109 | DepoMain | `MainLeget/Depocnt/DepoMain.cs` |  |  |

## Operacije pretovari (9)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 110 | frmPretovariSkladista | `MainLeget/Pretovari/frmPretovariSkladista.cs` |  | **Sava urađen 25.12.** (`frmPretovariSkladista.Sava.cs`) |
| 111 | frmPretovarPrijem | `MainLeget/Pretovari/frmPretovarPrijem.cs` |  | **Sava urađen 25.12.** (`frmPretovarPrijem.Sava.cs`) |
| 112 | Otpremnica | `RadniNalozi/Otpremnica.cs` |  | **Sava urađen 25.12.** (`Otpremnica.Sava.cs`) |
| 113 | OtpremnicaPregled | `RadniNalozi/OtpremnicaPregled.cs` |  | **Sava urađen 25.12.** (`OtpremnicaPregled.Sava.cs`) |
| 114 | PretovariMain | `MainLeget/Pretovari/PretovariMain.cs` |  | **Sava urađen 25.12.** (`PretovariMain.Sava.cs`) |
| 115 | PretovariPrijem | `MainLeget/Pretovari/PretovariPrijem.cs` |  | **Sava urađen 25.12.** (`PretovariPrijem.Sava.cs`) |
| 116 | Prijemnica | `RadniNalozi/Prijemnica.cs` |  | **Sava urađen 25.12.** (`Prijemnica.Sava.cs`) |
| 117 | PrijemnicaPregled | `RadniNalozi/PrijemnicaPregled.cs` |  | **Sava urađen 25.12.** (`PrijemnicaPregled.Sava.cs`) |
| 118 | ZapisnikOOstecenjuRobe | `Uvoz/ZapisnikOOstecenjuRobe.cs` |  | **Sava urađen 25.12.** (`ZapisnikOOstecenjuRobe.Sava.cs`) |

## Kapija (4)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 119 | frmKamionDetalji | `Kapija/frmKamionDetalji.cs` |  | **Sava urađen 25.12.** (`frmKamionDetalji.Sava.cs`) |
| 120 | frmKapija1 | `MainLeget/Kapija/frmKapija1.cs` |  | **Sava urađen 25.12.** (`frmKapija1.Sava.cs`) |
| 121 | frmKapijaOtvoreniNalozi | `Kapija/frmKapijaOtvoreniNalozi.cs` |  | **Sava urađen 25.12.** (`frmKapijaOtvoreniNalozi.Sava.cs`) |
| 122 | frmPregledKamiona | `Kapija/frmPregledKamiona.cs` |  | **Sava urađen 25.12.** (`frmPregledKamiona.Sava.cs`) |

## Podešavanja sistema (4)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 123 | frmJediniceMere | `Sifarnici/frmJediniceMere.cs` |  | novo; **Sava urađen 25.12.** (`frmJediniceMere.Sava.cs`) |
| 124 | frmTipKontejnera | `TrackModal/Sifarnici/frmTipKontejnera.cs` |  | **Sava urađen 25.12.** (`frmTipKontejnera.Sava.cs`) |
| 125 | frmValute | `Izvoz/frmValute.cs` |  | novo; **Sava urađen 25.12.** (`frmValute.Sava.cs`) |
| 126 | Podesavanje1 | `MainLeget/Podesavanjesistema/Podesavanje1.cs` |  | **Sava urađen 25.12.** (`Podesavanje1.Sava.cs`) |

## Administracija (2)

| # | Forma | Fajl | Otvara se i iz | Napomena |
|---|---|---|---|---|
| 127 | Administracija1 | `Administracija/Administracija1.cs` |  | **Sava urađen 25.12.** (`Administracija1.Sava.cs`) |
| 128 | AdministracijaPravoPristupa | `MainLeget/AdministracijaPravoPristupa.cs` |  | **Sava urađen 25.12.** (`AdministracijaPravoPristupa.Sava.cs`) |

## Dobile stil posle 27.11. (1)

- frmKorisnici (`Administracija`)

## Sa spiska od 27.11., a više nisu dostupne iz NewMain (38)

- frmAutoprevozniList2 (`Dokumenta`)
- frmNajavaKomitemtaDokument (`Dokumenta`)
- frmPopisKontejneraStampa (`Dokumenta`)
- frmPopisKonterjnera (`Dokumenta`)
- frmPutniNalog (`Dokumenta`)
- frmRadniNalogTransport (`Dokumenta`)
- DogovoreniPosloviIzvoza (`Izvoz`)
- frmDopunaPlanaPraznimIzvoz (`Izvoz`)
- frmFotografijePregledac (`MainLeget/PrijemIOtpremaKamiona`)
- frmPrijemIOtpremaVozova2 (`MainLeget/Prijemiotpremavozova`)
- frmPrijemIOtpremaVozova3 (`MainLeget/Prijemiotpremavozova`)
- frmPrijemIOtpremaVozova4 (`MainLeget/Prijemiotpremavozova`)
- frmAnalizaRadnihNaloga (`RadniNalozi`)
- frmAutoprevozniList2 (`TrackModal/Dokumeta`)
- frmCIRPregled (`TrackModal/Dokumeta`)
- frmDokumentaOtpremaKontejnera (`TrackModal/Dokumeta`)
- frmManipulacije (`TrackModal/Dokumeta`)
- frmNajavaKomitemtaDokument (`TrackModal/Dokumeta`)
- frmNalogZaPrevoz (`TrackModal/Dokumeta`)
- frmOtpremaKontejnera (`TrackModal/Dokumeta`)
- frmPregledOtpreme (`TrackModal/Dokumeta`)
- frmPregledVozova (`TrackModal/Dokumeta`)
- frmPrijemVozomPregled (`TrackModal/Dokumeta`)
- frmPutniNalog (`TrackModal/Dokumeta`)
- frmRadniNalogTransport (`TrackModal/Dokumeta`)
- frmVoz (`TrackModal/Dokumeta`)
- frmDodatniList (`TrackModal/Izvestaji`)
- UvozNHM (`Uvoz`)
- frmFormiranjePlana (`Uvoz`)
- frmKontejnerTekuceArhiv (`Uvoz`)
- frmPregledKontejneraDrumskeUsluge (`Uvoz`)
- frmPrijemKamionaIzPlana (`Uvoz`)
- frmUnosManipulacija (`Uvoz`)
- frmUvozKonacna (`Uvoz`)
- frmUvozKonacnaTable (`Uvoz`)
- frmUvozKopirajUslugeKontejnera (`Uvoz`)
- frmUvozUvoznici (`Uvoz`)
- frmVoziloUsluga (`Uvoz`)

## Kako je provereno

- Dostupnost: skripte iz `tools/analiza-formi` (grane za Leget, sakrivene kontrole se preskaču).
- Stil: forma se računa kao urađena ako ona, njeni partial fajlovi ili bazna klasa koriste `ThemeHelper`, `SavaTheme`, `SavaForme`, `SERStil`/`SERGrid`, `HRStil`/`HRGrid` ili `SifarnikTema`/`SifarnikGrid`.
- Forme nisu pokretane ni vizuelno pregledane. Prava korisnika iz baze nisu uzeta u obzir.
- `Config.cs` i `Tajne.cs` nisu uključeni u analizu.
