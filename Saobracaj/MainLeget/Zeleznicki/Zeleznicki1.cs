using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Forme;
using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.Zeleznicki
{
    // Početni ekran modula Železnički transport (NewMain, btnZeleznicki): grupe Sifarnici, Dokumenta, Analize.
    // Podaci modula su u tabelama dbo.Zel* u bazi firme (iste kao u Amtegri).
    public class Zeleznicki1 : ZeleznickiKartice
    {
        readonly Label lblVeza;

        public Zeleznicki1() : base("Početni meni")
        {
            Dodaj("Sifarnici", () => new ZeleznickiSifarnici());
            Dodaj("Dokumenta", () => new ZeleznickiDokumenta());
            Dodaj("Analize", () => new ZeleznickiAnalize());

            lblVeza = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                Padding = new Padding(36, 0, 0, 8),
                Font = SavaTheme.LabelFont,
                ForeColor = SavaTheme.Label,
                Text = "Podaci modula: proverava se…"
            };
            Controls.Add(lblVeza);
            Povrsina.BringToFront();
            Load += async (s, e) => await ProveriTabele();
        }

        private async Task ProveriTabele()
        {
            string poruka = await Task.Run(() => ZelDb.ProveriTabele());
            if (IsDisposed)
                return;
            lblVeza.Text = "Podaci modula: " + poruka;
        }
    }

    public class ZeleznickiSifarnici : ZeleznickiKartice
    {
        public ZeleznickiSifarnici() : base("Sifarnici")
        {
            Dodaj("Statusi vozova", () => new ZelSifarnikForma(ZelSifarnici.StatusiVozova()));
            Dodaj("Tipovi prevoza", () => new ZelSifarnikForma(ZelSifarnici.TipoviPrevoza()));
            Dodaj("Razlozi", () => new ZelSifarnikForma(ZelSifarnici.Razlozi()));
            Dodaj("Tipovi telegrama", () => new ZelSifarnikForma(ZelSifarnici.TipoviTelegrama()));
            Dodaj("Serije vagona", () => new ZelSifarnikForma(ZelSifarnici.SerijeVagona()));
            Dodaj("NHM", () => new Saobracaj.Sifarnici.frmNHM());   // Legetova tabela NHM (na nju vode Train i TrainList)
            Dodaj("Stanice", () => new ZelSifarnikForma(ZelSifarnici.Stanice()));
            Dodaj("Veze mreze", () => new ZelSifarnikForma(ZelSifarnici.VezeMreze()));
            Dodaj("Serije lokomotiva", () => new ZelSifarnikForma(ZelSifarnici.SerijeLokomotiva()));
            Dodaj("Lokomotive", () => new ZelSifarnikForma(ZelSifarnici.Lokomotive()));
            Dodaj("Zaposleni (pregled)", () => new ZelSifarnikForma(ZelSifarnici.ZaposleniPregled()));
            Dodaj("Grupe aktivnosti", () => new ZelSifarnikForma(ZelSifarnici.GrupeAktivnosti()));
            Dodaj("Vrste aktivnosti", () => new ZelSifarnikForma(ZelSifarnici.VrsteAktivnosti()));
            Dodaj("Cene rada", () => new ZelSifarnikForma(ZelSifarnici.CeneRada()));
            Dodaj("Radna mesta", () => new ZelSifarnikForma(ZelNalogSifarnici.RadnaMesta()));
        }
    }

    public class ZeleznickiDokumenta : ZeleznickiKartice
    {
        public ZeleznickiDokumenta() : base("Dokumenta")
        {
            Dodaj("Registar pruga", () => new frmZelRegistar());
            Dodaj("Mreza i stanice", () => new frmZelMreza());
            Dodaj("Telegrami", () => new frmZelTelegrami());
            Dodaj("Trase", () => new frmZelTrase());
            Dodaj("Train", () => new frmZelTrain());
            Dodaj("Nalozi za prevoz", () => new frmZelNalozi());
            Dodaj("TrainList", () => new frmZelTrainList());
            Dodaj("Teretnice", () => new frmZelTeretnice());
            Dodaj("Prijava masinovodje", () => new frmZelPrijave());
            Dodaj("Prijave terenaca", () => new frmZelSmene());
        }
    }

    public class ZeleznickiAnalize : ZeleznickiKartice
    {
        public ZeleznickiAnalize() : base("Analize")
        {
            Dodaj("Analiza prijava masinovodja", () => new frmZelPrijaveAnaliza());
            Dodaj("Analiza prijava terenaca", () => new frmZelSmeneAnaliza());
            Dodaj("Pregled zeleznickog saobracaja", () => new frmZelPregled());
            Dodaj("Dashboard", () => new frmZelDashboard());
        }
    }
}
