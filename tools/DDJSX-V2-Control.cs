using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

class V2Control : Form
{
    const string VidPid = "VID_08E4&PID_0171";
    const string AppTitle = "DDJ-SX V2 Control";
    TextBox log;
    Button btnCheck, btnUsb, btnUpdate, btnHelp;
    string jarPath = null;
    string baseDir;

    public V2Control()
    {
        baseDir = AppDomain.CurrentDomain.BaseDirectory;
        Text = AppTitle;
        Width = 820;
        Height = 640;
        StartPosition = FormStartPosition.CenterScreen;

        log = new TextBox();
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.Font = new Font("Consolas", 9.5f);
        log.Dock = DockStyle.Fill;
        log.BackColor = Color.FromArgb(18, 18, 22);
        log.ForeColor = Color.Gainsboro;

        Panel p = new Panel();
        p.Dock = DockStyle.Bottom;
        p.Height = 52;

        btnCheck = MakeButton("Pruefen", 10, 10, 110, ref p);
        btnUsb = MakeButton("USB-Sparmodus aus", 130, 10, 170, ref p);
        btnUpdate = MakeButton("Update starten", 310, 10, 140, ref p);
        btnHelp = MakeButton("Update-Modus", 460, 10, 120, ref p);

        btnCheck.Click += delegate { RefreshCheck(); };
        btnUsb.Click += delegate { DisableUsb(); };
        btnUpdate.Click += delegate { StartUpdate(); };
        btnHelp.Click += delegate { ShowHelp(); };

        Controls.Add(log);
        Controls.Add(p);

        Load += delegate { RefreshCheck(); };
    }

    Button MakeButton(string text, int x, int y, int w, ref Panel parent)
    {
        Button b = new Button();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Width = w;
        b.Height = 30;
        parent.Controls.Add(b);
        return b;
    }

    void RefreshCheck()
    {
        StringBuilder sb = new StringBuilder();
        int missing = 0;

        sb.AppendLine("DDJ-SX V2 Control - Status");
        sb.AppendLine("==========================");
        sb.AppendLine();

        // 1. device
        List<string> devs = FindDevices();
        if (devs.Count > 0)
        {
            sb.AppendLine("[OK] DDJ-SX USB-Geraet gefunden (" + devs.Count + " Instanz(en))");
            foreach (string d in devs) sb.AppendLine("     " + d);
        }
        else
        {
            sb.AppendLine("[FEHLT] DDJ-SX USB-Geraet nicht gefunden (" + VidPid + ")");
            sb.AppendLine("        Geraet angeschlossen und eingeschaltet?");
            missing++;
        }
        sb.AppendLine();

        // 2. USB power registry
        int total = 0, off = 0, on = 0, unset = 0;
        PowerStats(ref total, ref off, ref on, ref unset);
        if (total == 0)
        {
            sb.AppendLine("[FEHLT] USB-Sparmodus: keine Geraeteinstanzen");
            missing++;
        }
        else if (off == total)
        {
            sb.AppendLine("[OK] USB-Sparmodus fuer das Geraet aus (SelectiveSuspend/EnhancedPM/IdleIrp = 0)");
        }
        else
        {
            sb.AppendLine("[FEHLT] USB-Sparmodus nicht komplett aus (0=" + off + ", 1=" + on + ", unset=" + unset + ")");
            sb.AppendLine("        Button 'USB-Sparmodus aus' klicken (UAC).");
            missing++;
        }
        sb.AppendLine();

        // 3. patched JAR / image
        jarPath = FindJar();
        if (jarPath != null)
        {
            sb.AppendLine("[OK] Gepatchte Updater-JAR gefunden:");
            sb.AppendLine("     " + jarPath);
            string err;
            bool p1 = CheckJar(jarPath, out err);
            if (err != null)
                sb.AppendLine("[FEHLT] JAR-Image: " + err);
            else if (p1)
                sb.AppendLine("[OK] JAR enthaelt Image mit USB-Descriptor-Patch (C0 00)");
            else
            {
                sb.AppendLine("[FEHLT] JAR-Image hat den USB-Descriptor-Patch NICHT");
                missing++;
            }
        }
        else
        {
            sb.AppendLine("[FEHLT] Gepatchte Updater-JAR (DDJ-SX_Updater_V2.jar) nicht gefunden");
            sb.AppendLine("        Mit ddjsx_v2.py all erzeugen oder Datei ins Programmverzeichnis legen.");
            missing++;
        }
        sb.AppendLine();

        // 4. java
        string java = FindJava();
        if (java != null)
        {
            sb.AppendLine("[OK] Java gefunden: " + java);
        }
        else
        {
            sb.AppendLine("[FEHLT] Java (java.exe) nicht gefunden");
            sb.AppendLine("        Der offizielle Updater braucht Java (JRE).");
            missing++;
        }
        sb.AppendLine();

        sb.AppendLine("-----");
        if (missing == 0)
            sb.AppendLine("Alles bereit. Update-Modus: Geraet aus, SHIFT + SYNC (linkes Deck) halten, einschalten,");
        else
            sb.AppendLine(missing + " Punkt(e) fehlen noch.");
        sb.AppendLine("Levelmeter blinken lassen, dann 'Update starten'.");
        sb.AppendLine();
        sb.AppendLine("Hinweis: 'Update starten' oeffnet nur den offiziellen Updater mit dem V2-Image.");
        sb.AppendLine("Geflasht wird erst nach Klick auf 'Start' im Updater-Fenster.");

        log.Text = sb.ToString();
    }

    List<string> FindDevices()
    {
        List<string> res = new List<string>();
        using (RegistryKey usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB"))
        {
            if (usb == null) return res;
            foreach (string dev in usb.GetSubKeyNames())
            {
                if (!dev.StartsWith(VidPid, StringComparison.OrdinalIgnoreCase)) continue;
                using (RegistryKey devKey = usb.OpenSubKey(dev))
                {
                    if (devKey == null) continue;
                    foreach (string inst in devKey.GetSubKeyNames())
                        res.Add(dev + "\\" + inst);
                }
            }
        }
        return res;
    }

    void PowerStats(ref int total, ref int off, ref int on, ref int unset)
    {
        using (RegistryKey usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB"))
        {
            if (usb == null) return;
            foreach (string dev in usb.GetSubKeyNames())
            {
                if (!dev.StartsWith(VidPid, StringComparison.OrdinalIgnoreCase)) continue;
                using (RegistryKey devKey = usb.OpenSubKey(dev))
                {
                    if (devKey == null) continue;
                    foreach (string inst in devKey.GetSubKeyNames())
                    {
                        using (RegistryKey instKey = devKey.OpenSubKey(inst))
                        {
                            if (instKey == null) continue;
                            total++;
                            using (RegistryKey dp = instKey.OpenSubKey("Device Parameters"))
                            {
                                if (dp == null) { unset++; continue; }
                                object a = dp.GetValue("SelectiveSuspendEnabled");
                                object b = dp.GetValue("EnhancedPowerManagementEnabled");
                                object c = dp.GetValue("AllowIdleIrpInD3");
                                if (a == null || b == null || c == null) { unset++; continue; }
                                int va = Convert.ToInt32(a), vb = Convert.ToInt32(b), vc = Convert.ToInt32(c);
                                if (va == 0 && vb == 0 && vc == 0) off++; else on++;
                            }
                        }
                    }
                }
            }
        }
    }

    string FindJar()
    {
        string[] cand = new string[] {
            Path.Combine(baseDir, "DDJ-SX_Updater_V2.jar"),
            Path.Combine(baseDir, "dist\\DDJ-SX_Updater_V2.jar"),
            Path.Combine(Directory.GetParent(baseDir).FullName, "V2\\DDJ-SX_Updater_V2.jar"),
            Path.Combine(Directory.GetParent(baseDir).FullName, "DDJ-SX_Updater_V2.jar")
        };
        foreach (string c in cand) if (File.Exists(c)) return c;
        return null;
    }

    bool CheckJar(string path, out string err)
    {
        err = null;
        try
        {
            using (ZipArchive z = ZipFile.OpenRead(path))
            {
                ZipArchiveEntry e = z.GetEntry("updater.bin");
                if (e == null) { err = "updater.bin fehlt in der JAR"; return false; }
                using (Stream s = e.Open())
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    byte[] d = ms.ToArray();
                    if (d.Length != 176128) { err = "falsche Groesse " + d.Length; return false; }
                    if (d[0x29733] == 0xC0 && d[0x29734] == 0x00) return true;
                    err = "Descriptor bei 0x29733 ist " + d[0x29733].ToString("X2") + " " + d[0x29734].ToString("X2");
                    return false;
                }
            }
        }
        catch (Exception ex) { err = ex.Message; return false; }
    }

    string FindJava()
    {
        string jh = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrEmpty(jh))
        {
            string p = Path.Combine(jh, "bin\\java.exe");
            if (File.Exists(p)) return p;
        }
        string path = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(path))
        {
            foreach (string dir in path.Split(';'))
            {
                string d = dir.Trim().Trim('"');
                if (d.Length == 0) continue;
                string p = Path.Combine(d, "java.exe");
                if (File.Exists(p)) return p;
            }
        }
        string[] common = new string[] {
            @"C:\Program Files\Java\jre8\bin\java.exe",
            @"C:\Program Files\Java\latest\bin\java.exe",
            @"C:\Program Files\Eclipse Adoptium\jre-17\bin\java.exe"
        };
        foreach (string c in common) if (File.Exists(c)) return c;
        return null;
    }

    void DisableUsb()
    {
        string exe = Path.Combine(baseDir, "DDJSX-USB-Power.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show("DDJSX-USB-Power.exe liegt nicht im Programmverzeichnis.", AppTitle);
            return;
        }
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, "--disable");
            psi.Verb = "runas";
            Process.Start(psi);
            MessageBox.Show("UAC bestaetigen. Danach 'Pruefen' klicken.", AppTitle);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Abbruch/Fehler: " + ex.Message, AppTitle);
        }
    }

    void ShowHelp()
    {
        string t =
            "Update-Modus beim DDJ-SX:\n\n" +
            "1. DDJ-SX ausschalten (STANDBY/ON).\n" +
            "2. USB-Kabel zum PC verbinden (direkt, kein Hub).\n" +
            "3. Am linken Deck SHIFT + SYNC gedrueckt halten.\n" +
            "4. Geraet einschalten, SHIFT+SYNC halten, bis die Levelmeter-LEDs blinken.\n" +
            "5. Loslassen. Jetzt 'Update starten' klicken.\n" +
            "6. Im Updater-Fenster 'Start' klicken und warten.\n\n" +
            "Nicht waehrend des Updates ausschalten oder USB ziehen.";
        MessageBox.Show(t, AppTitle);
    }

    void StartUpdate()
    {
        if (jarPath == null) { MessageBox.Show("Keine gepatchte JAR gefunden. Erst 'Pruefen'.", AppTitle); return; }
        string java = FindJava();
        if (java == null) { MessageBox.Show("Java nicht gefunden. JRE installieren.", AppTitle); return; }
        DialogResult r = MessageBox.Show(
            "Geraet ist im Update-Modus (Levelmeter blinken)?\n\n" +
            "Der offizielle Updater wird mit dem V2-Image geoeffnet.\n" +
            "Dort erst 'Start' klicken. Fortfahren?",
            AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(java, "-jar \"" + jarPath + "\"");
            psi.UseShellExecute = false;
            psi.WorkingDirectory = Path.GetDirectoryName(jarPath);
            Process.Start(psi);
            MessageBox.Show("Updater-Fenster geoeffnet. Dort 'Start' klicken.", AppTitle);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Fehler beim Start: " + ex.Message, AppTitle);
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new V2Control());
    }
}
