using Saobracaj.MainLeget.Zeleznicki;
using System;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.LegNew.Podesavanjesistema
{
    // Grupe šifarnika u Podešavanjima sistema (Testiranje-Leget-2026-12-27.md, odeljak 3.1): šifarnici koje Leget forme
    // koriste, a do sada su se održavali samo iz starog menija (MainP). Forme se otvaraju sa istim argumentima kao iz MainP,
    // a gde forma prima korisnika, dobija prijavljenog korisnika.
    // Pločica grupe je u Podesavanje1 (Podesavanje1.Sifarnici.cs) i otvara ovaj ekran; ekran je isti kao Šifarnici
    // Železničkog modula, pa ga NewMain vodi kao podmeni. Nazivi grupa i pločica su nazivi kartica u mainNoviKartice
    // (Podesavanja_Sifarnici_2026_12.sql, pločica ima Parent = kartica grupe) i ne smeju se menjati.
    // Isti spisak koristi pretraga Ctrl K (NewMain.Katalog.cs, POD.10–POD.38).
    public class SifarniciGrupa : ZeleznickiKartice
    {
        internal sealed class Grupa
        {
            public readonly string Naziv;
            public readonly Stavka[] Stavke;

            public Grupa(string naziv, params Stavka[] stavke)
            {
                Naziv = naziv;
                Stavke = stavke;
            }
        }

        internal sealed class Stavka
        {
            public readonly string Kartica;
            public readonly Func<Form> Forma;

            public Stavka(string kartica, Func<Form> forma)
            {
                Kartica = kartica;
                Forma = forma;
            }
        }

        private static string Korisnik => Saobracaj.Sifarnici.frmLogovanje.user;

        private static Stavka S(string kartica, Func<Form> forma) => new Stavka(kartica, forma);

        internal static readonly Grupa[] Grupe =
        {
            new Grupa("Carina",
                S("Carinarnice", () => new global::Saobracaj.Uvoz.Carinarnice()),
                S("Vrste carinskih postupaka", () => new global::Saobracaj.Uvoz.frmVrstaCarinskogPostupka()),
                S("Vrste postupaka uvoza", () => new global::Saobracaj.Uvoz.frmVrstePostupakaUvoz()),
                S("Inspekcijski tretman", () => new global::Saobracaj.Izvoz.frmInspekciskiTretman()),
                S("Tipovi komercijalnih dokumenata", () => new global::Saobracaj.Sifarnici.frmTipKomercijalnogDokumenta())),
            new Grupa("Usluge i scenariji",
                S("Vrste manipulacija", () => new global::Testiranje.Sifarnici.frmVrstaManipulacije(Korisnik)),
                S("Grupe manipulacija", () => new global::Saobracaj.TrackModal.Sifarnici.frmGrupaVrsteManipulacije()),
                S("Scenariji", () => new global::Saobracaj.Sifarnici.frmScenario()),
                S("Organizacione jedinice", () => new global::Testiranje.Sifarnici.frmOrganizacionaJedinica(Korisnik))),
            new Grupa("Kontejneri i roba",
                S("Kvalitet kontejnera", () => new global::Saobracaj.Uvoz.frmuvKvalitetKontejnera()),
                S("Statusi kontejnera", () => new global::Saobracaj.Sifarnici.frmKontejnerStatus()),
                S("Načini pakovanja", () => new global::Saobracaj.Uvoz.fruvNacinPakovanja()),
                S("Vrste robe ADR", () => new global::Saobracaj.Uvoz.frmVrstaRobeADR()),
                S("Vrste robe HS", () => new global::Saobracaj.Uvoz.frmVrstaRobeHS()),
                S("Dirigacija kontejnera", () => new global::Saobracaj.Uvoz.frmDirigacijaKontejneraZa()),
                S("Napomene za pozicioniranje", () => new global::Saobracaj.Uvoz.frmNapomenaZaPozicioniranje()),
                S("Predefinisane poruke", () => new global::Testiranje.Sifarnici.frmPredefinisanePoruke())),
            new Grupa("Transport",
                S("Vrste vozila", () => new global::Saobracaj.Drumski.frmVrstaVozila()),
                S("Statusi vozila", () => new global::Saobracaj.Drumski.frmStatusVozila()),
                S("Kontejnerski terminali", () => new global::Saobracaj.Uvoz.frmKontejnerskiTerminali()),
                S("Brodovi", () => new global::Saobracaj.Uvoz.Brodovi()),
                S("Krajnje destinacije", () => new global::Saobracaj.Sifarnici.KrajnjeDestinacije()),
                S("Stanice", () => new global::Saobracaj.Sifarnici.frmStanice()),
                S("Serije kola", () => new global::Saobracaj.Uvoz.frmSerijeKola())),
            new Grupa("Skladište",
                S("Tipovi zona", () => new global::Saobracaj.TrackModal.Sifarnici.frmTipZone(Korisnik)),
                S("Tipovi skladišta", () => new global::Saobracaj.TrackModal.Sifarnici.frmTipSkladista(Korisnik)),
                S("Matični podaci", () => new global::Saobracaj.Sifarnici.frmMaticniPodatki())),
            new Grupa("CIR",
                S("Greške", () => new global::Testiranje.Sifarnici.frmGreske(Korisnik)),
                S("Delovi", () => new global::Testiranje.Sifarnici.frmDelovi(Korisnik)))
        };

        internal SifarniciGrupa(Grupa grupa) : base(grupa.Naziv)
        {
            foreach (var s in grupa.Stavke)
                Dodaj(s.Kartica, s.Forma).AllowWrapText = true;   // duži nazivi („Napomene za pozicioniranje“) u dva reda
        }
    }
}
