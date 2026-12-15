using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace Saobracaj.Zeleznicki.Forme
{
    // Šifarnici modula Železnički transport (potfaza Z1). Polja, oznake i provere su iz Amtegre
    // (BusinessMaps, *Home.razor, UiStrings „Zel.*“). Svaki poziv pravi nov opis, jer opis čuva kontrole forme.
    public static class ZelSifarnici
    {
        static ZelPolje Naziv(int duzina) { return new ZelPolje { Kolona = "Naziv", Oznaka = "Naziv", Obavezno = true, MaxDuzina = duzina, Siroko = true }; }
        static ZelPolje Aktivan(string oznaka = "Aktivan") { return new ZelPolje { Kolona = "isActive", Oznaka = oznaka, Tip = ZelTip.DaNe, Podrazumevano = true }; }

        const string Aktivno = "isActive AS [Aktivan]";

        public static ZelSifarnikOpis StatusiVozova()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelStatusiVozova",
                Naslov = "Statusi vozova",
                Polja = {
                    Naziv(50),
                    new ZelPolje { Kolona = "Redosled", Oznaka = "Redosled", Tip = ZelTip.Ceo, Min = 1, Max = 999 },
                    new ZelPolje { Kolona = "Zatvoren", Oznaka = "Zatvoren", Tip = ZelTip.DaNe, Podrazumevano = false,
                                   Napomena = "Train sa ovim statusom se ne vidi na spisku (osim uz „Svi“)." },
                    Aktivan()
                },
                UpitSpiska = "SELECT ID, Naziv, Redosled, Zatvoren, " + Aktivno + " FROM dbo.ZelStatusiVozova ORDER BY ISNULL(Redosled, 999), Naziv"
            };
        }

        public static ZelSifarnikOpis TipoviPrevoza()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelTipoviPrevoza",
                Naslov = "Tipovi prevoza",
                Polja = { Naziv(50), Aktivan() },
                UpitSpiska = "SELECT ID, Naziv, " + Aktivno + " FROM dbo.ZelTipoviPrevoza ORDER BY Naziv"
            };
        }

        public static ZelSifarnikOpis Razlozi()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelRazlozi",
                Naslov = "Razlozi",
                Polja = {
                    Naziv(150),
                    new ZelPolje { Kolona = "Tip", Oznaka = "Tip", Tip = ZelTip.Izbor, NazivPraznog = "(bez tipa)",
                                   Vrednosti = new[] { "PRIMARNI", "SEKUNDARNI", "SOPSTVENI" }, Nazivi = new[] { "Primarni", "Sekundarni", "Sopstveni" } },
                    Aktivan()
                },
                UpitSpiska = "SELECT ID, Naziv, CASE Tip WHEN N'PRIMARNI' THEN N'Primarni' WHEN N'SEKUNDARNI' THEN N'Sekundarni' WHEN N'SOPSTVENI' THEN N'Sopstveni' ELSE N'' END AS Tip, "
                             + Aktivno + " FROM dbo.ZelRazlozi ORDER BY Naziv"
            };
        }

        public static ZelSifarnikOpis TipoviTelegrama()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelTipoviTelegrama",
                Naslov = "Tipovi telegrama",
                Polja = { Naziv(50), Aktivan() },
                UpitSpiska = "SELECT ID, Naziv, " + Aktivno + " FROM dbo.ZelTipoviTelegrama ORDER BY Naziv"
            };
        }

        public static ZelSifarnikOpis SerijeVagona()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelSerijeVagona",
                Naslov = "Serije vagona",
                Polja = {
                    new ZelPolje { Kolona = "Serija", Oznaka = "Serija", Obavezno = true, MaxDuzina = 50 },
                    new ZelPolje { Kolona = "BrojcanaSerija", Oznaka = "Brojčana serija", MaxDuzina = 4,
                                   Napomena = "Cifre 5–8 broja kola (npr. 4561); po njima TrainList proverava seriju." },
                    new ZelPolje { Kolona = "BrojOsovina", Oznaka = "Broj osovina", Tip = ZelTip.Ceo, Min = 1, Max = 255 },
                    new ZelPolje { Kolona = "TaraKg", Oznaka = "Tara (kg)", Tip = ZelTip.Decimalni, Min = 0, Decimala = 2 },
                    new ZelPolje { Kolona = "DuzinaM", Oznaka = "Dužina (m)", Tip = ZelTip.Decimalni, Min = 0, Decimala = 2 },
                    Aktivan("Aktivna")
                },
                UpitSpiska = "SELECT ID, Serija, BrojcanaSerija AS [Brojčana serija], BrojOsovina AS [Broj osovina], TaraKg AS [Tara kg], DuzinaM AS [Dužina m], isActive AS [Aktivna] "
                             + "FROM dbo.ZelSerijeVagona ORDER BY Serija",
                Provera = (v, id) =>
                {
                    string b = v["BrojcanaSerija"] as string;
                    if (b != null && (b.Length != 4 || !b.All(char.IsDigit)))
                        return "Brojčana serija ima tačno 4 cifre (cifre 5–8 broja kola, npr. 4561).";
                    return null;
                }
            };
        }

        public static ZelSifarnikOpis SerijeLokomotiva()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelSerijeLokomotiva",
                Naslov = "Serije lokomotiva",
                Polja = {
                    new ZelPolje { Kolona = "Oznaka", Oznaka = "Oznaka", Obavezno = true, MaxDuzina = 20 },
                    new ZelPolje { Kolona = "VrstaVuce", Oznaka = "Vuča", Tip = ZelTip.Izbor, NazivPraznog = "(nije uneto)",
                                   Vrednosti = new[] { "D", "E" }, Nazivi = new[] { "Dizel", "Električna" } },
                    new ZelPolje { Kolona = "Opis", Oznaka = "Opis", MaxDuzina = 100, Siroko = true },
                    new ZelPolje { Kolona = "MasaT", Oznaka = "Masa (t)", Tip = ZelTip.Decimalni, Min = 0, Decimala = 2 },
                    new ZelPolje { Kolona = "MasaPoOsovini", Oznaka = "Masa po osovini (t)", Tip = ZelTip.Decimalni, Min = 0, Decimala = 2 },
                    new ZelPolje { Kolona = "SnagaKW", Oznaka = "Snaga (kW)", Tip = ZelTip.Decimalni, Min = 0, Decimala = 2 },
                    new ZelPolje { Kolona = "VmaxKmh", Oznaka = "Vmax (km/h)", Tip = ZelTip.Ceo, Min = 1, Max = 400 },
                    new ZelPolje { Kolona = "DuzinaM", Oznaka = "Dužina (m)", Tip = ZelTip.Decimalni, Min = 0, Decimala = 2 },
                    Aktivan("Aktivna")
                },
                UpitSpiska = "SELECT ID, Oznaka, Opis, CASE VrstaVuce WHEN 'D' THEN N'Dizel' WHEN 'E' THEN N'Električna' ELSE N'' END AS [Vuča], "
                             + "MasaT AS [Masa t], SnagaKW AS [Snaga kW], VmaxKmh AS [Vmax km/h], isActive AS [Aktivna] FROM dbo.ZelSerijeLokomotiva ORDER BY Oznaka"
            };
        }

        // Lokomotive: broj, naziv, aktivnost i napomena su u ZelLokomotive (u Amtegri na sredstvu Servisa;
        // Saobracaj\Zeleznicki\SQL\Zeleznicki_Lokomotive_2026_12.sql). Zauzetost lokomotive dolazi uz Train (Z3).
        public static ZelSifarnikOpis Lokomotive()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelLokomotive",
                Naslov = "Lokomotive",
                Polja = {
                    new ZelPolje { Kolona = "Broj", Oznaka = "Broj lokomotive", Obavezno = true, MaxDuzina = 30 },
                    new ZelPolje { Kolona = "Naziv", Oznaka = "Naziv", MaxDuzina = 100, Napomena = "Prazno: naziv je broj lokomotive." },
                    new ZelPolje { Kolona = "SerijaID", Oznaka = "Serija", Tip = ZelTip.Veza,
                                   VezaUpit = "SELECT ID, Oznaka + ISNULL(N' – ' + Opis, N'') AS Naziv FROM dbo.ZelSerijeLokomotiva WHERE isActive = 1 ORDER BY Oznaka" },
                    new ZelPolje { Kolona = "Vlasnistvo", Oznaka = "Vlasništvo", Tip = ZelTip.Izbor, Obavezno = true, Podrazumevano = "SOPSTVENA",
                                   Vrednosti = new[] { "SOPSTVENA", "ZAKUP" }, Nazivi = new[] { "Sopstvena", "Zakup" } },
                    new ZelPolje { Kolona = "ZakupodavacID", Oznaka = "Zakupodavac", Tip = ZelTip.Veza, Siroko = true,
                                   VezaUpit = "SELECT PaSifra, RTRIM(PaNaziv) AS Naziv FROM dbo.Partnerji ORDER BY PaNaziv" },
                    new ZelPolje { Kolona = "MaticnaStanicaID", Oznaka = "Matična stanica", Tip = ZelTip.Veza, Siroko = true,
                                   VezaUpit = "SELECT ID, Naziv + ISNULL(N' (' + UIC + N')', N'') AS Naziv FROM dbo.ZelStanice WHERE isActive = 1 ORDER BY Naziv" },
                    new ZelPolje { Kolona = "MasaT", Oznaka = "Masa lokomotive (t)", Tip = ZelTip.Decimalni, Min = 0.01m, Decimala = 2,
                                   Napomena = "Unesite samo ako masa odstupa od serije." },
                    new ZelPolje { Kolona = "ImaGPS", Oznaka = "Ima GPS", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "Napomena", Oznaka = "Napomena", MaxDuzina = 500, Siroko = true, Visered = true },
                    Aktivan("Aktivna")
                },
                UpitSpiska = "SELECT l.ID, l.Broj, l.Naziv, s.Oznaka AS Serija, CASE l.Vlasnistvo WHEN N'ZAKUP' THEN N'Zakup' ELSE N'Sopstvena' END AS [Vlasništvo], "
                             + "RTRIM(p.PaNaziv) AS Zakupodavac, st.Naziv AS [Matična stanica], l.ImaGPS AS [GPS], l.isActive AS [Aktivna] "
                             + "FROM dbo.ZelLokomotive l LEFT JOIN dbo.ZelSerijeLokomotiva s ON s.ID = l.SerijaID LEFT JOIN dbo.Partnerji p ON p.PaSifra = l.ZakupodavacID "
                             + "LEFT JOIN dbo.ZelStanice st ON st.ID = l.MaticnaStanicaID ORDER BY l.Broj",
                // Broj bez razmaka na krajevima, unutrašnji razmaci svedeni na jedan (185 680); prazan naziv = broj (Amtegra ZelLokomotiveRules)
                Priprema = v =>
                {
                    string broj = v["Broj"] as string;
                    if (broj != null)
                        v["Broj"] = string.Join(" ", broj.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
                    if (v["Naziv"] == DBNull.Value)
                        v["Naziv"] = v["Broj"];
                },
                Provera = (v, id) =>
                {
                    string vlasnistvo = Convert.ToString(v["Vlasnistvo"]);
                    if (vlasnistvo == "ZAKUP" && v["ZakupodavacID"] == DBNull.Value)
                        return "Za lokomotivu u zakupu izaberite zakupodavca.";
                    if (vlasnistvo == "SOPSTVENA" && v["ZakupodavacID"] != DBNull.Value)
                        return "Zakupodavac se unosi samo za lokomotivu u zakupu.";
                    int isti = Convert.ToInt32(ZelDb.Vrednost("SELECT COUNT(*) FROM dbo.ZelLokomotive WHERE Broj = @B AND ID <> @ID",
                        ZelDb.Param("@B", SqlDbType.NVarChar, v["Broj"]), ZelDb.Param("@ID", SqlDbType.Int, id ?? 0)));
                    if (isti > 0)
                        return "Lokomotiva broj " + v["Broj"] + " već postoji.";
                    return null;
                }
            };
        }

        // Vrste aktivnosti evidencije rada; grupe (više po vrsti) u ZelVrsteAktivnostiGrupe (Amtegra 105, F-01)
        public static ZelSifarnikOpis VrsteAktivnosti()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelVrsteAktivnosti",
                Naslov = "Vrste aktivnosti",
                Polja = {
                    new ZelPolje { Kolona = "Naziv", Oznaka = "Naziv", Obavezno = true, MaxDuzina = 100, Siroko = true },
                    new ZelPolje { Kolona = "ObracunPoSatu", Oznaka = "Obračun po satu", Tip = ZelTip.DaNe, Podrazumevano = true,
                                   Napomena = "Bez oznake: obračun po vagonu." },
                    new ZelPolje { Kolona = "Cena", Oznaka = "Cena", Tip = ZelTip.Decimalni, Obavezno = true, Min = 0, Decimala = 4, Podrazumevano = 0m },
                    new ZelPolje { Kolona = "FiksniDeo", Oznaka = "Fiksni deo", Tip = ZelTip.Decimalni, Min = 0, Decimala = 4 },
                    new ZelPolje { Kolona = "VremeVagon", Oznaka = "Vreme po vagonu", Tip = ZelTip.Decimalni, Min = 0, Decimala = 4 },
                    new ZelPolje { Kolona = "MaxSati", Oznaka = "Najviše sati", Tip = ZelTip.Decimalni, Min = 0, Decimala = 4 },
                    new ZelPolje { Kolona = "MaxVagona", Oznaka = "Najviše vagona", Tip = ZelTip.Decimalni, Min = 0, Decimala = 4 },
                    new ZelPolje { Kolona = "Opis", Oznaka = "Opis", MaxDuzina = 500, Siroko = true, Visered = true },
                    new ZelPolje { Kolona = "UlaziUDnevnicu", Oznaka = "Ulazi u dnevnicu", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "PotrebanRazlog", Oznaka = "Obavezan razlog", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "PotrebanNalogodavac", Oznaka = "Obavezan nalogodavac", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "PotrebnoVozilo", Oznaka = "Obavezno vozilo", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "ObaveznaNapomena", Oznaka = "Obavezna napomena", Tip = ZelTip.DaNe, Podrazumevano = false },
                    Aktivan(),
                    new ZelPolje { Kolona = "Grupe", Oznaka = "Grupe aktivnosti", Tip = ZelTip.Lista, Siroko = true,
                                   VezaUpit = "SELECT ID, Naziv FROM dbo.ZelGrupeAktivnosti WHERE isActive = 1 ORDER BY Naziv",
                                   ListaTabela = "ZelVrsteAktivnostiGrupe", ListaVlasnik = "VrstaID", ListaStavka = "GrupaID",
                                   Napomena = "Grupe se dodaju u šifarniku Grupe aktivnosti." }
                },
                UpitSpiska = "SELECT v.ID, v.Naziv, CASE WHEN v.ObracunPoSatu = 1 THEN N'po satu' ELSE N'po vagonu' END AS [Obračun], v.Cena, "
                             + "STUFF((SELECT N', ' + g.Naziv FROM dbo.ZelVrsteAktivnostiGrupe vg JOIN dbo.ZelGrupeAktivnosti g ON g.ID = vg.GrupaID "
                             + "WHERE vg.VrstaID = v.ID ORDER BY g.Naziv FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'') AS [Grupe aktivnosti], "
                             + "v.isActive AS [Aktivan] FROM dbo.ZelVrsteAktivnosti v ORDER BY v.Naziv"
            };
        }

        // Cene rada zaposlenih: period važenja; aktivne cene istog zaposlenog i obračuna se ne preklapaju (Amtegra 105, F-02)
        public static ZelSifarnikOpis CeneRada()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelCeneRada",
                Naslov = "Cene rada",
                Polja = {
                    new ZelPolje { Kolona = "ZaposleniID", Oznaka = "Zaposleni", Tip = ZelTip.Veza, Obavezno = true, Siroko = true,
                                   VezaUpit = "SELECT DeSifra, RTRIM(DePriimek) + N' ' + RTRIM(DeIme) AS Naziv FROM dbo.Delavci ORDER BY DePriimek, DeIme" },
                    new ZelPolje { Kolona = "ObracunPoSatu", Oznaka = "Obračun po satu", Tip = ZelTip.DaNe, Podrazumevano = true,
                                   Napomena = "Bez oznake: obračun po vagonu." },
                    new ZelPolje { Kolona = "Cena", Oznaka = "Cena", Tip = ZelTip.Decimalni, Obavezno = true, Min = 0, Decimala = 4 },
                    new ZelPolje { Kolona = "VaziOd", Oznaka = "Od", Tip = ZelTip.Datum, Obavezno = true, Podrazumevano = DateTime.Today },
                    new ZelPolje { Kolona = "VaziDo", Oznaka = "Do", Tip = ZelTip.Datum },
                    new ZelPolje { Kolona = "Napomena", Oznaka = "Napomena", MaxDuzina = 200, Siroko = true, Visered = true },
                    Aktivan()
                },
                UpitSpiska = "SELECT c.ID, RTRIM(d.DePriimek) + N' ' + RTRIM(d.DeIme) AS Zaposleni, CASE WHEN c.ObracunPoSatu = 1 THEN N'po satu' ELSE N'po vagonu' END AS [Obračun], "
                             + "c.Cena, c.VaziOd AS [Od], c.VaziDo AS [Do], c.isActive AS [Aktivan] "
                             + "FROM dbo.ZelCeneRada c JOIN dbo.Delavci d ON d.DeSifra = c.ZaposleniID ORDER BY d.DePriimek, d.DeIme, c.VaziOd DESC",
                Provera = (v, id) =>
                {
                    DateTime od = Convert.ToDateTime(v["VaziOd"]);
                    DateTime? doDatuma = v["VaziDo"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(v["VaziDo"]);
                    if (doDatuma.HasValue && doDatuma.Value < od)
                        return "Datum „Do“ ne može biti pre datuma „Od“.";
                    if (!Convert.ToBoolean(v["isActive"]))
                        return null;
                    var drugi = ZelDb.Tabela(
                        "SELECT TOP (1) VaziOd, VaziDo FROM dbo.ZelCeneRada WHERE ZaposleniID = @Z AND ObracunPoSatu = @PS AND isActive = 1 AND ID <> @ID "
                        + "AND VaziOd <= ISNULL(@Do, '99991231') AND ISNULL(VaziDo, '99991231') >= @Od ORDER BY VaziOd",
                        ZelDb.Param("@Z", SqlDbType.Int, v["ZaposleniID"]), ZelDb.Param("@PS", SqlDbType.Bit, v["ObracunPoSatu"]),
                        ZelDb.Param("@ID", SqlDbType.Int, id ?? 0), ZelDb.Param("@Od", SqlDbType.Date, od), ZelDb.Param("@Do", SqlDbType.Date, (object)doDatuma ?? DBNull.Value));
                    if (drugi.Rows.Count > 0)
                        return "Zaposleni već ima aktivnu cenu za isti obračun od " + Convert.ToDateTime(drugi.Rows[0]["VaziOd"]).ToString("dd.MM.yyyy")
                            + " do " + (drugi.Rows[0]["VaziDo"] == DBNull.Value ? "…" : Convert.ToDateTime(drugi.Rows[0]["VaziDo"]).ToString("dd.MM.yyyy")) + ".";
                    return null;
                }
            };
        }

        // Telegrami (Amtegra ZelTelegramiPravila.Validate); forma frmZelTelegrami dodaje priloge i izbor prikaza
        public static ZelSifarnikOpis Telegrami()
        {
            const string stanice = "SELECT ID, Naziv + ISNULL(N' (' + UIC + N')', N'') AS Naziv FROM dbo.ZelStanice WHERE isActive = 1 ORDER BY Naziv";
            return new ZelSifarnikOpis
            {
                Tabela = "ZelTelegrami",
                Naslov = "Telegrami",
                Polja = {
                    new ZelPolje { Kolona = "Broj", Oznaka = "Broj telegrama", Obavezno = true, MaxDuzina = 30 },
                    new ZelPolje { Kolona = "Datum", Oznaka = "Datum", Tip = ZelTip.Datum },
                    new ZelPolje { Kolona = "TipID", Oznaka = "Tip telegrama", Tip = ZelTip.Veza,
                                   VezaUpit = "SELECT ID, Naziv FROM dbo.ZelTipoviTelegrama WHERE isActive = 1 ORDER BY Naziv" },
                    new ZelPolje { Kolona = "Vrsta", Oznaka = "Vrsta", Tip = ZelTip.Izbor, Obavezno = true, Podrazumevano = "ZATVOR",
                                   Vrednosti = new[] { "ZATVOR", "UPOZORENJE" }, Nazivi = new[] { "Zatvor", "Upozorenje" },
                                   Napomena = "Predlog iz koloseka: „pruga“ ili „svi …“ je zatvor, ostalo upozorenje." },
                    new ZelPolje { Kolona = "PrugaOznaka", Oznaka = "Pruga (oznaka)", Tip = ZelTip.Veza, Siroko = true,
                                   VezaUpit = "SELECT p.Oznaka, p.Oznaka + N' – ' + MIN(p.Naziv) AS Naziv FROM dbo.ZelPruge p JOIN dbo.ZelRegistarVerzije v ON v.ID = p.RegistarVerzijaID "
                                              + "WHERE v.Status = N'VAZECA' AND p.Oznaka IS NOT NULL GROUP BY p.Oznaka ORDER BY p.Oznaka" },
                    new ZelPolje { Kolona = "OdStaniceID", Oznaka = "Početna stanica", Tip = ZelTip.Veza, VezaUpit = stanice },
                    new ZelPolje { Kolona = "DoStaniceID", Oznaka = "Krajnja stanica", Tip = ZelTip.Veza, VezaUpit = stanice },
                    new ZelPolje { Kolona = "Kolosek", Oznaka = "Kolosek", MaxDuzina = 50, Napomena = "pruga, levi, desni, svi, kolosek 3…" },
                    new ZelPolje { Kolona = "Neprekidno", Oznaka = "Neprekidno", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "VaziOd", Oznaka = "Važi od", Tip = ZelTip.DatumVreme, Obavezno = true },
                    new ZelPolje { Kolona = "VaziDo", Oznaka = "Važi do", Tip = ZelTip.DatumVreme, Napomena = "Prazno = do opoziva." },
                    new ZelPolje { Kolona = "TrajeOd", Oznaka = "Svaki dan od", Tip = ZelTip.Vreme,
                                   Napomena = "Bez prozora važi vreme iz „važi od/do“; može preći ponoć." },
                    new ZelPolje { Kolona = "TrajeDo", Oznaka = "Svaki dan do", Tip = ZelTip.Vreme },
                    new ZelPolje { Kolona = "NarocitaPosiljka", Oznaka = "Naročita pošiljka", Tip = ZelTip.DaNe, Podrazumevano = false },
                    Aktivan("Aktivan"),
                    new ZelPolje { Kolona = "Napomena", Oznaka = "Napomena", MaxDuzina = 500, Siroko = true, Visered = true }
                },
                UpitSpiska = "SELECT ID, Broj FROM dbo.ZelTelegrami ORDER BY ID DESC",
                Provera = (v, id) => ZelTelegramiPravila.Proveri(v)
            };
        }

        public static ZelSifarnikOpis GrupeAktivnosti()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelGrupeAktivnosti",
                Naslov = "Grupe aktivnosti",
                Polja = { Naziv(50), Aktivan("Aktivna") },
                UpitSpiska = "SELECT ID, Naziv, isActive AS [Aktivna] FROM dbo.ZelGrupeAktivnosti ORDER BY Naziv"
            };
        }

        // Zaposleni: pregled zaposlenih firme (Delavci); unos ostaje u postojećim formama zaposlenih
        public static ZelSifarnikOpis ZaposleniPregled()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "Delavci",
                Naslov = "Zaposleni (pregled)",
                SamoCitanje = true,
                UpitSpiska = "SELECT DeSifra AS ID, RTRIM(DePriimek) AS Prezime, RTRIM(DeIme) AS Ime, "
                             + "CASE WHEN Masinovodja = 1 THEN N'da' ELSE N'' END AS [Mašinovođa], CASE WHEN Vozovodja = 1 THEN N'da' ELSE N'' END AS [Vozovođa], "
                             + "CASE WHEN Pregledac = 1 THEN N'da' ELSE N'' END AS [Pregledač], CASE WHEN Manevrista = 1 THEN N'da' ELSE N'' END AS [Manevrista], "
                             + "DeDatVstopa AS [Datum zaposlenja], DeDatIzstopa AS [Datum odlaska] "
                             + "FROM dbo.Delavci ORDER BY DePriimek, DeIme"
            };
        }

        // Stanice (zajednička mreža): tehnički podaci Registra se ne menjaju iz forme (Amtegra 093)
        public static ZelSifarnikOpis Stanice()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelStanice",
                Naslov = "Stanice",
                Polja = {
                    new ZelPolje { Kolona = "Naziv", Oznaka = "Naziv", Obavezno = true, MaxDuzina = 100 },
                    new ZelPolje { Kolona = "NazivCir", Oznaka = "Naziv ćirilicom", MaxDuzina = 100 },
                    new ZelPolje { Kolona = "AltNazivi", Oznaka = "Drugi nazivi", MaxDuzina = 300, Siroko = true },
                    new ZelPolje { Kolona = "UIC", Oznaka = "UIC", MaxDuzina = 10 },
                    new ZelPolje { Kolona = "Kod", Oznaka = "Kod", MaxDuzina = 20 },
                    new ZelPolje { Kolona = "SifraIZS", Oznaka = "Šifra IŽS", Tip = ZelTip.Ceo, Min = 0 },
                    new ZelPolje { Kolona = "Drzava", Oznaka = "Država", Tip = ZelTip.Veza,
                                   VezaUpit = "SELECT RTRIM(DrSifra) AS DrSifra, RTRIM(DrNaziv) AS Naziv FROM dbo.Drzave WHERE DrSifra <> '*' ORDER BY DrNaziv" },
                    new ZelPolje { Kolona = "VrstaMesta", Oznaka = "Vrsta mesta", MaxDuzina = 40 },
                    new ZelPolje { Kolona = "OtvorenaZa", Oznaka = "Otvorena za", MaxDuzina = 10 },
                    new ZelPolje { Kolona = "Vaga", Oznaka = "Vaga", MaxDuzina = 10 },
                    new ZelPolje { Kolona = "Rampa", Oznaka = "Rampa", MaxDuzina = 10 },
                    new ZelPolje { Kolona = "Latitude", Oznaka = "Geografska širina", Tip = ZelTip.Decimalni, Min = -90, Max = 90, Decimala = 7 },
                    new ZelPolje { Kolona = "Longitude", Oznaka = "Geografska dužina", Tip = ZelTip.Decimalni, Min = -180, Max = 180, Decimala = 7 },
                    new ZelPolje { Kolona = "GlavnaStanicaID", Oznaka = "Glavna stanica", Tip = ZelTip.Veza, Siroko = true,
                                   VezaUpit = "SELECT ID, Naziv + ISNULL(N' (' + UIC + N')', N'') AS Naziv FROM dbo.ZelStanice WHERE GlavnaStanicaID IS NULL ORDER BY Naziv",
                                   Napomena = "Za duplikat: stanica pod kojom se vodi isto mesto." },
                    new ZelPolje { Kolona = "Granicna", Oznaka = "Granična", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "GranicniPrelaz", Oznaka = "Granični prelaz", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "AdministrativnaLinija", Oznaka = "Administrativna linija", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "KiM", Oznaka = "KiM", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "Cvor", Oznaka = "Čvor", Tip = ZelTip.DaNe, Podrazumevano = false },
                    Aktivan("Aktivna"),
                    new ZelPolje { Kolona = "Izvor", Oznaka = "Izvor", SamoPrikaz = true, Podrazumevano = "RUCNO" }
                },
                UpitSpiska = "SELECT s.ID, s.Naziv, s.UIC, RTRIM(d.DrNaziv) AS [Država], s.VrstaMesta AS [Vrsta mesta], g.Naziv AS [Glavna stanica], "
                             + "s.Izvor, s.isActive AS [Aktivna] FROM dbo.ZelStanice s LEFT JOIN dbo.Drzave d ON d.DrSifra = s.Drzava "
                             + "LEFT JOIN dbo.ZelStanice g ON g.ID = s.GlavnaStanicaID ORDER BY s.Naziv",
                Provera = ProveraStanice
            };
        }

        // Provere stanice kao u Amtegri (Zel.Validation.*)
        static string ProveraStanice(Dictionary<string, object> v, int? id)
        {
            object lat = v["Latitude"], lon = v["Longitude"];
            if ((lat == DBNull.Value) != (lon == DBNull.Value))
                return "Unesite obe koordinate (širinu i dužinu) ili nijednu.";
            if (lat != DBNull.Value && (Convert.ToDecimal(lat) == 0 || Convert.ToDecimal(lon) == 0))
                return "Geografska širina je od −90 do 90, a dužina od −180 do 180, i nijedna nije 0. Ako položaj nije poznat, ostavite oba polja prazna.";

            string uic = v["UIC"] as string;
            if (uic != null && (uic.Length < 2 || uic.Length > 10 || !uic.All(char.IsDigit)))
                return "UIC šifra ima od 2 do 10 cifara.";

            object glavna = v["GlavnaStanicaID"];
            if (glavna != DBNull.Value)
            {
                int g = Convert.ToInt32(glavna);
                if (id.HasValue && g == id.Value)
                    return "Stanica ne može biti glavna sama sebi.";
                var gl = ZelDb.Tabela("SELECT GlavnaStanicaID FROM dbo.ZelStanice WHERE ID = @G", ZelDb.Param("@G", SqlDbType.Int, g));
                if (gl.Rows.Count == 0)
                    return "Glavna stanica ne postoji.";
                if (gl.Rows[0][0] != DBNull.Value)
                    return "Glavna stanica je i sama duplikat; izaberite njenu glavnu stanicu.";
                if (id.HasValue && Convert.ToInt32(ZelDb.Vrednost("SELECT COUNT(*) FROM dbo.ZelStanice WHERE GlavnaStanicaID = @ID", ZelDb.Param("@ID", SqlDbType.Int, id.Value))) > 0)
                    return "Stanica je glavna za druge stanice i ne može biti duplikat.";
            }

            if (uic != null)
            {
                // Isti UIC sme da ima samo duplikat te stanice (ista glavna stanica ili jedna je glavna drugoj)
                var isti = ZelDb.Tabela("SELECT ID, Naziv, GlavnaStanicaID FROM dbo.ZelStanice WHERE UIC = @UIC AND ID <> @ID",
                    ZelDb.Param("@UIC", SqlDbType.NVarChar, uic), ZelDb.Param("@ID", SqlDbType.Int, id ?? 0));
                int? mojaGlavna = glavna == DBNull.Value ? (int?)null : Convert.ToInt32(glavna);
                foreach (DataRow r in isti.Rows)
                {
                    int drugi = Convert.ToInt32(r["ID"]);
                    int? drugaGlavna = r["GlavnaStanicaID"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["GlavnaStanicaID"]);
                    bool duplikat = mojaGlavna == drugi || (id.HasValue && drugaGlavna == id.Value) || (mojaGlavna.HasValue && drugaGlavna == mojaGlavna);
                    if (!duplikat)
                        return "UIC " + uic + " već ima stanica „" + r["Naziv"] + "“. Isti UIC može imati samo duplikat te stanice (polje Glavna stanica).";
                }
            }
            return null;
        }

        public static ZelSifarnikOpis VezeMreze()
        {
            const string stanice = "SELECT ID, Naziv + ISNULL(N' (' + UIC + N')', N'') AS Naziv FROM dbo.ZelStanice WHERE isActive = 1 ORDER BY Naziv";
            return new ZelSifarnikOpis
            {
                Tabela = "ZelMrezaVeze",
                Naslov = "Veze mreže",
                Polja = {
                    new ZelPolje { Kolona = "StanicaAID", Oznaka = "Stanica A", Tip = ZelTip.Veza, Obavezno = true, VezaUpit = stanice, Siroko = true },
                    new ZelPolje { Kolona = "StanicaBID", Oznaka = "Stanica B", Tip = ZelTip.Veza, Obavezno = true, VezaUpit = stanice, Siroko = true },
                    new ZelPolje { Kolona = "DuzinaKm", Oznaka = "Dužina (km)", Tip = ZelTip.Decimalni, Obavezno = true, Min = 0.001m, Decimala = 3 },
                    new ZelPolje { Kolona = "KmKomercijalno", Oznaka = "Tarifni km", Tip = ZelTip.Decimalni, Min = 0.01m, Decimala = 2 },
                    new ZelPolje { Kolona = "Klasa", Oznaka = "Klasa pruge", MaxDuzina = 10 },
                    new ZelPolje { Kolona = "OsovinskoT", Oznaka = "Osovinsko opterećenje (t)", Tip = ZelTip.Decimalni, Min = 0.1m, Decimala = 1 },
                    new ZelPolje { Kolona = "Vmax", Oznaka = "Vmax (km/h)", Tip = ZelTip.Ceo, Min = 1, Max = 400 },
                    new ZelPolje { Kolona = "MerodavniUspon", Oznaka = "Merodavni uspon (‰)", Tip = ZelTip.Decimalni, Decimala = 2 },
                    new ZelPolje { Kolona = "Elektrificirana", Oznaka = "Elektrificirana", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "Dvokolosecna", Oznaka = "Dvokolosečna", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "KiM", Oznaka = "KiM", Tip = ZelTip.DaNe, Podrazumevano = false },
                    new ZelPolje { Kolona = "isActive", Oznaka = "Aktivna", Tip = ZelTip.DaNe, Podrazumevano = true,
                                   Napomena = "Neaktivna veza se ne koristi za izračun rute." },
                    new ZelPolje { Kolona = "Izvor", Oznaka = "Izvor", SamoPrikaz = true, Podrazumevano = "RUCNO" }
                },
                UpitSpiska = "SELECT v.ID, a.Naziv AS [Stanica A], b.Naziv AS [Stanica B], v.DuzinaKm AS [Dužina km], "
                             + "ISNULL(p.Oznaka + N' ', N'') + ISNULL(p.Naziv, N'') AS Pruga, v.Elektrificirana, v.isActive AS [Aktivna] "
                             + "FROM dbo.ZelMrezaVeze v JOIN dbo.ZelStanice a ON a.ID = v.StanicaAID JOIN dbo.ZelStanice b ON b.ID = v.StanicaBID "
                             + "LEFT JOIN dbo.ZelPruge p ON p.ID = v.PrugaID ORDER BY a.Naziv, b.Naziv",
                Provera = (v, id) =>
                {
                    int a = Convert.ToInt32(v["StanicaAID"]), b = Convert.ToInt32(v["StanicaBID"]);
                    if (a == b)
                        return "Stanice veze moraju biti različite.";
                    int postoji = Convert.ToInt32(ZelDb.Vrednost(
                        "SELECT COUNT(*) FROM dbo.ZelMrezaVeze WHERE ID <> @ID AND ((StanicaAID = @A AND StanicaBID = @B) OR (StanicaAID = @B AND StanicaBID = @A))",
                        ZelDb.Param("@ID", SqlDbType.Int, id ?? 0), ZelDb.Param("@A", SqlDbType.Int, a), ZelDb.Param("@B", SqlDbType.Int, b)));
                    if (postoji > 0)
                        return "Veza između ovih stanica već postoji (mreža važi u oba smera).";
                    return null;
                }
            };
        }
    }
}
