using Saobracaj.Theme.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj
{
    // Katalog menija Leget+ (docs/MENI-KATALOG.md; PLAN-LEGET-PLUS-NOVI-DIZAJN.md, faza 3): moduli, grupe i stavke sa
    // putanjom kartice (kao u mainNoviKartice) i formom. Koristi ga pretraga (Ctrl K), koja traži po svim modulima koje
    // korisnik vidi, bez razlike između č/ć/š/ž/đ i c/s/z/d. Klik na modul otvara stari meni sa pločicama (odluka od
    // 25.12.2026), pa ovde promena stavke ne menja meni modula, samo pretragu.
    //
    // Pravila (ista kao u starim menijima sa pločicama):
    // - Putanja kartice je ona koju je stari meni proveravao (i kad je naziv kartice drugačiji od teksta pločice, P1/P2 u
    //   katalogu). Forma se otvara samo uz pravo na sve kartice putanje; stavka bez putanje (npr. Kapija) ne proverava ništa.
    // - Stavka bez forme („u pripremi“) ima samo drugu boju i klik ne radi ništa.
    // - Forme TerminalPriv i forme modula Drumski transport se ne menjaju; ovde se samo otvaraju, sa istim argumentima.
    // - Podmeni trećeg nivoa (Komercijalni nalozi › Kreiraj novi, Drumski › Nalog za drumski transport) otvara stari meni
    //   sa pločicama u jezičku.
    public partial class NewMain
    {
        private enum Otvaranje { Ugradjeno, Prozor, Dijalog }

        private sealed class ModulMenija
        {
            public string Naziv;
            public string Kljuc;    // tekst dugmeta modula malim slovima = LOWER(RTRIM(MainNovi.Naziv))
            public readonly List<GrupaMenija> Grupe = new List<GrupaMenija>();
        }

        private sealed class GrupaMenija
        {
            public ModulMenija Modul;
            public string Naziv;          // null = stavke sa početnog menija modula (kartica nosi naziv modula)
            public string[] Kartice;      // kartice do grupe (pločica koja je otvarala podmeni)
            public readonly List<StavkaMenija> Stavke = new List<StavkaMenija>();
        }

        private sealed class StavkaMenija
        {
            public string Id;             // oznaka iz docs/MENI-KATALOG.md
            public GrupaMenija Grupa;
            public string Naziv;
            public string NazivJezicka;
            public string[] Kartice;      // cela putanja kartice koja se proverava; prazno = bez provere
            public Func<Form> Forma;      // null = u pripremi
            public Otvaranje Nacin;
        }

        private List<ModulMenija> _katalog;

        private static string Korisnik0 => Sifarnici.frmLogovanje.user;   // korisnik kako ga prosleđuju stari meniji

        private static List<ModulMenija> NapraviKatalog()
        {
            var k = new List<ModulMenija>();
            ModulMenija m;
            GrupaMenija g;

            // 3.1 Logistika izvoza
            m = Modul(k, "Logistika izvoza");
            g = Grupa(m, "Porudžbenica", "Porudžbenica");
            Stavka(g, "LIZ.07", "Kreiraj novi", "Kreiraj novi", () => new global::Saobracaj.Izvoz.frmProdajniNalogIzvoz());
            Stavka(g, "LIZ.08", "Izmeni postojeći", "Izmeni postojeći", () => new global::Saobracaj.Izvoz.frmPregledPorudzbenica(1));
            Stavka(g, "LIZ.09", "Otkaži postojeći", "Otkaži postojeći", () => new global::Saobracaj.Izvoz.frmPregledPorudzbenica(2));
            g = Grupa(m, "Formiranje naloga za otpremu", "Formiranje naloga za otpremu");
            Stavka(g, "LIZ.10", "Kreiraj novi", "Kreiraj novi", () => new global::Saobracaj.Izvoz.frmProdajniNalogIzvozTabela(0));
            Stavka(g, "LIZ.11", "Izmeni postojeći", "Izmeni postojeći", () => new global::Saobracaj.Izvoz.frmPregledGrupaKontejneraIzvoz(1));
            Stavka(g, "LIZ.12", "Otkaži postojeći", "Otkaži postojeći", () => new global::Saobracaj.Izvoz.frmPregledGrupaKontejneraIzvoz(2));
            Nema(g, "LIZ.13", "Lista OTVORENIH naloga");
            Nema(g, "LIZ.14", "Lista REALIZOVANIH naloga");
            Stavka(g, "LIZ.15", "Lista SVIH naloga", "Lista SVIH naloga", () => new global::Saobracaj.Izvoz.frmPregledGrupaKontejneraIzvoz(3));
            g = Grupa(m, null);
            Nema(g, "LIZ.03", "Prijem i izdavanje robe");
            Nema(g, "LIZ.04", "Izvoz prazne opreme");
            Nema(g, "LIZ.05", "Formiranje praznog voza");
            Nema(g, "LIZ.06", "Nalog za fakturisanje");

            // 3.2 Drumski transport (forme se ne menjaju; kartice su iste kao u starim menijima, i kad su tuđe: P1)
            m = Modul(k, "Drumski transport");
            g = Grupa(m, null);
            Stavka(g, "DRU.04", "Kontrola i obračun transporta", "Cerada", () => new global::Saobracaj.Drumski.frmObradaUlaznihFaktura());
            Stavka(g, "DRU.05", "NALOG ZA FAKTURISANJE", "NALOG ZA FAKTURISANJE",
                () => new global::Saobracaj.Drumski.frmNalogZaFakturisanje(new List<int> { 1, 2 }, null));
            Stavka(g, "DRU.06", "Terminal temp", "Terminal temp", () => new global::Saobracaj.RNI.frmTerminalPrivremeni(true));
            g = Grupa(m, "Cerada", "Cerada");
            Stavka(g, "DRU.07", "STATUSI VOZILA", "STATUSI VOZILA", () => new global::Saobracaj.Drumski.frmStatus(new List<int> { 2 }, null));
            Stavka(g, "DRU.08", "PROVERA RASPOLOŽIVOSTI VOZILA", "PROVERA RASPOLOŽIVOSTI VOZILA",
                () => new global::Saobracaj.Drumski.frmPodesavanjeRaspolozivosti(new List<int> { 2 }, null));
            Stavka(g, "DRU.09", "FORMIRANJE TRANSPORTNOG NALOGA", "FORMIRANJE TRANSPORTNOG NALOGA",
                () => new global::Saobracaj.Drumski.PakovanjeKamionaCerade(new List<int> { 2 }, null));
            Stavka(g, "DRU.10", "UNOS PREVOZNIK/KAMIONER", "UNOS PREVOZNIK/KAMIONER",
                () => new global::Saobracaj.Dokumenta.frmAutomobiliDrumski(new List<int> { 2 }, null));
            Stavka(g, "DRU.11", "NALOG ZA DRUMSKI TRANSPORT", "NALOG ZA DRUMSKI TRANSPORT",
                () => new global::Saobracaj.MainLeget.Drumski.NalogZaDrumski(new List<int> { 2 }, null));
            Stavka(g, "DRU.12", "NALOG ZA FAKTURISANJE", "UNOS PREVOZNIK/KAMIONER",
                () => new global::Saobracaj.Drumski.frmNalogZaFakturisanje(new List<int> { 2 }, null));
            g = Grupa(m, "Platforme", "Cerada");
            Stavka(g, "DRU.13", "STATUSI VOZILA", "STATUSI VOZILA", () => new global::Saobracaj.Drumski.frmStatus(new List<int> { 1 }, null));
            Stavka(g, "DRU.14", "PROVERA RASPOLOŽIVOSTI VOZILA", "PROVERA RASPOLOŽIVOSTI VOZILA",
                () => new global::Saobracaj.Drumski.frmPodesavanjeRaspolozivosti(new List<int> { 1 }, null));
            Stavka(g, "DRU.15", "FORMIRANJE TRANSPORTNOG NALOGA", "FORMIRANJE TRANSPORTNOG NALOGA",
                () => new global::Saobracaj.Drumski.PakovanjeKamiona1(new List<int> { 1 }, null));
            Stavka(g, "DRU.16", "NALOG ZA DRUMSKI TRANSPORT", "NALOG ZA DRUMSKI TRANSPORT",
                () => new global::Saobracaj.MainLeget.Drumski.NalogZaDrumski(new List<int> { 1 }, null));
            Stavka(g, "DRU.17", "UNOS PREVOZNIK/KAMIONER", "UNOS PREVOZNIK/KAMIONER",
                () => new global::Saobracaj.Dokumenta.frmAutomobiliDrumski(new List<int> { 1 }, null));
            Stavka(g, "DRU.18", "NALOG ZA FAKTURISANJE", "UNOS PREVOZNIK/KAMIONER",
                () => new global::Saobracaj.Drumski.frmNalogZaFakturisanje(new List<int> { 1 }, null));
            g = Grupa(m, "Van Gabaritni", "Cerada");
            Stavka(g, "DRU.19", "STATUSI VOZILA", "STATUSI VOZILA", () => new global::Saobracaj.Drumski.frmStatus(null, new List<int> { 1, 2 }));
            Stavka(g, "DRU.20", "PROVERA RASPOLOŽIVOSTI VOZILA", "PROVERA RASPOLOŽIVOSTI VOZILA",
                () => new global::Saobracaj.Drumski.frmPodesavanjeRaspolozivosti(null, new List<int> { 1, 2 }));
            Stavka(g, "DRU.21", "FORMIRANJE TRANSPORTNOG NALOGA", "FORMIRANJE TRANSPORTNOG NALOGA",
                () => new global::Saobracaj.Drumski.PakovanjeKamiona1(null, new List<int> { 1, 2 }));
            Stavka(g, "DRU.22", "NALOG ZA DRUMSKI TRANSPORT", "NALOG ZA DRUMSKI TRANSPORT",
                () => new global::Saobracaj.MainLeget.Drumski.NalogZaDrumski(null, new List<int> { 1, 2 }));
            Stavka(g, "DRU.23", "UNOS PREVOZNIK/KAMIONER", "UNOS PREVOZNIK/KAMIONER",
                () => new global::Saobracaj.Dokumenta.frmAutomobiliDrumski(null, new List<int> { 1, 2 }));
            Nema(g, "DRU.24", "NALOG ZA FAKTURISANJE");

            // 3.3 Železnički transport (nazivi su nazivi kartica iz Zeleznicki_Meni_2026_12.sql, namerno bez dijakritika)
            m = Modul(k, "Železnički transport");
            g = Grupa(m, "Sifarnici", "Sifarnici");
            Stavka(g, "ZEL.04", "Statusi vozova", "Statusi vozova", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.StatusiVozova()));
            Stavka(g, "ZEL.05", "Tipovi prevoza", "Tipovi prevoza", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.TipoviPrevoza()));
            Stavka(g, "ZEL.06", "Razlozi", "Razlozi", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.Razlozi()));
            Stavka(g, "ZEL.07", "Tipovi telegrama", "Tipovi telegrama", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.TipoviTelegrama()));
            Stavka(g, "ZEL.08", "Serije vagona", "Serije vagona", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.SerijeVagona()));
            Stavka(g, "ZEL.09", "NHM", "NHM", () => new global::Saobracaj.Sifarnici.frmNHM());
            Stavka(g, "ZEL.10", "Stanice", "Stanice", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.Stanice()));
            Stavka(g, "ZEL.11", "Veze mreze", "Veze mreze", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.VezeMreze()));
            Stavka(g, "ZEL.12", "Serije lokomotiva", "Serije lokomotiva", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.SerijeLokomotiva()));
            Stavka(g, "ZEL.13", "Lokomotive", "Lokomotive", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.Lokomotive()));
            Stavka(g, "ZEL.14", "Zaposleni (pregled)", "Zaposleni (pregled)", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.ZaposleniPregled()));
            Stavka(g, "ZEL.15", "Grupe aktivnosti", "Grupe aktivnosti", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.GrupeAktivnosti()));
            Stavka(g, "ZEL.16", "Vrste aktivnosti", "Vrste aktivnosti", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.VrsteAktivnosti()));
            Stavka(g, "ZEL.17", "Cene rada", "Cene rada", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnici.CeneRada()));
            Stavka(g, "ZEL.18", "Radna mesta", "Radna mesta", () => ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelNalogSifarnici.RadnaMesta()));
            g = Grupa(m, "Dokumenta", "Dokumenta");
            Stavka(g, "ZEL.19", "Registar pruga", "Registar pruga", () => new global::Saobracaj.Zeleznicki.Forme.frmZelRegistar());
            Stavka(g, "ZEL.20", "Mreza i stanice", "Mreza i stanice", () => new global::Saobracaj.Zeleznicki.Forme.frmZelMreza());
            Stavka(g, "ZEL.21", "Telegrami", "Telegrami", () => new global::Saobracaj.Zeleznicki.Forme.frmZelTelegrami());
            Stavka(g, "ZEL.22", "Trase", "Trase", () => new global::Saobracaj.Zeleznicki.Forme.frmZelTrase());
            Stavka(g, "ZEL.23", "Train", "Train", () => new global::Saobracaj.Zeleznicki.Forme.frmZelTrain());
            Stavka(g, "ZEL.24", "Nalozi za prevoz", "Nalozi za prevoz", () => new global::Saobracaj.Zeleznicki.Forme.frmZelNalozi());
            Stavka(g, "ZEL.25", "TrainList", "TrainList", () => new global::Saobracaj.Zeleznicki.Forme.frmZelTrainList());
            Stavka(g, "ZEL.26", "Teretnice", "Teretnice", () => new global::Saobracaj.Zeleznicki.Forme.frmZelTeretnice());
            Stavka(g, "ZEL.27", "Prijava masinovodje", "Prijava masinovodje", () => new global::Saobracaj.Zeleznicki.Forme.frmZelPrijave());
            Stavka(g, "ZEL.28", "Prijave terenaca", "Prijave terenaca", () => new global::Saobracaj.Zeleznicki.Forme.frmZelSmene());
            g = Grupa(m, "Analize", "Analize");
            Stavka(g, "ZEL.29", "Analiza prijava masinovodja", "Analiza prijava masinovodja", () => new global::Saobracaj.Zeleznicki.Forme.frmZelPrijaveAnaliza());
            Stavka(g, "ZEL.30", "Analiza prijava terenaca", "Analiza prijava terenaca", () => new global::Saobracaj.Zeleznicki.Forme.frmZelSmeneAnaliza());
            Stavka(g, "ZEL.31", "Pregled zeleznickog saobracaja", "Pregled zeleznickog saobracaja", () => new global::Saobracaj.Zeleznicki.Forme.frmZelPregled());
            Stavka(g, "ZEL.32", "Dashboard", "Dashboard", () => new global::Saobracaj.Zeleznicki.Forme.frmZelDashboard());

            // 3.4 Operacije skladišta (prava samo na prvom nivou; „Komercijalni nalozi“ proverava karticu „Radni nalozi“)
            m = Modul(k, "Operacije skladišta");
            g = Grupa(m, "Carinsko skladište", "Carinsko skladište");
            Stavka(g, "SKL.07", "Prijem robe", null, () => new global::Saobracaj.Skladista_main.CarinskoSkladistePregled("Prijem"));
            Stavka(g, "SKL.08", "Otprema robe", null, () => new global::Saobracaj.Skladista_main.CarinskoSkladistePregled("Otprema"));
            Stavka(g, "SKL.09", "Pretovar robe", null, () => new global::Saobracaj.Skladista_main.CarinskoSkladistePregled("Pretovar"));
            Nema(g, "SKL.10", "Upravljanje skladištem");
            Stavka(g, "SKL.11", "Magacinska knjiga", null, () => new global::Saobracaj.Skladista_main.frmCarinskaKnjiga());
            Stavka(g, "SKL.12", "Pregled lagera robe", null, () => new global::Saobracaj.Skladista_main.Dokumenta.PregledLagera("Magacinski broj"));
            Stavka(g, "SKL.13", "Pregled kartica po klijentu", null, () => new global::Saobracaj.Skladista_main.Dokumenta.PregledLagera("Partner"));
            Stavka(g, "SKL.14", "Pregled nerazduženih C7/SD koje uskoro ističu", null, () => new global::Saobracaj.Skladista_main.frmSkladistenjeC7());
            Stavka(g, "SKL.15", "Kartica prometa", null, () => new global::Saobracaj.Skladista_main.MagacinskaKnjigaCarinska());
            Stavka(g, "SKL.16", "3D mapa polja", null, () => new global::Saobracaj.Mapa3D.Mapa3DFRM());
            g = Grupa(m, "Komercijalno skladište", "Komercijalno skladište");
            Stavka(g, "SKL.17", "Prijem robe", null, () => new global::Saobracaj.Skladista_main.KomercijalnoSkladistePregled("Prijem"));
            Nema(g, "SKL.18", "Otprema robe");
            Nema(g, "SKL.19", "Pretovar robe");
            Nema(g, "SKL.20", "Upravljanje skladištem");
            Nema(g, "SKL.21", "Magacinska knjiga");
            Nema(g, "SKL.22", "Pregled lagera robe");
            Nema(g, "SKL.23", "Pregled kartica po klijentu");
            Nema(g, "SKL.24", "Pregled nerazduženih C7/SD koje uskoro ističu");
            Stavka(g, "SKL.25", "3D mapa polja", null, () => new global::Saobracaj.Mapa3D.Mapa3DFRM());
            g = Grupa(m, "Komercijalni nalozi", "Radni nalozi");
            Stavka(g, "SKL.26", "Kreiraj novi", null, () => new global::Saobracaj.Skladista_main.TipSkladista("Direktni"));
            Nema(g, "SKL.27", "Izmeni postojeći");
            Nema(g, "SKL.28", "Otkaži postojeći");
            Stavka(g, "SKL.29", "Skladišni nalozi uvoz", null, () => new global::Saobracaj.Skladista_main.PregledKomercijalnihNaloga("Uvoz"));
            Stavka(g, "SKL.30", "Skladišni nalozi izvoz", null, () => new global::Saobracaj.Skladista_main.PregledKomercijalnihNaloga("Izvoz"));
            Stavka(g, "SKL.31", "Skladišni nalozi direktni (3P)", null, () => new global::Saobracaj.Skladista_main.PregledKomercijalnihNaloga("Direktni"));
            g = Grupa(m, null);
            Nema(g, "SKL.04", "Fakturisanje");
            Nema(g, "SKL.05", "Ostala skladišta");
            Nema(g, "SKL.06", "Definisanje / predefinisanje pozicija");

            // 3.5 Intermodalni terminal
            m = Modul(k, "Intermodalni terminal");
            g = Grupa(m, null);
            Nema(g, "INT.02", "Booking");
            Nema(g, "INT.04", "Baza svih kontejnera");
            Stavka(g, "INT.05", "Terminal temp", "Terminal temp", () => new global::Saobracaj.RNI.frmTerminalPrivremeni());
            g = Grupa(m, "Komercijalni nalozi", "Komercijalni nalozi");
            Nema(g, "INT.06", "Kreiraj novi");
            Nema(g, "INT.07", "Izmeni postojeći");
            Nema(g, "INT.08", "Otkaži postojeći");
            Stavka(g, "INT.09", "Lista otvorenih naloga", null, () => new global::Saobracaj.Uvoz.frmRadniNalogInterniPregled(Korisnik0));
            Nema(g, "INT.10", "Lista realizovanih naloga");
            Stavka(g, "INT.11", "Lista svih naloga", "Lista svih naloga", () => new global::Saobracaj.Uvoz.frmRadniNalogInterniPregled(Korisnik0));
            g = Grupa(m, "Vozni planovi", "Vozni planovi");
            Nema(g, "INT.12", "Kreiraj novi");
            Nema(g, "INT.13", "Izmeni postojeći");
            Nema(g, "INT.14", "Otkaži postojeći");
            Nema(g, "INT.15", "Lista otvorenih naloga");
            Nema(g, "INT.16", "Lista realizovanih naloga");
            Nema(g, "INT.17", "Lista svih naloga");

            // 3.6 Prijem i otprema vozova (pločice VOZ.03–08, ranije skrivene, prikazuju se: odluka od 25.12.2026)
            m = Modul(k, "Prijem i otprema vozova");
            g = Grupa(m, "Prijem", "Prijem");
            Nema(g, "VOZ.09", "Spisak vozova");
            Nema(g, "VOZ.10", "Pregledač");
            Nema(g, "VOZ.11", "Dodatne usluge");
            g = Grupa(m, "Otprema", "Otprema");
            Nema(g, "VOZ.12", "Spisak vozova");
            Nema(g, "VOZ.13", "Pregledač");
            Nema(g, "VOZ.14", "Dodatne usluge");
            g = Grupa(m, "Voz", "Voz");
            Stavka(g, "VOZ.20", "Dopuna plana praznim cnt", "Dopuna plana praznim cnt", () => new global::Saobracaj.Izvoz.frmDopunaPlanaPraznimIzvoz());
            Stavka(g, "VOZ.21", "RN prijem voza", "RN prijem voza", () => new global::Saobracaj.RadniNalozi.RN1PrijemVoza());
            Stavka(g, "VOZ.22", "RN otprema voza", "RN otprema voza", () => new global::Saobracaj.RadniNalozi.RN2OtpremaVoza());
            Stavka(g, "VOZ.23", "Vozovi", "Vozovi", () => new global::Testiranje.Dokumeta.frmVoz(Korisnik0));
            Stavka(g, "VOZ.24", "Pregled vozova", "Pregled vozova", () => new global::Testiranje.Dokumeta.frmPregledVozova(Korisnik0));
            Stavka(g, "VOZ.25", "Gate in voz", "Gate in voz", () => new global::TrackModal.Dokumeta.frmPrijemVozomPregled(Korisnik0));
            Stavka(g, "VOZ.26", "Gate out voz", "Gate out voz", () => new global::TrackModal.Dokumeta.frmPregledOtpreme(Korisnik0));
            g = Grupa(m, null);
            Stavka(g, "VOZ.03", "Zadaci intermodalni dispećer", "Zadaci intermodalni dispećer", () => new global::Saobracaj.Uvoz.frmRadniNalogInterniPregled(Korisnik0));
            Stavka(g, "VOZ.05", "Dodatne usluge", "Dodatne usluge", () => new global::Saobracaj.Uvoz.frmDodatneUsluge());
            Stavka(g, "VOZ.08", "Terminal central (arhiv)", "Terminal central (arhiv)", () => new global::Saobracaj.Uvoz.frmKontejnerTekuceArhiv());
            g = Grupa(m, "Depo cnt", "Depo cnt");
            Stavka(g, "VOZ.15", "Pregled skladišta", "Pregled skladišta", () => new global::Saobracaj.TerminalMap.TerminalMapFRM());
            Stavka(g, "VOZ.16", "Popis cnt", "Popis cnt", () => new global::Saobracaj.Dokumenta.frmPopisKonterjnera());
            Stavka(g, "VOZ.17", "CIR", "CIR", () => new global::Testiranje.Dokumeta.frmCIRPregled());
            g = Grupa(m, "Pregled naloga", "Pregled naloga");
            Stavka(g, "VOZ.18", "Pregled radnih naloga", "Pregled radnih naloga", () => new global::Saobracaj.RadniNalozi.frmAnalizaRadnihNaloga());
            Stavka(g, "VOZ.19", "Dogovoreni poslovi izvoza", "Dogovoreni poslovi izvoza", () => new global::Saobracaj.Izvoz.DogovoreniPosloviIzvoza());

            // 3.7 Depo
            m = Modul(k, "Depo");
            g = Grupa(m, null);
            Nema(g, "DEP.01", "Premeštanje kontejnera");
            Nema(g, "DEP.02", "Određivanje pozicija");
            Nema(g, "DEP.03", "Pregled depoa");
            Nema(g, "DEP.04", "Popis");
            Nema(g, "DEP.05", "Pregledač");
            Nema(g, "DEP.06", "Dodatne usluge");
            Nema(g, "DEP.07", "Baza svih kontejnera");

            // 3.8 Prijem i otprema kamiona
            m = Modul(k, "Prijem i otprema kamiona");
            g = Grupa(m, "PLATFORMA", "PLATFORMA");
            Stavka(g, "KAM.05", "Prijem", null, () => new global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmPlatforma());
            Stavka(g, "KAM.06", "Otprema", null, () => new global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmPlatformaOtprema());
            Stavka(g, "KAM.07", "Vaga", null, () => new global::Saobracaj.Izvoz.VaganjePregled());
            g = Grupa(m, "CERADA", "CERADA");
            Stavka(g, "KAM.08", "Prijem", null, () => new global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmCerada());
            Stavka(g, "KAM.09", "Otprema", null, () => new global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmCeradaOtprema());
            Stavka(g, "KAM.10", "Vaga", null, () => new global::Saobracaj.Izvoz.VaganjePregled(2));
            g = Grupa(m, null);
            Nema(g, "KAM.03", "KAPIJA");
            Stavka(g, "KAM.04", "PREGLEDAČ", null, () => new global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.Pregledac());

            // 3.9 Operacije pretovari
            m = Modul(k, "Operacije pretovari");
            g = Grupa(m, "Pretovar", "Pretovar");
            Stavka(g, "PRE.03", "Prijem", null, () => new global::Saobracaj.MainLeget.Pretovari.frmPretovarPrijem());
            Nema(g, "PRE.04", "Otprema");
            Nema(g, "PRE.05", "Komercijalni nalozi");
            g = Grupa(m, "Skladišta", "Skladišta");
            Nema(g, "PRE.06", "Carinsko skladište");
            Nema(g, "PRE.07", "Komercijalno skladište");
            Nema(g, "PRE.08", "Komercijalni nalozi");
            Nema(g, "PRE.09", "Fakturisanje");
            Nema(g, "PRE.10", "Ostala skladišta");
            Nema(g, "PRE.11", "Predefinisanje pozicija");

            // 3.10 Kapija (bez provere prava, kao danas)
            m = Modul(k, "Kapija");
            g = Grupa(m, null);
            Stavka(g, "KPA.01", "Novi dolazak", null, () => new global::Saobracaj.Kapija.frmKamionDetalji());
            Nema(g, "KPA.02", "Izmeni postojeći");
            Nema(g, "KPA.03", "Izbriši postojeći");
            Stavka(g, "KPA.04", "Lista naloga u najavi", null, () => new global::Saobracaj.Kapija.frmKapijaOtvoreniNalozi());
            Nema(g, "KPA.05", "Lista naloga Parking");
            Stavka(g, "KPA.06", "Lista svih naloga", null, () => new global::Saobracaj.Kapija.frmPregledKamiona());

            // 3.11 Održavanje (sve stavke proveravaju karticu „Delovi“; uža prava proveravaju same forme)
            m = Modul(k, "Održavanje");
            g = Grupa(m, null);
            string delovi = global::Saobracaj.Servis.SERPrava.Pregled;
            Stavka(g, "ODR.01", "Zalihe i šifarnik", delovi, () => new global::Saobracaj.Servis.frmSERZalihe());
            Stavka(g, "ODR.02", "Izdatnice i prijemi", delovi, () => new global::Saobracaj.Servis.frmSERPromet());
            Stavka(g, "ODR.03", "Potrebe za nabavkom", delovi, () => new global::Saobracaj.Servis.frmSERNabavka());
            Stavka(g, "ODR.04", "Popis zaliha", delovi, () => new global::Saobracaj.Servis.frmSERPopis());
            Stavka(g, "ODR.05", "Radni nalozi", delovi, () => new global::Saobracaj.Servis.frmSERNalozi());
            Stavka(g, "ODR.06", "Korekcije zaliha", delovi, () => new global::Saobracaj.Servis.frmSERKorekcije());
            Stavka(g, "ODR.07", "Obaveštenja", delovi, () => new global::Saobracaj.Servis.frmSERObavestenja());
            Stavka(g, "ODR.08", "Sredstva i plan održavanja", delovi, () => new global::Saobracaj.Servis.frmSERSifarnici());

            // 3.12 HR modul
            m = Modul(k, "HR modul");
            g = Grupa(m, null);
            Stavka(g, "HRM.01", "Zaposleni", "Zaposleni", () => new global::Saobracaj.HR.frmHRZaposleniLista());
            Stavka(g, "HRM.02", "Evidencija rada", global::Saobracaj.HR.HRPrava.EvidencijaRada, () => new global::Saobracaj.HR.frmHREvidencijaRada());
            Stavka(g, "HRM.03", "Zahtevi za GO", global::Saobracaj.HR.HRPrava.OdobravanjeZahteva, () => new global::Saobracaj.HR.frmHRGOZahtevi());
            Stavka(g, "HRM.04", "Godišnji odmori", global::Saobracaj.HR.HRPrava.GodisnjiOdmori, () => new global::Saobracaj.HR.frmHRGOPravo());
            Stavka(g, "HRM.05", "Kontrolna tabla rokova", "Kontrolna tabla rokova", () => new global::Saobracaj.HR.frmHRKontrolnaTabla());
            Stavka(g, "HRM.06", "Zahtevi za nabavku", "Zahtevi za nabavku", () => new global::Saobracaj.HR.frmHRZahteviLista());
            Stavka(g, "HRM.07", "Pravila odobravanja", "Pravila odobravanja", () => new global::Saobracaj.HR.frmHRSifarnici(true));
            Stavka(g, "HRM.08", "Šifarnici HR", "Šifarnici HR", () => new global::Saobracaj.HR.frmHRSifarnici(false));
            Stavka(g, "HRM.09", "HR log", "HR log", () => new global::Saobracaj.HR.frmHRLog());

            // 3.13 Podešavanja sistema
            m = Modul(k, "Podešavanja sistema");
            g = Grupa(m, null);
            Stavka(g, "POD.01", "Zone", "Zone", () => new global::Saobracaj.TrackModal.Sifarnici.frmZone());
            Stavka(g, "POD.02", "Lokacije", "Lokacije", () => new global::Saobracaj.TrackModal.Sifarnici.SkladisteGrupa());
            Stavka(g, "POD.03", "Objekti", "Objekti", () => new global::Saobracaj.TrackModal.Sifarnici.frmSkladisteObjekat());
            Stavka(g, "POD.04", "Polja", "Polja", () => new global::Testiranje.Sifarnici.frmSkladista(Korisnik0));
            Stavka(g, "POD.05", "Pozicije", "Pozicije", () => new global::Testiranje.Sifarnici.frmPozicija(Korisnik0));
            Stavka(g, "POD.06", "Tipovi kontejnera", "Tipovi kontejnera", () => new global::Testiranje.Sifarnici.frmTipKontejnera(Korisnik0));
            Stavka(g, "POD.07", "Partneri", "Partneri", () => new global::Saobracaj.Sifarnici.frmPartnerji());
            Stavka(g, "POD.08", "Jedinice mere", "Jedinice mere", () => new global::Saobracaj.Sifarnici.frmJediniceMere());
            Stavka(g, "POD.09", "Valute", "Valute", () => new global::Saobracaj.Izvoz.frmValute());
            // POD.10–POD.38: grupe šifarnika iz starog menija, redom kao na ekranu (SifarniciGrupa.cs)
            int rbPod = 10;
            foreach (var sg in global::Saobracaj.MainLeget.LegNew.Podesavanjesistema.SifarniciGrupa.Grupe)
            {
                g = Grupa(m, sg.Naziv, sg.Naziv);
                foreach (var s in sg.Stavke)
                    Stavka(g, "POD." + rbPod++, s.Kartica, s.Kartica, s.Forma);
            }

            // 3.14 Administracija
            m = Modul(k, "Administracija");
            g = Grupa(m, null);
            Stavka(g, "ADM.01", "Korisnici", "Korisnici", () => new global::Saobracaj.Administracija.frmKorisnici());
            Stavka(g, "ADM.02", "Prava", "Prava", () => new global::Saobracaj.MainLeget.AdministracijaPravoPristupa(Korisnik0));
            Stavka(g, "ADM.03", "Podešavanja", "Podešavanja", () => new global::Saobracaj.Administracija.frmPodesavanja());

            // 3.15 VSD (samo za firmu VSD; izlazi iz Leget+ u fazi 3a)
            m = Modul(k, "VSD");
            g = Grupa(m, null);
            Stavka(g, "VSD.01", "Planovi mesečni", null, () => new global::Saobracaj.VSD.frmPlan());
            Stavka(g, "VSD.02", "Dnevni uvoz", null, () => new global::Saobracaj.VSD.frmDnevniExcel());
            Stavka(g, "VSD.03", "Dnevne analize", null, () => new global::Saobracaj.VSD.DnevniAnaliza());
            Nema(g, "VSD.04", "E mail");
            Nema(g, "VSD.05", "Brendovi");
            Nema(g, "VSD.06", "Kadrovi");

            // Naziv jezička: tekst stavke; kad se isti tekst javlja u više grupa modula, dodaje se grupa
            foreach (ModulMenija modul in k)
            {
                var sve = modul.Grupe.SelectMany(x => x.Stavke).ToList();
                foreach (StavkaMenija s in sve)
                    s.NazivJezicka = sve.Count(x => x.Naziv == s.Naziv) > 1 && s.Grupa.Naziv != null
                        ? s.Naziv + " (" + s.Grupa.Naziv + ")"
                        : s.Naziv;
            }
            return k;
        }

        private static ModulMenija Modul(List<ModulMenija> katalog, string naziv)
        {
            var m = new ModulMenija { Naziv = naziv, Kljuc = naziv.Trim().ToLower() };
            katalog.Add(m);
            return m;
        }

        private static GrupaMenija Grupa(ModulMenija modul, string naziv, params string[] kartice)
        {
            var g = new GrupaMenija { Modul = modul, Naziv = naziv, Kartice = kartice ?? new string[0] };
            modul.Grupe.Add(g);
            return g;
        }

        private static void Stavka(GrupaMenija grupa, string id, string naziv, string kartica, Func<Form> forma,
            Otvaranje nacin = Otvaranje.Ugradjeno)
        {
            grupa.Stavke.Add(new StavkaMenija
            {
                Id = id,
                Grupa = grupa,
                Naziv = naziv,
                Kartice = kartica == null ? grupa.Kartice : grupa.Kartice.Concat(new[] { kartica }).ToArray(),
                Forma = forma,
                Nacin = nacin
            });
        }

        private static void Nema(GrupaMenija grupa, string id, string naziv)
        {
            grupa.Stavke.Add(new StavkaMenija { Id = id, Grupa = grupa, Naziv = naziv, Kartice = grupa.Kartice });
        }

        private static Form ZelSifarnik(global::Saobracaj.Zeleznicki.Forme.ZelSifarnikOpis opis)
        {
            return new global::Saobracaj.Zeleznicki.Forme.ZelSifarnikForma(opis);
        }

        private ModulMenija ModulKataloga(string kljuc)
        {
            return kljuc == null ? null : _katalog.FirstOrDefault(m => m.Kljuc == kljuc);
        }

        private string NazivModula(string kljuc)
        {
            ModulMenija m = ModulKataloga(kljuc);
            if (m != null) return m.Naziv;
            SfButtonModula(kljuc, out string tekst);
            return tekst ?? kljuc ?? "";
        }

        // ===== Pretraga (Ctrl K): rezultati kao kartice grupa =====

        private GrupaKartica KarticaGrupe(string naslov, IEnumerable<StavkaMenija> stavke)
        {
            var kartica = new GrupaKartica { Naslov = naslov };
            foreach (StavkaMenija s in stavke)
            {
                StavkaMenija stavka = s;
                kartica.Redovi.Add(new RedKartice
                {
                    Tekst = s.Naziv,
                    Radnja = s.Forma == null ? (Action)null : () => OtvoriStavku(stavka),
                    Opis = s.Forma == null ? "U pripremi"
                        : s.Nacin == Otvaranje.Ugradjeno ? null
                        : "Otvara se u posebnom prozoru"
                });
            }
            return kartica;
        }

        // Pretraga ne pravi razliku između č/ć/š/ž/đ i c/s/z/d, jer se forme često traže bez kvačica
        private static string BezKvacica(string tekst)
        {
            return (tekst ?? "").ToLowerInvariant().Replace('š', 's').Replace('đ', 'd').Replace('č', 'c').Replace('ć', 'c').Replace('ž', 'z');
        }

        private void PrikaziPretragu(string upit)
        {
            string trazi = BezKvacica(upit);
            var grupe = new List<GrupaKartica>();
            foreach (ModulMenija m in _katalog.Where(x => _vidljiviModuli.Contains(x.Kljuc)))
                foreach (GrupaMenija g in m.Grupe)
                {
                    bool cela = g.Naziv != null && BezKvacica(g.Naziv).Contains(trazi);
                    var pogoci = g.Stavke.Where(s => cela || BezKvacica(s.Naziv).Contains(trazi)).ToList();
                    if (pogoci.Count > 0)
                        grupe.Add(KarticaGrupe(g.Naziv == null ? m.Naziv : m.Naziv + " › " + g.Naziv, pogoci));
                }
            _stranicaModula.Prikazi("Pretraga: „" + upit + "“",
                grupe.Count == 0 ? "Nema forme sa tim nazivom." : "Enter otvara prvu formu, strelica dole prelazi na listu, Esc vraća nazad.",
                grupe);
        }

        // Stavka menija: ista stavka se ne otvara dvaput (prikazuje se njen jezičak, osim forme za nov unos); pravo se
        // proverava na sve kartice putanje, i kad se stavka pokrene iz pretrage
        private void OtvoriStavku(StavkaMenija s)
        {
            if (s.Forma == null) return;
            // putanja je ista kao kod pločice starog menija, pa se nalazi i jezičak koji je otvorila pločica
            string putanja = s.Grupa.Modul.Naziv + (s.Grupa.Naziv == null ? "" : " › " + s.Grupa.Naziv) + " › " + s.Naziv;
            Jezicak otvoren = _jezicci.Find(j => (j.Stavka == s.Id || IstaPutanja(j.Putanja, putanja)) && !JeNovUnos(j));
            if (otvoren != null)
            {
                PrikaziIOsvezi(otvoren);
                return;
            }

            KontekstPrava kontekst = ProveriPravoStavke(s);
            if (kontekst == null) return;

            Form forma = s.Forma();
            switch (s.Nacin)
            {
                case Otvaranje.Prozor:
                    forma.Show();
                    break;
                case Otvaranje.Dijalog:
                    using (forma)
                        forma.ShowDialog(this);
                    break;
                default:
                    OtvoriJezicak(forma, s.NazivJezicka, putanja, kontekst, s.Id, putanja);
                    break;
            }
        }

        // Vraća kontekst (modul, MainID, ID-jevi kartica) ako korisnik ima pravo na modul i na sve kartice putanje
        private KontekstPrava ProveriPravoStavke(StavkaMenija s)
        {
            string kljuc = s.Grupa.Modul.Kljuc;
            if (!_mainMap.TryGetValue(kljuc, out int mainId))
            {
                MessageBox.Show("Nemate pravo pristupa ovoj funkciji!", "Pristup zabranjen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            var kontekst = new KontekstPrava { Modul = kljuc, MainId = mainId };
            int? roditelj = null;
            foreach (string naziv in s.Kartice)
            {
                int? id = GetKarticaId(mainId, naziv, roditelj);
                if (id == null)
                {
                    MessageBox.Show($"Kartica '{naziv}' nije pronađena u bazi za ovaj modul.",
                        "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return null;
                }
                if (!ProveraPrava(mainId, id.Value))
                {
                    MessageBox.Show("Nemate pravo pristupa ovoj funkciji!", "Pristup zabranjen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }
                kontekst.Kartice.Add(id.Value);
                roditelj = id;
            }
            return kontekst;
        }
    }
}
