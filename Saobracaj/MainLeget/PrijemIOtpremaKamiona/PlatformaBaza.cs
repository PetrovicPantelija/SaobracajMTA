using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Threading.Tasks;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Podaci vozila i vozača kontejnera (IzvozKonacna). DBNull ostaje DBNull.
    internal class VoziloVrednosti
    {
        public object Vozac = DBNull.Value;
        public object Vozilo = DBNull.Value;
        public object BrojLK = DBNull.Value;
        public object BrojTelefona = DBNull.Value;

        public bool IstoKao(VoziloVrednosti d)
        {
            return PregledacBaza.Isto(Vozac, d.Vozac)
                && PregledacBaza.Isto(Vozilo, d.Vozilo)
                && PregledacBaza.Isto(BrojLK, d.BrojLK)
                && PregledacBaza.Isto(BrojTelefona, d.BrojTelefona);
        }
    }

    // Platforma (ZadatakPlatforma.docx): kapija (poništavanje, evidencija o izmeni vozila), vaga i dokumenta kontejnera.
    // Skripta: Platforma_Kapija_Vozilo_2026_12.sql (tabela RadniNalogInterniNoviVozac).
    // Mrežni folderi su ispod korena firme (Putanje.Dokumenta, za Leget \\192.168.150.110\Leget\).
    internal static class PlatformaBaza
    {
        static string Konekcija { get { return Saobracaj.Sifarnici.frmLogovanje.connectionString; } }
        static string Korisnik { get { return Saobracaj.Sifarnici.frmLogovanje.user; } }

        static void Dodaj(SqlCommand cmd, string ime, SqlDbType tip, object vrednost)
        {
            cmd.Parameters.Add(ime, tip).Value = vrednost ?? DBNull.Value;
        }

        static DataTable Tabela(string upit, int komNalID)
        {
            var dt = new DataTable();
            using (var con = new SqlConnection(Konekcija))
            using (var da = new SqlDataAdapter(upit, con))
            {
                Dodaj(da.SelectCommand, "@KomNalID", SqlDbType.Int, komNalID);
                da.Fill(dt);
            }
            return dt;
        }

        static object Skalar(string upit, string parametar, int vrednost)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(upit, con))
            {
                Dodaj(cmd, parametar, SqlDbType.Int, vrednost);
                con.Open();
                return cmd.ExecuteScalar();
            }
        }

        #region Mrežni folderi

        static readonly HashSet<string> EkstenzijeSlika = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

        static string KorenFirme()
        {
            return Saobracaj.Administracija.Podesavanja.Putanja("Putanje.Dokumenta");
        }

        // Fotografije pregledača: <koren>\Pregledac\<tara|plomba|kontejner>\<KontID>
        internal static string FolderFotografija()
        {
            return Path.Combine(KorenFirme(), "Pregledac");
        }

        // Skenirana dokumenta kontejnera: <koren>\Dokumenta\<KontID>
        internal static string FolderDokumenata()
        {
            return Path.Combine(KorenFirme(), "Dokumenta");
        }

        // Provera 5: prva pronađena fotografija kontejnera (sa podfolderima), null ako je nema.
        // Baca izuzetak kad lokacija nije dostupna ili ne odgovara, jer tada provera nije pouzdana.
        internal static string PrvaFotografija(int kontID)
        {
            string koren = FolderFotografija();
            Task<string> zadatak = Task.Run(() => TraziFotografiju(koren, kontID));
            bool zavrseno;
            try
            {
                zavrseno = zadatak.Wait(TimeSpan.FromSeconds(30));
            }
            catch (AggregateException)
            {
                zavrseno = true;   // greška se baca ispod, bez omotača
            }
            if (!zavrseno)
                throw new TimeoutException("Mrežna lokacija " + koren + " ne odgovara.");
            return zadatak.GetAwaiter().GetResult();
        }

        static string TraziFotografiju(string koren, int kontID)
        {
            // Prijava na deljeni folder (Mreza.Korisnik/Lozinka iz Podešavanja), kao frmPregledacSlike; baca IOException sa porukom
            Saobracaj.Administracija.MrezniFolder.Povezi(koren);
            if (!Directory.Exists(koren))
                throw new DirectoryNotFoundException("Mrežna lokacija " + koren + " nije dostupna.");

            // Folderi po vrsti fotografije (tara, plomba, kontejner); u svakom je folder sa ID-jem kontejnera
            foreach (string vrsta in Directory.GetDirectories(koren))
            {
                string folder = Path.Combine(vrsta, kontID.ToString());
                if (!Directory.Exists(folder))
                    continue;
                foreach (string fajl in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                    if (EkstenzijeSlika.Contains(Path.GetExtension(fajl)))
                        return fajl;
            }
            return null;
        }

        #endregion

        #region Zadatak 1: poništavanje kapije

        // Provere 1-4 iz baze. Vraća razlog zbog kog kapija ne sme da se poništi, null ako sme.
        // U transakciji zaključava potvrdu naloga do kraja transakcije.
        static string RazlogIzBaze(SqlConnection con, SqlTransaction tx, int komNalID, int kontID, bool izvozni)
        {
            string zakljucaj = tx == null ? "" : " WITH (UPDLOCK, HOLDLOCK)";
            using (var cmd = new SqlCommand(
                "DECLARE @Nepravilnosti int = 0; " +
                "IF OBJECT_ID('dbo.RadniNalogInterniNepravilnosti', 'U') IS NOT NULL " +
                "    SELECT @Nepravilnosti = COUNT(*) FROM dbo.RadniNalogInterniNepravilnosti WHERE IDUsluga = @KomNalID AND Ponisten = 0; " +
                "SELECT " +
                " (SELECT COUNT(*) FROM RadniNalogInterniPotvrda" + zakljucaj + " WHERE IDNaloga = @KomNalID) AS Potvrda, " +
                " (SELECT ISNULL(MAX(CAST(ISNULL(Pregledac, 0) AS int)), 0) FROM RadniNalogInterniPotvrda WHERE IDNaloga = @KomNalID) AS Pregledac, " +
                " @Nepravilnosti AS Nepravilnosti, " +
                " (SELECT ISNULL(MAX(CAST(ISNULL(CIR, 0) AS int)), 0) FROM RadniNalogInterniPotvrda WHERE IDNaloga = @KomNalID) AS CIR, " +
                " (SELECT COUNT(*) FROM RadniNalogInterniPotvrda WHERE IDNaloga = @KomNalID AND DodatnaUsluga = 1) AS DodatnaUsluga, " +
                // Dodatne usluge koje Pregledač upisuje imaju svoj nalog (IDNaloga nije KomNalID), vezan za kontejner
                " CASE WHEN @Izvozni = 1 THEN (SELECT COUNT(*) FROM IzvozKonacnaVrstaManipulacije m " +
                "   JOIN RadniNalogInterni r ON r.KonkretaIDUsluge = m.ID AND r.IDManipulacijaJed = m.IDVrstaManipulacije " +
                "   JOIN RadniNalogInterniPotvrda p ON p.IDNaloga = r.ID AND p.DodatnaUsluga = 1 " +
                "   WHERE m.IDNadredjena = @KontID AND r.ID <> @KomNalID) ELSE 0 END AS DodatneKontejnera", con, tx))
            {
                Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                Dodaj(cmd, "@Izvozni", SqlDbType.Bit, izvozni);
                using (var dr = cmd.ExecuteReader())
                {
                    dr.Read();
                    if (Convert.ToInt32(dr["Potvrda"]) == 0)
                        return "Usluga " + komNalID + " nema potvrdu naloga (RadniNalogInterniPotvrda).";
                    int pregledac = Convert.ToInt32(dr["Pregledac"]);
                    if (pregledac > 0)
                        return "Pregledač je započeo ili završio pregled za uslugu " + komNalID + " (status pregledača " + pregledac + ").";
                    int nepravilnosti = Convert.ToInt32(dr["Nepravilnosti"]);
                    if (nepravilnosti > 0)
                        return "Za uslugu " + komNalID + " postoji aktivna evidencija o nepravilnosti (" + nepravilnosti + ").";
                    if (Convert.ToInt32(dr["CIR"]) > 0)
                        return "Za uslugu " + komNalID + " je potreban CIR (aktivirana je opcija Izradi CIR).";
                    if (Convert.ToInt32(dr["DodatnaUsluga"]) > 0)
                        return "Za uslugu " + komNalID + " su evidentirane dodatne usluge.";
                    int dodatne = Convert.ToInt32(dr["DodatneKontejnera"]);
                    if (dodatne > 0)
                        return "Za kontejner su evidentirane dodatne usluge (" + dodatne + ").";
                    return null;
                }
            }
        }

        internal static string RazlogIzBaze(int komNalID, int kontID, bool izvozni)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                return RazlogIzBaze(con, null, komNalID, kontID, izvozni);
            }
        }

        // Poništavanje u jednoj transakciji: provere 1-4 se ponavljaju pod zaključavanjem, pa oba UPDATE-a.
        // Ako provera ne prođe, ništa se ne menja i baca se izuzetak sa razlogom.
        internal static void PonistiKapiju(int komNalID, int kontID, bool izvozni)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    string razlog = RazlogIzBaze(con, tx, komNalID, kontID, izvozni);
                    if (razlog != null)
                        throw new InvalidOperationException(razlog);

                    using (var cmd = new SqlCommand(
                        "UPDATE RNPrijemPlatforme SET VizuelniPotreban = 0 WHERE NalogID = @KomNalID; " +
                        "UPDATE RadniNalogInterniPotvrda SET KapijaUlaz = 0 WHERE IDNaloga = @KomNalID;", con, tx))
                    {
                        Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        #endregion

        #region Zadatak 1: evidencija o izmeni vozila

        internal const string IzvestajIzmeneVozila = "Saobracaj.Izvestaji.rptEvidencijaIzmeneVozila.rdlc";

        static VoziloVrednosti Procitaj(IDataRecord dr)
        {
            return new VoziloVrednosti
            {
                Vozac = dr["Vozac"],
                Vozilo = dr["Vozilo"],
                BrojLK = dr["BrojLK"],
                BrojTelefona = dr["BrojTelefona"]
            };
        }

        static void DodajVozilo(SqlCommand cmd, VoziloVrednosti v)
        {
            Dodaj(cmd, "@Vozac", SqlDbType.NVarChar, v.Vozac);
            Dodaj(cmd, "@Vozilo", SqlDbType.NVarChar, v.Vozilo);
            Dodaj(cmd, "@BrojLK", SqlDbType.NVarChar, v.BrojLK);
            Dodaj(cmd, "@BrojTelefona", SqlDbType.NVarChar, v.BrojTelefona);
        }

        internal static VoziloVrednosti UcitajVozilo(int kontID)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                return UcitajVozilo(con, null, kontID);
            }
        }

        static VoziloVrednosti UcitajVozilo(SqlConnection con, SqlTransaction tx, int kontID)
        {
            string upit = "SELECT Vozac, Vozilo, BrojLK, BrojTelefona FROM IzvozKonacna" +
                (tx == null ? "" : " WITH (UPDLOCK, ROWLOCK)") + " WHERE ID = @KontID";
            using (var cmd = new SqlCommand(upit, con, tx))
            {
                Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                using (var dr = cmd.ExecuteReader())
                    return dr.Read() ? Procitaj(dr) : null;
            }
        }

        // Najveća dužina kolona vozila u IzvozKonacna (za MaxLength polja); -1 = max
        internal static Dictionary<string, int> DuzineVozila()
        {
            var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH FROM INFORMATION_SCHEMA.COLUMNS " +
                "WHERE TABLE_NAME = 'IzvozKonacna' AND COLUMN_NAME IN ('Vozac', 'Vozilo', 'BrojLK', 'BrojTelefona') " +
                "AND CHARACTER_MAXIMUM_LENGTH IS NOT NULL", con))
            {
                con.Open();
                using (var dr = cmd.ExecuteReader())
                    while (dr.Read())
                        d[dr.GetString(0)] = Convert.ToInt32(dr[1]);
            }
            return d;
        }

        // Snimi: prethodne vrednosti iz IzvozKonacna u RadniNalogInterniNoviVozac, pa nove u IzvozKonacna.
        // Vraća ID zapisa (evidencija broj). Ako su podaci u međuvremenu izmenjeni, ništa ne upisuje.
        internal static int SnimiIzmenuVozila(int kontID, int komNalID, VoziloVrednosti stare, VoziloVrednosti nove)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    var trenutne = UcitajVozilo(con, tx, kontID);
                    if (trenutne == null)
                        throw new InvalidOperationException("Kontejner " + kontID + " više ne postoji u izvozu.");
                    if (!trenutne.IstoKao(stare))
                        throw new InvalidOperationException("Podaci vozila su izmenjeni posle otvaranja forme. Zatvorite formu i otvorite je ponovo.");

                    int id;
                    using (var cmd = new SqlCommand(
                        "INSERT INTO RadniNalogInterniNoviVozac (IDUsluga, Vozac, Vozilo, BrojLK, BrojTelefona, Izmenio, DatumIzmene) " +
                        "SELECT @IDUsluga, Vozac, Vozilo, BrojLK, BrojTelefona, @Izmenio, GETDATE() FROM IzvozKonacna WHERE ID = @KontID; " +
                        "SELECT CAST(SCOPE_IDENTITY() AS int);", con, tx))
                    {
                        Dodaj(cmd, "@IDUsluga", SqlDbType.Int, komNalID);
                        Dodaj(cmd, "@Izmenio", SqlDbType.NVarChar, Korisnik);
                        Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var cmd = new SqlCommand(
                        "UPDATE IzvozKonacna SET Vozac = @Vozac, Vozilo = @Vozilo, BrojLK = @BrojLK, BrojTelefona = @BrojTelefona WHERE ID = @KontID", con, tx))
                    {
                        DodajVozilo(cmd, nove);
                        Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return id;
                }
            }
        }

        // Evidencije naloga, najnovija prva. Upisane vrednosti su podaci pre izmene.
        internal static DataTable IzmeneVozila(int komNalID)
        {
            return Tabela(
                "SELECT ID AS [Evidencija broj], DatumIzmene AS [Datum izmene], Izmenio, " +
                "Vozilo AS [Vozilo pre izmene], Vozac AS [Vozač pre izmene], BrojLK AS [Broj LK pre izmene], BrojTelefona AS [Telefon pre izmene] " +
                "FROM RadniNalogInterniNoviVozac WHERE IDUsluga = @KomNalID ORDER BY ID DESC", komNalID);
        }

        internal static DataTable TabelaIzmeneVozila()
        {
            var dt = new DataTable("Podaci");
            dt.Columns.Add("Firma");
            dt.Columns.Add("Logo", typeof(byte[]));
            foreach (string k in new[] { "Broj", "Lokacija", "Datum",
                "StaroVozilo", "StariVozac", "StariLK", "StariTelefon",
                "NovoVozilo", "NoviVozac", "NoviLK", "NoviTelefon" })
                dt.Columns.Add(k);
            return dt;
        }

        // Podaci za izveštaj „Evidencija o izmeni vozila“: stari podatak = izabrani zapis,
        // tačan podatak = sledeći zapis istog naloga, a ako ga nema, aktuelne vrednosti iz IzvozKonacna.
        internal static DataTable IzvestajIzmene(int idZapisa, int kontID)
        {
            DataTable dt = TabelaIzmeneVozila();
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                VoziloVrednosti stare;
                int komNalID;
                DateTime datum;
                using (var cmd = new SqlCommand(
                    "SELECT IDUsluga, DatumIzmene, Vozac, Vozilo, BrojLK, BrojTelefona FROM RadniNalogInterniNoviVozac WHERE ID = @ID", con))
                {
                    Dodaj(cmd, "@ID", SqlDbType.Int, idZapisa);
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (!dr.Read())
                            throw new InvalidOperationException("Evidencija broj " + idZapisa + " ne postoji.");
                        komNalID = Convert.ToInt32(dr["IDUsluga"]);
                        datum = Convert.ToDateTime(dr["DatumIzmene"]);
                        stare = Procitaj(dr);
                    }
                }

                VoziloVrednosti tacne = null;
                using (var cmd = new SqlCommand(
                    "SELECT TOP 1 Vozac, Vozilo, BrojLK, BrojTelefona FROM RadniNalogInterniNoviVozac " +
                    "WHERE IDUsluga = @KomNalID AND ID > @ID ORDER BY ID", con))
                {
                    Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                    Dodaj(cmd, "@ID", SqlDbType.Int, idZapisa);
                    using (var dr = cmd.ExecuteReader())
                        if (dr.Read())
                            tacne = Procitaj(dr);
                }
                if (tacne == null)
                    tacne = UcitajVozilo(con, null, kontID) ?? new VoziloVrednosti();

                dt.Rows.Add(PregledacIzvestaji.NazivFirme(), PregledacIzvestaji.Logo(),
                    idZapisa.ToString(), PregledacIzvestaji.Lokacija(), datum.ToString("dd.MM.yyyy. HH:mm"),
                    Convert.ToString(stare.Vozilo), Convert.ToString(stare.Vozac),
                    Convert.ToString(stare.BrojLK), Convert.ToString(stare.BrojTelefona),
                    Convert.ToString(tacne.Vozilo), Convert.ToString(tacne.Vozac),
                    Convert.ToString(tacne.BrojLK), Convert.ToString(tacne.BrojTelefona));
            }
            return dt;
        }

        #endregion

        #region Zadatak 2: vaga

        // RadniNalogInterniPotvrda.Vaganje naloga; null ako potvrde nema
        internal static int? StatusVaganja(int komNalID)
        {
            object o = Skalar("SELECT MAX(CAST(ISNULL(Vaganje, 0) AS int)) FROM RadniNalogInterniPotvrda WHERE IDNaloga = @KomNalID",
                "@KomNalID", komNalID);
            return o == null || o == DBNull.Value ? (int?)null : Convert.ToInt32(o);
        }

        // Potvrda vaganja: Vaganje = 2. Vraća broj izmenjenih redova (0 = već potvrđeno ili nema potvrde).
        internal static int PotvrdiVaganje(int komNalID)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(
                "UPDATE RadniNalogInterniPotvrda SET Vaganje = 2 WHERE IDNaloga = @KomNalID AND ISNULL(Vaganje, 0) <> 2", con))
            {
                Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        // Poslednje merenje kontejnera (Vaganje.ID, kao u formi Vaganje), 0 ako merenja nema
        internal static int PoslednjeVaganje(int kontID)
        {
            object o = Skalar("SELECT TOP 1 ID FROM Vaganje WHERE IzvozKonacnaID = @KontID ORDER BY ID DESC", "@KontID", kontID);
            return o == null || o == DBNull.Value ? 0 : Convert.ToInt32(o);
        }

        // Cerada (IzvozKonacna.Cirada = 2) bira VaganjeRptCirada.rdlc, kao u formi Vaganje
        internal static bool Cerada(int kontID)
        {
            object o = Skalar("SELECT Cirada FROM IzvozKonacna WHERE ID = @KontID", "@KontID", kontID);
            return Convert.ToString(o) == "2";
        }

        #endregion
    }
}
