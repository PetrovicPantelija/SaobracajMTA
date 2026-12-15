using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms;
using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Mreža i stanice (Amtegra ZelMrezaHome, 093): pregled mreže na karti i ruta između dve stanice. Samo pregled:
    // stanice i veze se menjaju u šifarnicima Stanice i Veze mreže. Zatvori iz telegrama i alternative dolaze uz Telegrame.
    public class frmZelMreza : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        ZelMrezaPodaci mreza = new ZelMrezaPodaci();
        ZelRuta ruta;
        ZelRuteRezultat rezultat;
        int izabrana;
        System.Collections.Generic.List<ZelZatvorNaMapi> zatvori = new System.Collections.Generic.List<ZelZatvorNaMapi>();
        ComboBox cboOd, cboDo;
        TextBox txtOsovinsko, txtPolazak;
        DateTimePicker dtpDan;
        CheckBox chkElektro, chkKiM, chkSve, chkBezTelegrama, chkAlternative, chkZatvori;
        FlowLayoutPanel pnlRute;
        GMapOverlay slojZatvori;
        Button btnIzracunaj, btnOsvezi;
        Label lblRezultat, lblNaslov;
        DataGridView dgv;
        GMapControl mapa;
        GMapOverlay slojVeze, slojStanice, slojRuta;

        public frmZelMreza()
        {
            Text = "Mreža i stanice";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 700);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            ThemeHelper.SirinaPoTekstu(btnIzracunaj);
            Load += (s, e) => Ucitaj();
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Ruta između dve stanice", AutoSize = true };
            var naslov = lblNaslov;
            traka.Controls.Add(btnOsvezi);
            traka.Controls.Add(naslov);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            ThemeHelper.PoredjajLevo(traka, btnOsvezi);
            naslov.Location = new Point(btnOsvezi.Right + 24, 12);

            var unos = new Panel { Dock = DockStyle.Top, Height = 128, Padding = new Padding(20, 8, 20, 0) };
            Func<string, int, Label> oznaka = (t, x) => { var l = new Label { Text = t, AutoSize = true, Location = new Point(x, 8) }; unos.Controls.Add(l); return l; };
            oznaka("Od stanice *", 20);
            cboOd = NovaStanica(20);
            oznaka("Do stanice *", 300);
            cboDo = NovaStanica(300);
            oznaka("Osovinsko opterećenje (t)", 580);
            txtOsovinsko = new TextBox { Location = new Point(580, 28), Width = 150, TextAlign = HorizontalAlignment.Right };
            unos.Controls.Add(cboOd); unos.Controls.Add(cboDo); unos.Controls.Add(txtOsovinsko);
            chkElektro = new CheckBox { Text = "Električna vuča", AutoSize = true, Location = new Point(750, 14) };
            chkKiM = new CheckBox { Text = "Sa KiM", AutoSize = true, Location = new Point(750, 40) };
            chkSve = new CheckBox { Text = "Prikaži sve stanice", AutoSize = true, Location = new Point(880, 14), Checked = true };
            btnIzracunaj = new Button { Text = "Izračunaj rutu", Height = 32, Tag = "primary", Location = new Point(880, 34) };
            unos.Controls.AddRange(new Control[] { chkElektro, chkKiM, chkSve, btnIzracunaj });
            // Telegrami (Patch 100): dan i vreme polaska, bez telegrama, alternative, telegrami na karti
            var l1 = new Label { Text = "Dan polaska", AutoSize = true, Location = new Point(20, 64) }; unos.Controls.Add(l1);
            dtpDan = new DateTimePicker { Location = new Point(20, 84), Width = 130, Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy." };
            var l2 = new Label { Text = "Vreme polaska", AutoSize = true, Location = new Point(170, 64) }; unos.Controls.Add(l2);
            txtPolazak = new TextBox { Location = new Point(170, 84), Width = 80, MaxLength = 5 };
            var l3 = new Label { Text = "Zatvori se gledaju od polaska narednih 6 h; bez vremena ceo dan.", AutoSize = true, Location = new Point(260, 88), ForeColor = SavaTheme.Label };
            unos.Controls.Add(l3);
            chkBezTelegrama = new CheckBox { Text = "Bez telegrama", AutoSize = true, Location = new Point(750, 70) };
            chkAlternative = new CheckBox { Text = "Alternative", AutoSize = true, Location = new Point(750, 96) };
            chkZatvori = new CheckBox { Text = "Telegrami na karti", AutoSize = true, Location = new Point(880, 82), Checked = true };
            unos.Controls.AddRange(new Control[] { dtpDan, txtPolazak, chkBezTelegrama, chkAlternative, chkZatvori });
            chkBezTelegrama.CheckedChanged += (s, e) => { dtpDan.Enabled = txtPolazak.Enabled = !chkBezTelegrama.Checked; };
            chkZatvori.CheckedChanged += (s, e) => { slojZatvori.IsVisibile = chkZatvori.Checked; mapa.Refresh(); };
            pnlRute = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 0, Padding = new Padding(16, 2, 20, 2), WrapContents = false };

            lblRezultat = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 0, Padding = new Padding(20, 4, 20, 4) };

            var podela = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6 };
            mapa = new GMapControl
            {
                Dock = DockStyle.Fill,
                MapProvider = OpenStreetMapProvider.Instance,
                MinZoom = 4, MaxZoom = 17, Zoom = 7,
                Position = new PointLatLng(44.0, 20.9),
                DragButton = MouseButtons.Left,
                ShowCenter = false,
                CanDragMap = true,
                MarkersEnabled = true
            };
            slojVeze = new GMapOverlay("veze"); slojStanice = new GMapOverlay("stanice"); slojRuta = new GMapOverlay("ruta"); slojZatvori = new GMapOverlay("zatvori");
            mapa.Overlays.Add(slojVeze); mapa.Overlays.Add(slojZatvori); mapa.Overlays.Add(slojStanice); mapa.Overlays.Add(slojRuta);
            podela.Panel1.Controls.Add(mapa);

            dgv = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            podela.Panel2.Controls.Add(dgv);
            podela.Panel2.Padding = new Padding(8, 8, 20, 12);

            Controls.Add(podela);
            Controls.Add(lblRezultat);
            Controls.Add(pnlRute);
            Controls.Add(unos);
            Controls.Add(traka);
            Shown += (s, e) => { try { podela.SplitterDistance = (int)(podela.Width * 0.62); } catch { } };

            btnOsvezi.Click += (s, e) => Ucitaj();
            btnIzracunaj.Click += (s, e) => Izracunaj();
            chkSve.CheckedChanged += (s, e) => slojStanice.IsVisibile = chkSve.Checked;
            dgv.SelectionChanged += (s, e) => CentrirajNaStanicu();
        }

        private ComboBox NovaStanica(int x)
        {
            // pretraga dok se kuca: jedna lista, poređana po poklapanju (ugrađeni AutoComplete otvara drugu listu preko nje)
            var cb = new ComboBox { Location = new Point(x, 28), Width = 260, DropDownStyle = ComboBoxStyle.DropDown };
            Saobracaj.Pomocni.ComboPretraga.Ukljuci(cb);
            return cb;
        }

        private void Ucitaj()
        {
            try
            {
                // Podloga karte (OpenStreetMap) traži TLS 1.2
                System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
                GMapProvider.UserAgent = "SaobracajMTA";
                GMaps.Instance.Mode = AccessMode.ServerAndCache;
                mreza = ZelMrezaPodaci.Ucitaj();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Mreža nije učitana: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var aktivne = mreza.Stanice.Where(s => s.Aktivna).OrderBy(s => s.Naziv, StringComparer.Create(Sr, true))
                .Select(s => new ZelIzbor(s.Id.ToString(CultureInfo.InvariantCulture), s.Naziv + (s.UIC != null ? " (" + s.UIC + ")" : ""))).ToArray();
            foreach (var cb in new[] { cboOd, cboDo })
            {
                object staro = cb.SelectedItem;
                cb.Items.Clear();
                cb.Items.AddRange(aktivne);
                if (staro != null) cb.SelectedItem = aktivne.FirstOrDefault(a => a.Vrednost == ((ZelIzbor)staro).Vrednost);
            }
            CrtajMrezu();
            CrtajZatvore();
        }

        // Zatvori i upozorenja na karti (sada, kasnije danas, naredna 3 dana): puna linija = u toku, crtice = kasnije danas,
        // tačke = naredna 3 dana; deblja linija je zatvor, tanja upozorenje; romb je telegram u stanici (Amtegra Zel.Closure.Legend)
        private void CrtajZatvore()
        {
            slojZatvori.Routes.Clear(); slojZatvori.Markers.Clear();
            try
            {
                var sada = DateTime.Now;
                zatvori = ZelTelegramiPravila.NaMapi(mreza, ZelTelegramiPodaci.Ucitaj(sada, sada.Date.AddDays(1 + ZelTelegramiPravila.DanaUnapred)), sada);
            }
            catch (Exception ex)
            {
                zatvori = new List<ZelZatvorNaMapi>();
                MessageBox.Show("Telegrami za kartu nisu učitani: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            var poId = mreza.Stanice.ToDictionary(s => s.Id);
            var veze = mreza.Veze.ToDictionary(v => v.Id);
            foreach (var z in zatvori)
            {
                var boja = z.Zatvor ? Color.FromArgb(220, 200, 30, 30) : Color.FromArgb(220, 230, 140, 0);
                string opis = ZelTelegramiPravila.NazivNivoa(z.Nivo) + ": telegram " + string.Join(", ", z.Telegrami);
                if (z.VezaID.HasValue)
                {
                    ZelMrezaStanica a, b;
                    var v = veze[z.VezaID.Value];
                    if (!poId.TryGetValue(v.A, out a) || !poId.TryGetValue(v.B, out b) || !a.Lat.HasValue || !b.Lat.HasValue) continue;
                    var olovka = new Pen(boja, z.Zatvor ? 6f : 3f)
                    {
                        DashStyle = z.Nivo == 0 ? System.Drawing.Drawing2D.DashStyle.Solid : z.Nivo == 1 ? System.Drawing.Drawing2D.DashStyle.Dash : System.Drawing.Drawing2D.DashStyle.Dot
                    };
                    slojZatvori.Routes.Add(new GMapRoute(new List<PointLatLng> { new PointLatLng(a.Lat.Value, a.Lon.Value), new PointLatLng(b.Lat.Value, b.Lon.Value) }, opis) { Stroke = olovka });
                }
                else if (z.StanicaID.HasValue)
                {
                    ZelMrezaStanica s;
                    if (!poId.TryGetValue(z.StanicaID.Value, out s) || !s.Lat.HasValue) continue;
                    slojZatvori.Markers.Add(new ZelRombTelegrama(new PointLatLng(s.Lat.Value, s.Lon.Value), boja) { ToolTipText = s.Naziv + " – " + opis, ToolTipMode = MarkerTooltipMode.OnMouseOver });
                }
            }
            slojZatvori.IsVisibile = chkZatvori.Checked;
            mapa.Refresh();
        }

        private void CrtajMrezu()
        {
            slojVeze.Routes.Clear(); slojStanice.Markers.Clear(); slojRuta.Routes.Clear(); slojRuta.Markers.Clear();
            var poId = mreza.Stanice.ToDictionary(s => s.Id);
            var siva = new Pen(Color.FromArgb(150, 110, 120, 135), 2f);
            var crvena = new Pen(Color.FromArgb(160, 190, 60, 50), 2f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
            foreach (var v in mreza.Veze)
            {
                ZelMrezaStanica a, b;
                if (!poId.TryGetValue(v.A, out a) || !poId.TryGetValue(v.B, out b) || !a.Lat.HasValue || !b.Lat.HasValue) continue;
                var linija = new GMapRoute(new List<PointLatLng> { new PointLatLng(a.Lat.Value, a.Lon.Value), new PointLatLng(b.Lat.Value, b.Lon.Value) }, "v" + v.Id)
                {
                    Stroke = v.Aktivna ? siva : crvena
                };
                slojVeze.Routes.Add(linija);
            }
            foreach (var s in mreza.Stanice.Where(x => x.Lat.HasValue && x.Aktivna))
                slojStanice.Markers.Add(new ZelTackaStanice(new PointLatLng(s.Lat.Value, s.Lon.Value), s.Granicna ? Color.FromArgb(190, 120, 20) : SavaTheme.Night, 6)
                {
                    ToolTipText = s.Naziv + (s.UIC != null ? " (" + s.UIC + ")" : ""), ToolTipMode = MarkerTooltipMode.OnMouseOver
                });
            slojStanice.IsVisibile = chkSve.Checked;
            mapa.Refresh();
        }

        private int? Izabrana(ComboBox cb)
        {
            var i = cb.SelectedItem as ZelIzbor;
            if (i == null || !string.Equals(cb.Text.Trim(), i.Tekst, StringComparison.CurrentCultureIgnoreCase)) return null;
            return int.Parse(i.Vrednost, CultureInfo.InvariantCulture);
        }

        private void Izracunaj()
        {
            int? od = Izabrana(cboOd), @do = Izabrana(cboDo);
            if (!od.HasValue || !@do.HasValue)
            {
                MessageBox.Show("Izaberite polaznu i odredišnu stanicu sa liste.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            decimal? osovinsko = null;
            if (txtOsovinsko.Text.Trim() != "")
            {
                decimal d;
                if (!decimal.TryParse(txtOsovinsko.Text.Trim().Replace('.', ','), NumberStyles.Number, Sr, out d) || d <= 0)
                {
                    MessageBox.Show("Osovinsko opterećenje: unesite broj veći od nule.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                osovinsko = d;
            }

            TimeSpan? polazak = null;
            if (!chkBezTelegrama.Checked && txtPolazak.Text.Trim() != "")
            {
                TimeSpan p;
                if (!TimeSpan.TryParseExact(txtPolazak.Text.Trim(), new[] { @"h\:mm", @"hh\:mm", "hhmm", "hmm" }, CultureInfo.InvariantCulture, out p) || p.TotalHours >= 24)
                {
                    MessageBox.Show("Vreme polaska unesite u obliku hh:mm.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                polazak = p;
            }

            var zahtev = new ZelRutaZahtev
            {
                OdID = od.Value, DoID = @do.Value, ElektricnaVuca = chkElektro.Checked, SaKiM = chkKiM.Checked, OsovinskoT = osovinsko,
                Datum = dtpDan.Value.Date, Polazak = polazak, BezTelegrama = chkBezTelegrama.Checked, Alternative = chkAlternative.Checked
            };
            try
            {
                ZelTelegramiPodaci podaci = new ZelTelegramiPodaci();
                if (!zahtev.BezTelegrama)
                {
                    DateTime a, b;
                    ZelTelegramiPravila.Prozor(zahtev.Datum.Value, zahtev.Polazak, out a, out b);
                    podaci = ZelTelegramiPodaci.Ucitaj(a, b);
                }
                rezultat = ZelRutiranjeZastoji.Izracunaj(mreza, podaci, zahtev);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ruta nije izračunata: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Dugmad za izbor rute kad ima alternativa
            pnlRute.Controls.Clear();
            if (rezultat.Rute.Count > 1)
            {
                for (int i = 0; i < rezultat.Rute.Count; i++)
                {
                    int indeks = i;
                    var b = new Button { Text = "Ruta " + (i + 1) + ": " + rezultat.Rute[i].UkupnoKm.ToString("N1", Sr) + " km", Height = 30, AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
                    b.Click += (s, e) => IzaberiRutu(indeks);
                    pnlRute.Controls.Add(b);
                }
                ThemeHelper.Apply(pnlRute);
                pnlRute.Height = 36;
            }
            else pnlRute.Height = 0;
            IzaberiRutu(0);
        }

        private void IzaberiRutu(int indeks)
        {
            izabrana = indeks;
            ruta = rezultat.Rute.Count > indeks ? rezultat.Rute[indeks] : ZelRuta.Nema();
            for (int i = 0; i < pnlRute.Controls.Count; i++)
                pnlRute.Controls[i].Font = new Font(pnlRute.Controls[i].Font, i == indeks ? FontStyle.Bold : FontStyle.Regular);
            PrikaziRutu();
        }

        private void PrikaziRutu()
        {
            slojRuta.Routes.Clear(); slojRuta.Markers.Clear();
            var tekst = new List<string>();
            if (!ruta.Pronadjena)
            {
                tekst.Add("Ruta nije pronađena.");
                dgv.DataSource = null;
            }
            else
            {
                tekst.Add(string.Format(Sr, "Ukupno {0:N3} km (elektrificirano {1:N3} km, ostalo {2:N3} km), {3} stanica.", ruta.UkupnoKm, ruta.KmElektro, ruta.KmNeelektro, ruta.Stanice.Count));
                tekst.Add(ZelRutiranje.Opis(ruta, mreza));
                if (ruta.NajmanjiVmax.HasValue) tekst.Add("Najmanja dozvoljena brzina na ruti: " + ruta.NajmanjiVmax + " km/h.");
                if (ruta.KmPoKategoriji.Count > 0)
                    tekst.Add("Po kategoriji pruge: " + string.Join(" · ", ruta.KmPoKategoriji.OrderBy(x => "MRLP-".IndexOf(x.Key))
                        .Select(x => ZelRutiranje.NazivKategorije(x.Key) + " " + x.Value.ToString("N3", Sr) + " km")));

                var poId = mreza.Stanice.ToDictionary(s => s.Id);
                var veze = mreza.Veze.ToDictionary(v => v.Id);
                var dt = new DataTable();
                dt.Columns.Add("RB", typeof(int)); dt.Columns.Add("Naziv"); dt.Columns.Add("UIC");
                dt.Columns.Add("Km od polaska", typeof(decimal)); dt.Columns.Add("Granična", typeof(bool)); dt.Columns.Add("ID", typeof(int));
                decimal km = 0;
                var tacke = new List<PointLatLng>();
                for (int i = 0; i < ruta.Stanice.Count; i++)
                {
                    if (i > 0) km += veze[ruta.Veze[i - 1]].Km;
                    var s = poId[ruta.Stanice[i]];
                    dt.Rows.Add(i + 1, s.Naziv, s.UIC, km, s.Granicna, s.Id);
                    if (s.Lat.HasValue) tacke.Add(new PointLatLng(s.Lat.Value, s.Lon.Value));
                }
                dgv.DataSource = dt;
                dgv.Columns["ID"].Visible = false;
                dgv.Columns["Km od polaska"].DefaultCellStyle.Format = "N3";
                dgv.Columns["Km od polaska"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

                if (tacke.Count > 1)
                {
                    slojRuta.Routes.Add(new GMapRoute(tacke, "ruta") { Stroke = new Pen(Color.FromArgb(220, SavaTheme.Primary), 5f) });
                    slojRuta.Markers.Add(new ZelTackaStanice(tacke[0], Color.FromArgb(30, 140, 60), 12) { ToolTipText = poId[ruta.Stanice[0]].Naziv, ToolTipMode = MarkerTooltipMode.Always });
                    slojRuta.Markers.Add(new ZelTackaStanice(tacke[tacke.Count - 1], Color.FromArgb(190, 40, 40), 12) { ToolTipText = poId[ruta.Stanice[ruta.Stanice.Count - 1]].Naziv, ToolTipMode = MarkerTooltipMode.Always });
                    mapa.ZoomAndCenterRoutes("ruta");
                }
                if (tacke.Count < ruta.Stanice.Count)
                    tekst.Add("Neke stanice na ruti nemaju koordinate, pa se na karti ne vide.");

                // Telegrami: okvir, obilazak zatvora, zastoji i upozorenja na ruti
                if (rezultat.ProzorOd.HasValue)
                    tekst.Add("Zatvori se gledaju od " + rezultat.ProzorOd.Value.ToString("dd.MM.yyyy HH:mm") + " do " + rezultat.ProzorDo.Value.ToString("dd.MM.yyyy HH:mm") + ".");
                if (izabrana == 0 && rezultat.KrozZatvor != null)
                    tekst.Add(string.Format(Sr, "Obilazak zatvora: najkraća ruta ({0:N1} km) prolazi kroz zatvor (telegram {2}), pa je ponuđena ruta duža za {1:N1} km.",
                        rezultat.KrozZatvor.UkupnoKm, ruta.UkupnoKm - rezultat.KrozZatvor.UkupnoKm,
                        string.Join(", ", rezultat.KrozZatvor.Zastoji.Where(x => x.Razlog == ZelTelegramiPravila.RazlogZatvor).Select(x => x.Telegram).Distinct())));
                foreach (var zs in ruta.Zastoji)
                    tekst.Add(zs.Razlog == ZelTelegramiPravila.RazlogZatvor
                        ? string.Format(Sr, "Zatvor (telegram {3}): {0} – {1} ({2:N1} km).", poId[zs.OdID].Naziv, poId[zs.DoID].Naziv, zs.Km, zs.Telegram)
                        : string.Format(Sr, "Pruga na KiM: {0} – {1} ({2:N1} km).", poId[zs.OdID].Naziv, poId[zs.DoID].Naziv, zs.Km));
                foreach (var tg in ruta.Telegrami)
                    tekst.Add(tg.SmanjenKapacitet ? "Telegram " + tg.Broj + " na ruti (smanjen kapacitet, jedan kolosek): " + tg.Napomena
                                                  : "Telegram " + tg.Broj + " na ruti: " + tg.Napomena);
            }
            tekst.AddRange(ruta.Upozorenja);
            if (rezultat != null) tekst.AddRange(rezultat.Upozorenja);
            lblRezultat.Text = string.Join(Environment.NewLine, tekst);
            lblRezultat.Height = tekst.Count * 18 + 10;
            lblRezultat.ForeColor = ruta.Pronadjena && ruta.Upozorenja.Count == 0 && ruta.Zastoji.Count == 0 && ruta.Telegrami.Count == 0 ? SavaTheme.Text : SavaTheme.Danger;
            mapa.Refresh();
        }

        private void CentrirajNaStanicu()
        {
            if (dgv.CurrentRow == null || !dgv.Columns.Contains("ID")) return;
            var s = mreza.Stanice.FirstOrDefault(x => x.Id == Convert.ToInt32(dgv.CurrentRow.Cells["ID"].Value));
            if (s != null && s.Lat.HasValue) mapa.Position = new PointLatLng(s.Lat.Value, s.Lon.Value);
        }
    }

    // Telegram u stanici (romb)
    public class ZelRombTelegrama : GMapMarker
    {
        readonly Brush cetka;
        public ZelRombTelegrama(PointLatLng p, Color boja) : base(p) { cetka = new SolidBrush(boja); Size = new Size(12, 12); Offset = new Point(-6, -6); }
        public override void OnRender(Graphics g)
        {
            int x = LocalPosition.X, y = LocalPosition.Y;
            g.FillPolygon(cetka, new[] { new Point(x + 6, y), new Point(x + 12, y + 6), new Point(x + 6, y + 12), new Point(x, y + 6) });
        }
    }

    // Tačka stanice na karti (krug), lakša od ikonice za 1.700 stanica
    public class ZelTackaStanice : GMapMarker
    {
        readonly Brush cetka;
        readonly int velicina;

        public ZelTackaStanice(PointLatLng p, Color boja, int velicina) : base(p)
        {
            this.velicina = velicina;
            cetka = new SolidBrush(boja);
            Size = new Size(velicina, velicina);
            Offset = new Point(-velicina / 2, -velicina / 2);
        }

        public override void OnRender(Graphics g)
        {
            g.FillEllipse(cetka, LocalPosition.X, LocalPosition.Y, velicina, velicina);
        }
    }
}
