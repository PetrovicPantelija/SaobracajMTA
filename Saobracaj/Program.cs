using Syncfusion.Windows.Forms;
using System;
using System.Windows.Forms;
using static Syncfusion.Windows.Forms.Tools.NavigationView;
using System.IO;
namespace Saobracaj
{
    
    static class Program
    {
        
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
        string companyosn = "";
            string basedir = AppDomain.CurrentDomain.BaseDirectory;
            string[] txtFile = Directory.GetFiles(basedir, "*txt");
            foreach (string file in txtFile)
            {

                companyosn = Path.GetFileNameWithoutExtension(file);
            }
            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("NjgxNjY5QDMxMzkyZTM0MmUzMFVQcWRYSEJHSzU3b3kxb0xiYXhKbTR2WUQyZmhWTitWdFhjUEsvUXBPQ1E9");
            //  Application.EnableVisualStyles();
            // Application.SetCompatibleTextRenderingDefault(false);
           // SkinManager.ApplicationVisualTheme = "Office2016Colourful";
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Greška koju forma ne uhvati (npr. neuspešan upis u bazu) prikazuje se porukom, a program radi dalje
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show(e.Exception.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            if (companyosn.ToString() == "Leget")
            {
                Application.Run(new Sifarnici.frmLogovanjeSecond());
            }
            else if (companyosn.ToString() == "VSD")
            {
                Application.Run(new Sifarnici.frmLogovanjeVSD());
            }
            else
            {
                Application.Run(new Sifarnici.frmLogovanje());
            }
            
            // Application.Run(new Dokumenta.frmTest());
        }
    }
}
