// Ispis stabla kontrola forme (samo InitializeComponent, kao SavaSnimak): tip, ime, granice, tekst, boje, Tag, Click.
// Upotreba: SavaStablo.exe <bin\Debug> <izlazni folder> <Puno.Ime.Tipa> ...
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

static class SavaStablo
{
    const BindingFlags Svi = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Assembly app;

    [STAThread]
    static int Main(string[] args)
    {
        string bin = args[0], izlaz = args[1];
        Directory.CreateDirectory(izlaz);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string p = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(p) ? Assembly.LoadFrom(p) : null;
        };
        app = Assembly.LoadFrom(Path.Combine(bin, "Saobracaj.exe"));
        RegistrujLicencu(bin);
        foreach (string ime in args.Skip(2))
        {
            var sb = new StringBuilder();
            try
            {
                var t = app.GetType(ime, true);
                var f = Napravi(t);
                sb.AppendLine("# " + ime + "  ClientSize=" + f.ClientSize + " AutoScaleDim=" + f.AutoScaleDimensions + " Font=" + f.Font.Name + " " + f.Font.Size);
                Obidji(f, 0, sb);
                f.Dispose();
            }
            catch (Exception ex)
            {
                var u = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                sb.AppendLine("GREŠKA: " + u.GetType().Name + ": " + u.Message + "\n" + u.StackTrace);
            }
            File.WriteAllText(Path.Combine(izlaz, ime.Replace("Saobracaj.", "") + ".txt"), sb.ToString(), Encoding.UTF8);
        }
        return 0;
    }

    static void RegistrujLicencu(string bin)
    {
        string program = Path.GetFullPath(Path.Combine(bin, @"..\..\Program.cs"));
        var m = Regex.Match(File.ReadAllText(program), "RegisterLicense\\(\\s*\"([^\"]+)\"");
        string p = Path.Combine(bin, "Syncfusion.Licensing.dll");
        if (m.Success && File.Exists(p))
        {
            var t = Assembly.LoadFrom(p).GetType("Syncfusion.Licensing.SyncfusionLicenseProvider");
            t.GetMethod("RegisterLicense", new[] { typeof(string) }).Invoke(null, new object[] { m.Groups[1].Value });
        }
    }

    static Form Napravi(Type t)
    {
        var f = (Form)FormatterServices.GetUninitializedObject(t);
        Type baza = t.BaseType;
        while (baza.Assembly == app) baza = baza.BaseType;
        baza.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(f, null);
        for (Type x = t; x != null && x.Assembly == app; x = x.BaseType)
            foreach (var p in x.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                if (p.GetValue(f) == null && !typeof(Control).IsAssignableFrom(p.FieldType) && !typeof(System.ComponentModel.IComponent).IsAssignableFrom(p.FieldType)
                    && p.FieldType != typeof(string) && !p.FieldType.IsAbstract && !p.FieldType.IsInterface && p.FieldType.IsClass
                    && p.FieldType.GetConstructor(Type.EmptyTypes) != null && p.FieldType.Namespace != null
                    && (p.FieldType.Namespace.StartsWith("System.Collections") || p.FieldType.Namespace == "System.Data"))
                    try { p.SetValue(f, Activator.CreateInstance(p.FieldType)); } catch { }
        t.GetMethod("InitializeComponent", Svi, null, Type.EmptyTypes, null).Invoke(f, null);
        return f;
    }

    static readonly object KljucClick = typeof(Control).GetField("EventClick", Svi).GetValue(null);
    static readonly MethodInfo getState = typeof(Control).GetMethod("GetState", Svi);

    static bool ImaClick(Control c)
    {
        var lista = (System.ComponentModel.EventHandlerList)typeof(System.ComponentModel.Component).GetProperty("Events", Svi).GetValue(c, null);
        return lista[KljucClick] != null;
    }

    static string Boja(Color c) { return c.IsNamedColor ? c.Name : "#" + (c.ToArgb() & 0xFFFFFF).ToString("X6"); }

    static void Obidji(Control root, int nivo, StringBuilder sb)
    {
        foreach (Control c in root.Controls.Cast<Control>().OrderBy(x => x.Top).ThenBy(x => x.Left))
        {
            bool vid = (bool)getState.Invoke(c, new object[] { 2 });
            string tekst = (c.Text ?? "").Replace("\r", "").Replace("\n", "\\n");
            if (tekst.Length > 50) tekst = tekst.Substring(0, 50) + "…";
            var s = new StringBuilder(new string(' ', nivo * 2));
            s.AppendFormat("{0} {1} [{2},{3} {4}x{5}]", c.GetType().Name, c.Name, c.Left, c.Top, c.Width, c.Height);
            if (c.Dock != DockStyle.None) s.Append(" dock=" + c.Dock);
            if (c.Anchor != (AnchorStyles.Top | AnchorStyles.Left)) s.Append(" anchor=" + c.Anchor.ToString().Replace(" ", ""));
            if (!vid) s.Append(" SKRIVENA");
            if (!c.Enabled) s.Append(" ISKLJ");
            if (tekst.Length > 0 && !(c is TextBox) && !(c is ComboBox)) s.Append(" „" + tekst + "“");
            if (c is Button || c is Label || c is Panel || c is CheckBox) s.Append(" bg=" + Boja(c.BackColor));
            if (c is Label || c is Button || c is TextBox) s.Append(" font=" + c.Font.Name + " " + c.Font.Size + (c.Font.Bold ? "B" : ""));
            if (c is Label && ((Label)c).AutoSize) s.Append(" auto");
            if (c is Button) s.Append(ImaClick(c) ? " click" : " BEZ-CLICK");
            if (c is TextBox && ((TextBox)c).ReadOnly) s.Append(" RO");
            if (c is TextBox && ((TextBox)c).Multiline) s.Append(" multi");
            if (c.Tag != null) s.Append(" tag=" + c.Tag);
            if (c is ButtonBase && (((ButtonBase)c).Image != null || ((ButtonBase)c).BackgroundImage != null)) s.Append(" SLIKA");
            sb.AppendLine(s.ToString());
            if (c is ToolStrip)
                foreach (ToolStripItem i in ((ToolStrip)c).Items)
                    sb.AppendLine(new string(' ', nivo * 2 + 2) + "- " + i.GetType().Name + " " + i.Name + " „" + i.Text + "“" + (i.Visible ? "" : " (skriven)"));
            if (!(c is DataGridView) && !c.GetType().Name.Contains("Grid") && !c.GetType().Name.Contains("ReportViewer"))
                Obidji(c, nivo + 1, sb);
        }
    }
}
