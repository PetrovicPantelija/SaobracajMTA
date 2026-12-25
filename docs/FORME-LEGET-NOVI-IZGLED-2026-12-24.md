# Forme koje se koriste – Leget, novi izgled (stanje 24.12.2026.)

Sve forme do kojih se iz `NewMain` može doći klikom, po kodu (commit 4d0bc981). Sakrivena dugmad se ne računaju. Prava iz baze se ne gledaju.

## Ukratko

- Formi koje se koriste: **241**
- Sa Sava izgledom: **112**
- Bez Sava izgleda: **116**, delimično: **12**
- Bez kontrola za stil: **1**

Stablo prikazuje prvi put do forme: ispod forme su forme koje ona otvara, uz natpis dugmeta.

Glavni prozor: `NewMain` (Sava: delimično). Početni ekran: `GlavniEkran` (Sava: NE).

### Logistika izvoza

- **LogistikaIzvoza1** — `MainLeget/Izvoz/LogistikaIzvoza1.cs` — Sava: **NE**
  - **LogistikaIzvoza0** — `MainLeget/Izvoz/LogistikaIzvoza0.cs` — „Porudžbenica“ — Sava: **NE**
    - **frmPregledPorudzbenica** — `Izvoz/frmPreglegPorudzbenica.cs` — „Izmeni postojeći“ — Sava: **NE**
    - **frmProdajniNalogIzvoz** — `Izvoz/frmProdajniNalogIzvoz.cs` — „Kreiraj novi“ — Sava: delimično
  - **LogistikaIzvoza2** — `MainLeget/Izvoz/LogistikaIzvoza2.cs` — „Formiranje naloga za otpremu“ — Sava: **NE**
    - **frmPregledGrupaKontejneraIzvoz** — `Izvoz/frmPregledGrupaKontejneraIzvoz.cs` — „Izmeni postojeći“ — Sava: **NE**
      - **frmLogTokaProcesa** — `Izvoz/frmLogTokaProcesa.cs` — „Otvori“ — Sava: **NE**
    - **frmProdajniNalogIzvozTabela** — `Izvoz/frmProdajniNalogIzvozTabela.cs` — „Kreiraj novi“ — Sava: **NE**
      - **frmGrupniUnosPoljaIzvoz** — `Izvoz/frmGrupniUnosPoljaIzvoz.cs` — `gridGroupingControl1` (TableControlCellClick) — Sava: **NE**
        - **frmCarinskiPostupak** — `Izvoz/frmCarinskiPostupak.cs` — „Carinski postupak“ — Sava: **NE**
          - **frmKontaktOsobe** — `Dokumenta/frmKontaktOsobe.cs` — `btnPolazna` (Click) — Sava: **NE**
        - **frmIzvozPregledKontejneraDrumskeUsluge** — `Izvoz/frmIzvozPregledKontejneraDrumskeUsluge.cs` — „Pusti Drumski uslugu“ — Sava: **NE**
        - **frmIzvozUslugeNaloga** — `Izvoz/frmIzvozUslugeNaloga.cs` — „Dodaj usluge“ — Sava: da
        - **frmRelacija** — `Izvoz/frmRelacija.cs` — „Relacija“ — Sava: **NE**
      - **NalogIzvozaZaOtpremu** — `MainLeget/Izvoz/NalogIzvozaZaOtpremu.cs` — `gridGroupingControl1` (TableControlCellClick) — Sava: **NE**

### Podešavanja sistema

- **Podesavanje1** — `MainLeget/Podesavanjesistema/Podesavanje1.cs` — Sava: **NE**
  - **frmJediniceMere** — `Sifarnici/frmJediniceMere.cs` — metoda `DodajSifarnike` — Sava: **NE**
  - **frmPartnerji** — `Sifarnici/frmPartnerji.cs` — „Partneri“ — Sava: **NE**
    - **frmKontaktOsobe** — `Dokumenta/frmKontaktOsobe.cs` — „Kontakt osobe“ — Sava: **NE**
    - **frmPartnerjiFirme** — `Sifarnici/frmPartnerjiFirme.cs` — „Firme“ — Sava: **NE**
  - **frmPozicija** — `TrackModal/Sifarnici/frmPozicija.cs` — „Pozicije“ — Sava: da
  - **frmSkladista** — `TrackModal/Sifarnici/frmSkladista.cs` — „Polja“ — Sava: da
    - **Mapa3DFRM** — `Mapa3D/Mapa3DFRM.cs` — metoda `frmSkladista_Load` — Sava: da
      - **frmDefinisiPoziciju** — `Tehnologija/frmDefinisiPoziciju.cs` — metoda `OtvoriPoziciju` — Sava: da
      - **frmKontejnerTekuce** — `Uvoz/frmKontejnerTekuce.cs` — metoda `OtvoriKontejnerTekuce` — Sava: da
      - **frmRN12InterniPrenos** — `TerminalMap/frmRN12InterniPrenos.cs` — metoda `OtvoriInterniPrenos` — Sava: da
      - **Mapa3DIzborPoljaDlg** — `Mapa3D/Mapa3DFRM.cs` — metoda `IzaberiPoljeObjekta` — Sava: da
      - **Mapa3DPoveziDlg** — `Mapa3D/Mapa3DDijalozi.cs` — metoda `PoveziPolje` — Sava: da
      - **Mapa3DTabelaDlg** — `Mapa3D/Mapa3DDijalozi.cs` — metoda `PoljaBezElementa` — Sava: da
      - **TerminalMapFRM** — `TerminalMap/TerminalMapFRM.cs` — metoda `Mapa3DFRM_Load` — Sava: da
        - **frmDodatneUsluge** — `Uvoz/frmDodatneUsluge.cs` — „Dodatne usluge“ — Sava: da
          - **frmIzvozDokumenta** — `Izvoz/frmIzvozDokumenta.cs` — „Dodeli slike“ — Sava: da
          - **UvozDokumenta** — `Uvoz/UvozDokumenta.cs` — „Dodeli slike“ — Sava: da
        - **Mapa3DElementDlg** — `Mapa3D/Mapa3DUredjivacDijalozi.cs` — metoda `M3DUrediISnimi` — Sava: da
        - **Mapa3DNizDlg** — `Mapa3D/Mapa3DUredjivacDijalozi.cs` — metoda `M3DNizPolja` — Sava: da
        - **Mapa3DPozicijeDlg** — `Mapa3D/Mapa3DUredjivacDijalozi.cs` — metoda `M3DPozicije` — Sava: da
    - **Mapa3DPoljeDlg** — `Mapa3D/Mapa3DPoljeVeza.cs` — metoda `frmSkladista_Load` — Sava: da
  - **frmSkladisteObjekat** — `TrackModal/Sifarnici/frmSkladisteObjekat.cs` — „Objekti“ — Sava: da
  - **frmTipKontejnera** — `TrackModal/Sifarnici/frmTipKontejnera.cs` — „Tipovi kontejnera“ — Sava: **NE**
  - **frmValute** — `Izvoz/frmValute.cs` — metoda `DodajSifarnike` — Sava: **NE**
  - **frmZone** — `TrackModal/Sifarnici/frmZone.cs` — „Zone“ — Sava: da
  - **SkladisteGrupa** — `TrackModal/Sifarnici/SkladisteGrupa.cs` — „Lokacije“ — Sava: da

### HR modul

- **frmHRMeni** — `HR/frmHRMeni.cs` — Sava: da
  - **frmHREvidencijaRada** — `HR/frmHREvidencijaRada.cs` — pri otvaranju forme — Sava: da
    - **frmHRDan** — `HR/frmHRDan.cs` — metoda `OtvoriDan` — Sava: da
    - **frmHRGrupniUnos** — `HR/frmHRGrupniUnos.cs` — metoda `GrupniUnos` — Sava: da
  - **frmHRGOPravo** — `HR/frmHRGOPravo.cs` — pri otvaranju forme — Sava: da
    - **frmHRStavka** — `HR/frmHRStavka.cs` — metoda `Generisi` — Sava: da
  - **frmHRGOZahtevi** — `HR/frmHRGOZahtevi.cs` — pri otvaranju forme — Sava: da
  - **frmHRKontrolnaTabla** — `HR/frmHRKontrolnaTabla.cs` — kartica „Kontrolna tabla rokova“ — Sava: da
  - **frmHRLog** — `HR/frmHRLog.cs` — kartica „HR log“ — Sava: da
  - **frmHRSifarnici** — `HR/frmHRSifarnici.cs` — kartica „Pravila odobravanja“ — Sava: da
  - **frmHRZahteviLista** — `HR/frmHRZahteviLista.cs` — kartica „Zahtevi za nabavku“ — Sava: da
    - **frmHRZahtev** — `HR/frmHRZahtev.cs` — pri otvaranju forme — Sava: da
  - **frmHRZaposleniLista** — `HR/frmHRZaposleniLista.cs` — kartica „Zaposleni“ — Sava: da
    - **frmHRZaposleni** — `HR/frmHRZaposleni.cs` — pri otvaranju forme — Sava: da
      - **frmHRRevers** — `HR/frmHRRevers.cs` — metoda `PodesiDodatneKomande` — Sava: da

### Administracija

- **Administracija1** — `Administracija/Administracija1.cs` — Sava: **NE**
  - **AdministracijaPravoPristupa** — `MainLeget/AdministracijaPravoPristupa.cs` — „Prava“ — Sava: **NE**
  - **frmKorisnici** — `Administracija/frmKorisnici.cs` — „Korisnici“ — Sava: da
    - **frmERPKorisnici** — `Administracija/frmERPKorisnici.cs` — metoda `ERPKorisnici` — Sava: da
    - **frmHRStavka** — `HR/frmHRStavka.cs` — metoda `Dijalog` — Sava: da
  - **frmPodesavanja** — `Administracija/frmPodesavanja.cs` — „Podešavanja“ — Sava: da

### Drumski transport

- **Drumski1** — `MainLeget/Drumski/Drumski1.cs` — Sava: **NE**
  - **Cerade** — `MainLeget/Drumski/Cerade.cs` — „Cerada“ — Sava: **NE**
    - **frmAutomobiliDrumski** — `Drumski/frmAutomobiliDrumski.cs` — „UNOS PREVOZNIK/KAMIONER“ — Sava: **NE**
      - **frmAutomobilEdit** — `Drumski/frmAutomobilEdit.cs` — „Novi“ — Sava: **NE**
    - **frmPodesavanjeRaspolozivosti** — `Drumski/frmPodesavanjeRaspolozivosti.cs` — „PROVERA \r\nRASPOLOŽIVOSTI VOZILA“ — Sava: **NE**
    - **frmStatus** — `Drumski/frmStatus.cs` — „STATUSI VOZILA“ — Sava: **NE**
      - **frmPregledFajlova** — `Drumski/frmPregledFajlova.cs` — `dataGridView3` (CellClick) — Sava: **NE**
    - **NalogZaDrumski** — `MainLeget/Drumski/NalogZaDrumski.cs` — „NALOG ZA DRUMSKI TRANSPORT“ — Sava: **NE**
      - **frmDrumski1** — `Drumski/frmDrumski1.cs` — „Kreiraj novi“ — Sava: **NE**
        - **frmPartnerji** — `Sifarnici/frmPartnerji.cs` — „Nova špedicija“ — Sava: **NE**
          - **frmKontaktOsobe** — `Dokumenta/frmKontaktOsobe.cs` — „Kontakt osobe“ — Sava: **NE**
          - **frmPartnerjiFirme** — `Sifarnici/frmPartnerjiFirme.cs` — „Firme“ — Sava: **NE**
      - **frmPregledNalogaDrumski** — `Drumski/frmPregledNalogaDrumski.cs` — „TRANSPORTNI NALOZI IZVOZ“ — Sava: **NE**
        - **frmDrumski** — `Drumski/frmDrumski.cs` — „Otvori“ — Sava: **NE**
        - **frmFormaZaVozace** — `DrumskiApp/frmFormaZaVozace.cs` — „Vozac“ — Sava: **NE**
    - **PakovanjeKamionaCerade** — `Drumski/PakovanjeKamionaCerade.cs` — „FORMIRANJE\r\nTRANSPORTNOG NALOGA“ — Sava: **NE**
      - **frmListaProtokola** — `Drumski/frmListaProtokola.cs` — „PROTOKOL“ — Sava: **NE**
        - **frmProtokolTransportnogNaloga** — `Drumski/frmProtokolTransportnogNaloga.cs` — `subOstali` (Click) — Sava: **NE**
      - **frmPregledPorukeVozacu** — `Drumski/frmPregledPorukeVozacu.cs` — `dataGridView3` (CellClick) — Sava: **NE**
  - **frmNalogZaFakturisanje** — `Drumski/frmNalogZaFakturisanje.cs` — „NALOG ZA FAKTURISANJE“ — Sava: **NE**
    - **frmBrojFaktureModal** — `Drumski/frmBrojFaktureModal.cs` — „Objedinjena dokumenta po izlaznoj fakturi“ — Sava: **NE**
  - **frmObradaUlaznihFaktura** — `Drumski/frmObradaUlaznihFaktura.cs` — „Kontrola i obračun transporta“ — Sava: **NE**
  - **frmTerminalPrivremeni** — `RNI/frmTerminalPrivremeni.cs` — metoda `DodajTerminalTemp` — Sava: **NE**
    - **frmTerminalPrivremeniArhiva** — `RNI/frmTerminalPrivremeniArhiva.cs` — „Arhivirani podaci“ — Sava: **NE**
    - **frmTerminalPrivremeniDokumenta** — `RNI/frmTerminalPrivremeniDokumenta.cs` — „Zakači dokumenta“ — Sava: **NE**
    - **frmTerminalPrivremeniExcel** — `RNI/frmTerminalPrivremeniExcel.cs` — „Uvoz Excel“ — Sava: **NE**
    - **frmTerminalPrivremeniLog** — `RNI/frmTerminalPrivremeniLog.cs` — „Pregled log“ — Sava: **NE**
    - **frmTerminalPrivremeniOpstiIzvoz** — `RNI/frmTerminalPrivremeniOpstiIzvoz.cs` — metoda `OpstiIzvoz` — Sava: **NE**
    - **frmTerminalPrivremeniPromeni** — `RNI/frmTerminalPrivremeniPromeni.cs` — „Grupna promena“ — Sava: **NE**
    - **frmTerminalPrivremeniSlike** — `RNI/frmTerminalPrivremeniSlike.cs` — „Zakači slike“ — Sava: **NE**
  - **Platforma** — `MainLeget/Drumski/Platforma.cs` — „Platforme“ — Sava: **NE**
    - **PakovanjeKamiona1** — `Drumski/PakovanjeKamiona1.cs` — „FORMIRANJE\r\nTRANSPORTNOG NALOGA“ — Sava: **NE**
  - **VanGabaritni** — `MainLeget/Drumski/VanGabaritni.cs` — „Van Gabaritni“ — Sava: **NE**

### Železnički transport

- **Zeleznicki1** — `MainLeget/Zeleznicki/Zeleznicki1.cs` — Sava: da
  - **ZeleznickiAnalize** — `MainLeget/Zeleznicki/Zeleznicki1.cs` — kartica „Analize“ — Sava: da
    - **frmZelDashboard** — `Zeleznicki/Forme/frmZelDashboard.cs` — kartica „Dashboard“ — Sava: da
    - **frmZelPregled** — `Zeleznicki/Forme/frmZelPregled.cs` — kartica „Pregled zeleznickog saobracaja“ — Sava: da
    - **frmZelPrijaveAnaliza** — `Zeleznicki/Forme/frmZelPrijaveAnaliza.cs` — kartica „Analiza prijava masinovodja“ — Sava: da
    - **frmZelSmeneAnaliza** — `Zeleznicki/Forme/frmZelSmeneAnaliza.cs` — kartica „Analiza prijava terenaca“ — Sava: da
  - **ZeleznickiDokumenta** — `MainLeget/Zeleznicki/Zeleznicki1.cs` — kartica „Dokumenta“ — Sava: da
    - **frmZelMreza** — `Zeleznicki/Forme/frmZelMreza.cs` — kartica „Mreza i stanice“ — Sava: da
    - **frmZelNalozi** — `Zeleznicki/Forme/frmZelNalozi.cs` — kartica „Nalozi za prevoz“ — Sava: da
      - **ZelNalogDijalog** — `Zeleznicki/Forme/frmZelNalozi.cs` — metoda `UrediLokomotivu` — Sava: da
    - **frmZelPrijave** — `Zeleznicki/Forme/frmZelPrijave.cs` — kartica „Prijava masinovodje“ — Sava: da
    - **frmZelRegistar** — `Zeleznicki/Forme/frmZelRegistar.cs` — kartica „Registar pruga“ — Sava: da
      - **frmZelRegistarUvoz** — `Zeleznicki/Forme/frmZelRegistarUvoz.cs` — metoda `Uvoz` — Sava: da
    - **frmZelSmene** — `Zeleznicki/Forme/frmZelSmene.cs` — kartica „Prijave terenaca“ — Sava: da
    - **frmZelTelegrami** — `Zeleznicki/Forme/frmZelTelegrami.cs` — kartica „Telegrami“ — Sava: da
    - **frmZelTeretnice** — `Zeleznicki/Forme/frmZelTeretnice.cs` — kartica „Teretnice“ — Sava: da
    - **frmZelTrain** — `Zeleznicki/Forme/frmZelTrain.cs` — kartica „Train“ — Sava: da
    - **frmZelTrainList** — `Zeleznicki/Forme/frmZelTrainList.cs` — kartica „TrainList“ — Sava: da
    - **frmZelTrase** — `Zeleznicki/Forme/frmZelTrase.cs` — kartica „Trase“ — Sava: da
      - **frmSERStavka** — `Servis/frmSERStavka.cs` — metoda `PotvrdiUvoz` — Sava: da
  - **ZeleznickiSifarnici** — `MainLeget/Zeleznicki/Zeleznicki1.cs` — kartica „Sifarnici“ — Sava: da
    - **frmNHM** — `Sifarnici/frmNHM.cs` — kartica „NHM“ — Sava: **NE**
    - **ZelSifarnikForma** — `Zeleznicki/Forme/ZelSifarnikForma.cs` — kartica „Statusi vozova“ — Sava: da

### Operacije skladišta

- **SkladistaMain** — `Skladista main/SkladistaMain.cs` — Sava: da
  - **CarinskoSkladiste** — `Skladista main/CarinskoSkladiste.cs` — „Carinsko skladište“ — Sava: da
    - **CarinskoSkladistePregled** — `Skladista main/CarinskoSkladistePregled.cs` — „Prijem robe“ — Sava: da
      - **frmIzvestajCarinskoObelezje** — `Skladista/frmIzvestajCarinskoObelezje.cs` — „Štampaj“ — Sava: –
      - **frmSeniranjeDokumenata** — `Drumski/frmSeniranjeDokumenata.cs` — „Skeniraj“ — Sava: da
      - **Prijemnica** — `Skladista main/Dokumenta/Prijemnica.cs` — „Prijemnica“ — Sava: da
        - **TerminalMapFRM** — `TerminalMap/TerminalMapFRM.cs` — „Mapa pozicija“ — Sava: da
          - **frmDodatneUsluge** — `Uvoz/frmDodatneUsluge.cs` — „Dodatne usluge“ — Sava: da
            - **frmIzvozDokumenta** — `Izvoz/frmIzvozDokumenta.cs` — „Dodeli slike“ — Sava: da
            - **UvozDokumenta** — `Uvoz/UvozDokumenta.cs` — „Dodeli slike“ — Sava: da
          - **Mapa3DElementDlg** — `Mapa3D/Mapa3DUredjivacDijalozi.cs` — metoda `M3DUrediISnimi` — Sava: da
          - **Mapa3DNizDlg** — `Mapa3D/Mapa3DUredjivacDijalozi.cs` — metoda `M3DNizPolja` — Sava: da
          - **Mapa3DPozicijeDlg** — `Mapa3D/Mapa3DUredjivacDijalozi.cs` — metoda `M3DPozicije` — Sava: da
      - **ViljuskaristiPregled** — `Skladista main/ViljuskaristiPregled.cs` — „Radni nalozi“ — Sava: da
    - **frmCarinskaKnjiga** — `Skladista main/frmCarinskaKnjiga.cs` — „Magacinska knjiga“ — Sava: da
    - **frmSkladistenjeC7** — `Skladista main/frmSkladistenjeC7.cs` — metoda `InitNerazduzeniC7` — Sava: da
    - **MagacinskaKnjigaCarinska** — `Skladista main/MagacinskaKnjigaCarinska.cs` — metoda `InitCarinskaKnjiga` — Sava: da
    - **Mapa3DFRM** — `Mapa3D/Mapa3DFRM.cs` — metoda `Init3DMapa` — Sava: da
      - **frmDefinisiPoziciju** — `Tehnologija/frmDefinisiPoziciju.cs` — metoda `OtvoriPoziciju` — Sava: da
      - **frmKontejnerTekuce** — `Uvoz/frmKontejnerTekuce.cs` — metoda `OtvoriKontejnerTekuce` — Sava: da
      - **frmRN12InterniPrenos** — `TerminalMap/frmRN12InterniPrenos.cs` — metoda `OtvoriInterniPrenos` — Sava: da
      - **Mapa3DIzborPoljaDlg** — `Mapa3D/Mapa3DFRM.cs` — metoda `IzaberiPoljeObjekta` — Sava: da
      - **Mapa3DPoveziDlg** — `Mapa3D/Mapa3DDijalozi.cs` — metoda `PoveziPolje` — Sava: da
      - **Mapa3DTabelaDlg** — `Mapa3D/Mapa3DDijalozi.cs` — metoda `PoljaBezElementa` — Sava: da
    - **PregledLagera** — `Skladista main/Dokumenta/PregledLagera.cs` — „Pregled lagera robe“ — Sava: da
  - **KomercijalnoSkladiste** — `Skladista main/KomercijalnoSkladiste.cs` — „Komercijalno skladište“ — Sava: da
    - **KomercijalnoSkladistePregled** — `Skladista main/KomercijalnoSkladistePregled.cs` — „Prijem robe“ — Sava: da
  - **NalogZaKomercijalni** — `Skladista main/NalogZaKomercijalni.cs` — kartica „Radni nalozi“ — Sava: da
    - **PregledKomercijalnihNaloga** — `Skladista main/PregledKomercijalnihNaloga.cs` — „SKLADIŠNI NALOZI UVOZ“ — Sava: da
      - **frmNalogPrijem** — `Skladista main/frmNalogPrijem.cs` — „Otvori“ — Sava: da
        - **frmMestoIsporuke** — `Skladista main/frmMestoIsporuke.cs` — „Mesto Istovara“ — Sava: da
        - **frmTipPalete** — `TrackModal/Sifarnici/frmTipPalete.cs` — „?“ — Sava: da
        - **frmVlasnikRobeNovi** — `Skladista main/frmVlasnikRobeNovi.cs` — metoda `UnesiNovogVlasnika` — Sava: da
        - **frmVozac** — `Skladista main/frmVozac.cs` — „Vozač“ — Sava: da
        - **MagacinskiPredmetRokDlg** — `Skladista main/frmNalogPrijem.cs` — metoda `OtvoriRokZatvaranje` — Sava: da
      - **frmScenarioSCI** — `RNI/frmScenarioSCI.cs` — „Pregledaj podatke“ — Sava: da
      - **Otprema** — `Skladista main/Dokumenta/Otprema.cs` — „Otvori“ — Sava: da
        - **OtpremaLager** — `Skladista main/OtpremaLager.cs` — „IZABERI SA LAGERA“ — Sava: da
        - **Otpremnica** — `Skladista main/Dokumenta/Otpremnica.cs` — „IDI NA OTPREMNICU“ — Sava: da
          - **frmRazduzenje** — `Skladista main/Dokumenta/frmRazduzenje.cs` — metoda `OtvoriRazduzenje` — Sava: da
    - **TipSkladista** — `Skladista main/TipSkladista.cs` — „Kreiraj novi“ — Sava: da
      - **RadniNaloziSkladista** — `Skladista main/RadniNaloziSkladista.cs` — „Carinsko skladište“ — Sava: da
        - **InterniPoslovi** — `Skladista main/Dokumenta/InterniPoslovi.cs` — „Interni poslovi“ — Sava: da
        - **InterniPrenos** — `Skladista main/Dokumenta/InterniPrenos.cs` — „Interni prenos“ — Sava: da
        - **Pretovar** — `Skladista main/Dokumenta/Pretovar.cs` — „Pretovar“ — Sava: da
        - **VanredniPoslovi** — `Skladista main/Dokumenta/VanredniPoslovi.cs` — „Vanredni poslovi“ — Sava: da

### Operacije pretovari

- **PretovariMain** — `MainLeget/Pretovari/PretovariMain.cs` — Sava: **NE**
  - **frmPretovariSkladista** — `MainLeget/Pretovari/frmPretovariSkladista.cs` — „Skladišta“ — Sava: **NE**
  - **PretovariPrijem** — `MainLeget/Pretovari/PretovariPrijem.cs` — „Pretovar“ — Sava: **NE**
    - **frmPretovarPrijem** — `MainLeget/Pretovari/frmPretovarPrijem.cs` — „Prijem“ — Sava: **NE**
      - **frmPrijemKontejneraKamionLegetUvoz** — `Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs` — „Radni nalog kalmar“ — Sava: delimično
        - **frmDokumentaPrijemKontejneraKamion** — `Dokumenta/frmDokumentaPrijemKontejneraKamion.cs` — „Dokumenta prijema“ — Sava: **NE**
        - **frmKontejneriNaPrijemnici** — `Dokumenta/frmKontejneriNaPrijemnici.cs` — „?“ — Sava: **NE**
      - **Otpremnica** — `RadniNalozi/Otpremnica.cs` — „Radni nalog pretovar“ — Sava: **NE**
        - **OtpremnicaPregled** — `RadniNalozi/OtpremnicaPregled.cs` — „Otpremnice pregled“ — Sava: **NE**
      - **Prijemnica** — `RadniNalozi/Prijemnica.cs` — „Radni nalog pretovar“ — Sava: **NE**
        - **PrijemnicaPregled** — `RadniNalozi/PrijemnicaPregled.cs` — „PRETOVAR PREGLED“ — Sava: **NE**
        - **ZapisnikOOstecenjuRobe** — `Uvoz/ZapisnikOOstecenjuRobe.cs` — „Zapisnik o oštećenju“ — Sava: **NE**
      - **RN12MedjuskladisniKontejnera** — `RadniNalozi/RN12MedjuskladisniKontejnera.cs` — „Radni nalog kalmar“ — Sava: **NE**
        - **frmDodelaSkladista** — `RadniNalozi/frmDodelaSkladista.cs` — „Dodela polja“ — Sava: **NE**
          - **frmPregledSkladistaNovi** — `RadniNalozi/frmPregledSkladistaNovi.cs` — „MAPA SKLADISTA“ — Sava: **NE**
        - **frmKontejnerTekuce** — `Uvoz/frmKontejnerTekuce.cs` — „KONTEJNER NA SKLADISTU“ — Sava: da

### Prijem i otprema vozova

- **PrijemIOtpremaVozova1** — `MainLeget/Prijemiotpremavozova/PrijemIOtpremaVozova1.cs` — Sava: **NE**
  - **frmVozOtprema** — `MainLeget/Prijemiotpremavozova/frmVozOtprema.cs` — „Otprema“ — Sava: **NE**
  - **frmVozPrijem** — `MainLeget/Prijemiotpremavozova/frmVozPrijem.cs` — „Prijem“ — Sava: **NE**

### Prijem i otprema kamiona

- **frmPrijemIOtpremaKamiona1** — `MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaKamiona1.cs` — Sava: **NE**
  - **frmPrijemIOtpremaCerada** — `MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaCerada.cs` — „CERADA“ — Sava: **NE**
    - **frmCerada** — `MainLeget/PrijemIOtpremaKamiona/frmCerada.cs` — „Prijem“ — Sava: **NE**
    - **frmCeradaOtprema** — `MainLeget/PrijemIOtpremaKamiona/frmCeradaOtprema.cs` — „Otprema“ — Sava: **NE**
  - **frmPrijemIOtpremaPlatforma** — `MainLeget/PrijemIOtpremaKamiona/frmPrijemIOtpremaPlatforma.cs` — „PLATFORMA“ — Sava: **NE**
    - **frmPlatforma** — `MainLeget/PrijemIOtpremaKamiona/frmPlatforma.cs` — „Prijem“ — Sava: **NE**
      - **frmKapijaPlatforma** — `MainLeget/PrijemIOtpremaKamiona/frmKapijaPlatforma.cs` — „Potvrdi kapiju“ — Sava: da
        - **frmIzmenaVozila** — `MainLeget/PrijemIOtpremaKamiona/frmIzmenaVozila.cs` — metoda `DodajIzmenu` — Sava: da
      - **frmPregledacPlatforma** — `MainLeget/PrijemIOtpremaKamiona/frmPregledacPlatforma.cs` — „Potvrdi pregled“ — Sava: da
      - **frmPrijemKamionaDetalji** — `MainLeget/PrijemIOtpremaKamiona/frmPrijemKamionaDetalji.cs` — „Detalji“ — Sava: **NE**
      - **frmSkeniranjeKontejnera** — `MainLeget/PrijemIOtpremaKamiona/frmSkeniranjeKontejnera.cs` — „Skeniraj dokumenta“ — Sava: da
      - **frmVagaPlatforma** — `MainLeget/PrijemIOtpremaKamiona/frmVagaPlatforma.cs` — „Radni nalog Vaga“ — Sava: da
        - **IzvestajVaganja** — `Izvoz/IzvestajVaganja.cs` — metoda `Stampaj` — Sava: **NE**
    - **frmPlatformaOtprema** — `MainLeget/PrijemIOtpremaKamiona/frmPlatformaOtprema.cs` — „Otprema“ — Sava: **NE**
    - **VaganjePregled** — `Izvoz/VaganjePregled.cs` — „Vaga“ — Sava: **NE**
      - **Vaganje** — `Izvoz/Vaganje.cs` — metoda `OtvoriVaganje` — Sava: **NE**
  - **Pregledac** — `MainLeget/PrijemIOtpremaKamiona/Pregledac.cs` — „PREGLEDAČ“ — Sava: **NE**
    - **frmCIR** — `Dokumenta/frmCIR.cs` — „Izradi CIR“ — Sava: delimično
      - **frmDodelaSkladista** — `RadniNalozi/frmDodelaSkladista.cs` — „ODREDI PRIVREMENU POZICIJU“ — Sava: **NE**
        - **frmPregledSkladistaNovi** — `RadniNalozi/frmPregledSkladistaNovi.cs` — „MAPA SKLADISTA“ — Sava: **NE**
    - **frmDodatneUsluge** — `Uvoz/frmDodatneUsluge.cs` — „Dodatne usluge“ — Sava: da
      - **frmIzvozDokumenta** — `Izvoz/frmIzvozDokumenta.cs` — „Dodeli slike“ — Sava: da
      - **UvozDokumenta** — `Uvoz/UvozDokumenta.cs` — „Dodeli slike“ — Sava: da
    - **frmNepravilnostPregledac** — `MainLeget/PrijemIOtpremaKamiona/frmNepravilnostPregledac.cs` — „Evidencija nepravilnosti“ — Sava: da
    - **frmPregledacSlike** — `MainLeget/PrijemIOtpremaKamiona/frmPregledacSlike.cs` — „Fotografije“ — Sava: **NE**
    - **frmSERStavka** — `Servis/frmSERStavka.cs` — „Izradi CIR“ — Sava: da
    - **frmTaraKontejnera** — `MainLeget/PrijemIOtpremaKamiona/frmTaraKontejnera.cs` — „Tara kontejnera“ — Sava: **NE**

### Održavanje

- **frmSERMeni** — `Servis/frmSERMeni.cs` — Sava: da
  - **frmSERKorekcije** — `Servis/frmSERKorekcije.cs` — kartica „Korekcije zaliha“ — Sava: da
  - **frmSERNabavka** — `Servis/frmSERNabavka.cs` — kartica „Potrebe za nabavkom“ — Sava: da
    - **frmSERNarudzbenica** — `Servis/frmSERNarudzbenica.cs` — metoda `Otvori` — Sava: da
  - **frmSERNalozi** — `Servis/frmSERNalozi.cs` — kartica „Radni nalozi“ — Sava: da
    - **frmSERNalog** — `Servis/frmSERNalog.cs` — pri otvaranju forme — Sava: da
  - **frmSERObavestenja** — `Servis/frmSERObavestenja.cs` — kartica „Obaveštenja“ — Sava: da
  - **frmSERPopis** — `Servis/frmSERPopis.cs` — kartica „Popis zaliha“ — Sava: da
  - **frmSERPromet** — `Servis/frmSERPromet.cs` — kartica „Izdatnice i prijemi“ — Sava: da
    - **frmSERPrijem** — `Servis/frmSERPrijem.cs` — metoda `NoviPrijem` — Sava: da
  - **frmSERSifarnici** — `Servis/frmSERSifarnici.cs` — kartica „Sredstva i plan održavanja“ — Sava: da
  - **frmSERZalihe** — `Servis/frmSERZalihe.cs` — kartica „Zalihe i šifarnik“ — Sava: da
    - **frmSERDeo** — `Servis/frmSERDeo.cs` — pri otvaranju forme — Sava: da
    - **frmSERStavka** — `Servis/frmSERStavka.cs` — metoda `PocetnoStanje` — Sava: da

### Kapija

- **frmKapija1** — `MainLeget/Kapija/frmKapija1.cs` — Sava: **NE**
  - **frmKamionDetalji** — `Kapija/frmKamionDetalji.cs` — „Novi dolazak“ — Sava: **NE**
  - **frmKapijaOtvoreniNalozi** — `Kapija/frmKapijaOtvoreniNalozi.cs` — „Lista naloga u NAJAVI“ — Sava: **NE**
    - **frmOtpremaKontejneraKamionomIzKontejnera** — `Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs` — metoda `FormirajRadniNalog` — Sava: **NE**
      - **frmOtpremaKontejnera** — `Dokumenta/frmOtpremaKontejnera.cs` — „Otvori“ — Sava: **NE**
        - **frmDodatniList** — `Izvestaji/frmDodatniList.cs` — „Štampa dodatni list“ — Sava: **NE**
        - **frmManipulacije** — `Dokumenta/frmManipulacije.cs` — „Raspored usluga“ — Sava: **NE**
        - **frmNalogZaPrevoz** — `Dokumenta/frmNalogZaPrevoz.cs` — „Nalog Za Prevoz“ — Sava: **NE**
          - **frmKontaktOsobe** — `Dokumenta/frmKontaktOsobe.cs` — „?“ — Sava: **NE**
        - **frmPregledNarucenihManipulacija** — `Dokumenta/frmPregledNarucenihManipulacija.cs` — „Usluge pregled“ — Sava: **NE**
        - **frmTovarniList** — `Testiranje/frmTovarniList.cs` — „Tovarni list“ — Sava: **NE**
      - **frmOtpremaKontejneraIzvozKamion** — `Dokumenta/frmOtpremaKontejneraIzvozKamion.cs` — „Otvori“ — Sava: delimično
        - **frmDokumentaOtpremaKontejnera** — `Dokumenta/frmDokumentaOtpremaKontejnera.cs` — „Dokumenta otpreme“ — Sava: **NE**
      - **frmOtpremaKontejneraUvozKamion** — `Dokumenta/frmOtpremaKontejneraUvozKamion.cs` — „Otvori“ — Sava: delimično
        - **frmCIR** — `Dokumenta/frmCIR.cs` — „CIR“ — Sava: delimično
        - **frmLagerOperater** — `Promet/frmLagerOperater.cs` — „MAPA SKLADIŠTA“ — Sava: **NE**
      - **RN6OtpremaPlatforme** — `RadniNalozi/RN6OtpremaPlatforme.cs` — `button21` (Click) — Sava: **NE**
      - **RN7OtpremaPlatforme2** — `RadniNalozi/RN7OtpremaPlatforme2.cs` — metoda `PrenesiRN7` — Sava: **NE**
    - **frmPrijemVozaIzPlana** — `Uvoz/frmPrijemVozaIzPlana.cs` — metoda `FormirajRadniNalog` — Sava: **NE**
      - **frmPrijemKontejneraKamionLegetIzvoz** — `Dokumenta/frmPrijemKontejneraKamionLegetIzvoz.cs` — „OTVORI - GATE IN KAMION IZVOZ“ — Sava: delimično
      - **frmPrijemKontejneraKamionLegetUvoz** — `Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs` — „OTVORI - GATE IN KAMION UVOZ“ — Sava: delimično
        - **frmDokumentaPrijemKontejneraKamion** — `Dokumenta/frmDokumentaPrijemKontejneraKamion.cs` — „Dokumenta prijema“ — Sava: **NE**
      - **frmPrijemKontejneraLegetVozUvoz** — `Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs` — „OTVORI - GATE IN VOZ“ — Sava: delimično
        - **frmDodelaSkladista** — `RadniNalozi/frmDodelaSkladista.cs` — „Odredi pozicije“ — Sava: **NE**
          - **frmPregledSkladistaNovi** — `RadniNalozi/frmPregledSkladistaNovi.cs` — „MAPA SKLADISTA“ — Sava: **NE**
        - **frmDokumentaPrijemKontejneraVoz** — `Dokumenta/frmDokumentaPrijemKontejneraVoz.cs` — „Dokumenta prijema“ — Sava: **NE**
        - **frmKontejneriNaPrijemnici** — `Dokumenta/frmKontejneriNaPrijemnici.cs` — „?“ — Sava: **NE**
        - **frmKontejnerTekuce** — `Uvoz/frmKontejnerTekuce.cs` — „Tekuce stanje“ — Sava: da
        - **frmPovezivanjeKontejneraIVagona** — `Dokumenta/frmPovezivanjeKontejneraIVagona.cs` — „Povezivanje vagona“ — Sava: **NE**
      - **RN1PrijemVoza** — `RadniNalozi/RN1PrijemVoza.cs` — metoda `PrenesiStavkeIRN` — Sava: delimično
      - **RN4PrijemPlatforme** — `RadniNalozi/RN4PrijemPlatforme.cs` — metoda `PrenesiStavkeIRN` — Sava: **NE**
      - **RN5PrijemPlatforme2** — `RadniNalozi/RN5PrijemPlatforme2.cs` — metoda `PrenesiStavkeIRN` — Sava: delimično
  - **frmPregledKamiona** — `Kapija/frmPregledKamiona.cs` — „Lista SVIH naloga“ — Sava: **NE**

### Dugme „!!!“ (samo korisnik test)

- **AdministracijaPravoPristupa** — `MainLeget/AdministracijaPravoPristupa.cs` — Sava: **NE**

### Depo

- **DepoMain** — `MainLeget/Depocnt/DepoMain.cs` — Sava: **NE**

### Intermodalni terminal

- **Intermodalni1** — `MainLeget/Intermodalni/Intermodalni1.cs` — Sava: **NE**
  - **frmTerminalPrivremeni** — `RNI/frmTerminalPrivremeni.cs` — „Terminal temp“ — Sava: **NE**
    - **frmTerminalPrivremeniArhiva** — `RNI/frmTerminalPrivremeniArhiva.cs` — „Arhivirani podaci“ — Sava: **NE**
    - **frmTerminalPrivremeniDokumenta** — `RNI/frmTerminalPrivremeniDokumenta.cs` — „Zakači dokumenta“ — Sava: **NE**
    - **frmTerminalPrivremeniExcel** — `RNI/frmTerminalPrivremeniExcel.cs` — „Uvoz Excel“ — Sava: **NE**
    - **frmTerminalPrivremeniLog** — `RNI/frmTerminalPrivremeniLog.cs` — „Pregled log“ — Sava: **NE**
    - **frmTerminalPrivremeniOpstiIzvoz** — `RNI/frmTerminalPrivremeniOpstiIzvoz.cs` — metoda `OpstiIzvoz` — Sava: **NE**
    - **frmTerminalPrivremeniPromeni** — `RNI/frmTerminalPrivremeniPromeni.cs` — „Grupna promena“ — Sava: **NE**
    - **frmTerminalPrivremeniSlike** — `RNI/frmTerminalPrivremeniSlike.cs` — „Zakači slike“ — Sava: **NE**
  - **IntermodalniKomN** — `MainLeget/Intermodalni/IntermodalniKomN.cs` — „Komercijalni nalozi“ — Sava: **NE**
    - **frmRadniNalogInterniPregled** — `Uvoz/frmRadniNalogInterniPregled.cs` — „Lista svih naloga“ — Sava: **NE**
      - **frmFormiranjePlanaIzvoz** — `Izvoz/frmFormiranjePlanaIzvoz.cs` — „Dodaj izvoznom vozu iz uvoza“ — Sava: **NE**
        - **frmIzvozKonacna** — `Izvoz/frmIzvozKonacna.cs` — „Otvori plan“ — Sava: **NE**
          - **frmIzvozDokumenta** — `Izvoz/frmIzvozDokumenta.cs` — „Dokumentacija“ — Sava: da
          - **frmIzvozKonacnaTable** — `Izvoz/frmIzvozKonacnaTable.cs` — „Tabela“ — Sava: **NE**
          - **frmIzvozPregledKontejneraDrumskeUsluge** — `Izvoz/frmIzvozPregledKontejneraDrumskeUsluge.cs` — „Drumske usluge“ — Sava: **NE**
          - **frmIzvozUnosManipulacije** — `Izvoz/frmIzvozUnosManipulacije.cs` — „Usluge“ — Sava: delimično
            - **frmIzvozKopiranjeUslugaKontejnera1** — `Izvoz/frmIzvozKopiranjeUslugaKontejnera1.cs` — „Kopiraj usluge“ — Sava: **NE**
          - **frmKontaktOsobe** — `Dokumenta/frmKontaktOsobe.cs` — `button16` (Click) — Sava: **NE**
          - **frmKontaktOsobeMU** — `Izvoz/frmKontaktOsobeMU.cs` — `button22` (Click) — Sava: **NE**
      - **frmOtpremaKontejneraKamionomIzKontejnera** — `Izvoz/frmOtpremaKontejneraKamionomIzKontejnera.cs` — „Potvrdi“ — Sava: **NE**
        - **frmOtpremaKontejnera** — `Dokumenta/frmOtpremaKontejnera.cs` — „Otvori“ — Sava: **NE**
          - **frmDodatniList** — `Izvestaji/frmDodatniList.cs` — „Štampa dodatni list“ — Sava: **NE**
          - **frmManipulacije** — `Dokumenta/frmManipulacije.cs` — „Raspored usluga“ — Sava: **NE**
          - **frmNalogZaPrevoz** — `Dokumenta/frmNalogZaPrevoz.cs` — „Nalog Za Prevoz“ — Sava: **NE**
          - **frmPregledNarucenihManipulacija** — `Dokumenta/frmPregledNarucenihManipulacija.cs` — „Usluge pregled“ — Sava: **NE**
          - **frmTovarniList** — `Testiranje/frmTovarniList.cs` — „Tovarni list“ — Sava: **NE**
        - **frmOtpremaKontejneraIzvozKamion** — `Dokumenta/frmOtpremaKontejneraIzvozKamion.cs` — „Otvori“ — Sava: delimično
          - **frmDokumentaOtpremaKontejnera** — `Dokumenta/frmDokumentaOtpremaKontejnera.cs` — „Dokumenta otpreme“ — Sava: **NE**
        - **frmOtpremaKontejneraUvozKamion** — `Dokumenta/frmOtpremaKontejneraUvozKamion.cs` — „Otvori“ — Sava: delimično
          - **frmCIR** — `Dokumenta/frmCIR.cs` — „CIR“ — Sava: delimično
          - **frmLagerOperater** — `Promet/frmLagerOperater.cs` — „MAPA SKLADIŠTA“ — Sava: **NE**
      - **frmOtpremaVozaIzPlana** — `Izvoz/frmOtpremaVozaIzPlana.cs` — „Potvrdi“ — Sava: **NE**
        - **frmOtpremaKontejneraLegetIZVOZ** — `Dokumenta/frmOtpremaKontejneraLegetIZVOZ.cs` — „Otvori“ — Sava: delimično
      - **frmPrijemKontejneraKamionLegetUvoz** — `Dokumenta/frmPrijemKontejneraKamionLegetUvoz.cs` — „Potvrdi“ — Sava: delimično
        - **frmDokumentaPrijemKontejneraKamion** — `Dokumenta/frmDokumentaPrijemKontejneraKamion.cs` — „Dokumenta prijema“ — Sava: **NE**
        - **frmKontejneriNaPrijemnici** — `Dokumenta/frmKontejneriNaPrijemnici.cs` — „?“ — Sava: **NE**
      - **frmPrijemVozaIzPlana** — `Uvoz/frmPrijemVozaIzPlana.cs` — „Potvrdi“ — Sava: **NE**
        - **frmPrijemKontejneraKamionLegetIzvoz** — `Dokumenta/frmPrijemKontejneraKamionLegetIzvoz.cs` — „OTVORI - GATE IN KAMION IZVOZ“ — Sava: delimično
        - **frmPrijemKontejneraLegetVozUvoz** — `Dokumenta/frmPrijemKontejneraLegetVozUvoz.cs` — „OTVORI - GATE IN VOZ“ — Sava: delimično
          - **frmDokumentaPrijemKontejneraVoz** — `Dokumenta/frmDokumentaPrijemKontejneraVoz.cs` — „Dokumenta prijema“ — Sava: **NE**
          - **frmPovezivanjeKontejneraIVagona** — `Dokumenta/frmPovezivanjeKontejneraIVagona.cs` — „Povezivanje vagona“ — Sava: **NE**
      - **frmScenarioSCI** — `RNI/frmScenarioSCI.cs` — „Pregledaj podatke“ — Sava: da
      - **RN12MedjuskladisniKontejnera** — `RadniNalozi/RN12MedjuskladisniKontejnera.cs` — „Potvrdi“ — Sava: **NE**
        - **frmDodelaSkladista** — `RadniNalozi/frmDodelaSkladista.cs` — „Dodela polja“ — Sava: **NE**
          - **frmPregledSkladistaNovi** — `RadniNalozi/frmPregledSkladistaNovi.cs` — „MAPA SKLADISTA“ — Sava: **NE**
        - **frmKontejnerTekuce** — `Uvoz/frmKontejnerTekuce.cs` — „KONTEJNER NA SKLADISTU“ — Sava: da
      - **RN1PrijemVoza** — `RadniNalozi/RN1PrijemVoza.cs` — „Otvori RN“ — Sava: delimično
      - **RN2OtpremaVoza** — `RadniNalozi/RN2OtpremaVoza.cs` — „Otvori RN“ — Sava: **NE**
      - **RN4PrijemPlatforme** — `RadniNalozi/RN4PrijemPlatforme.cs` — „Otvori RN“ — Sava: **NE**
      - **RN5PrijemPlatforme2** — `RadniNalozi/RN5PrijemPlatforme2.cs` — „Otvori RN“ — Sava: delimično
      - **RN6OtpremaPlatforme** — `RadniNalozi/RN6OtpremaPlatforme.cs` — „Otvori RN“ — Sava: **NE**
      - **RN7OtpremaPlatforme2** — `RadniNalozi/RN7OtpremaPlatforme2.cs` — „Otvori RN“ — Sava: **NE**
      - **ZapisnikONepravilnosti** — `Uvoz/ZapisnikONepravilnosti.cs` — „Zapisnik o nepravilnosti“ — Sava: **NE**
  - **VozniPlanovi** — `MainLeget/Intermodalni/VozniPlanovi.cs` — „Vozni planovi“ — Sava: **NE**
