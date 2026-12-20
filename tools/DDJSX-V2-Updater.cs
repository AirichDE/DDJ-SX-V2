using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

class V2UpdaterGui : Form
{
    const string VidPid = "VID_08E4&PID_0171";
    const string ResJar = "DDJSXUpdaterV2.jar";
    const string TitleText = "DDJ-SX V2 Updater";

    Color bg = Color.FromArgb(15, 17, 21);
    Color card = Color.FromArgb(27, 31, 38);
    Color card2 = Color.FromArgb(35, 40, 49);
    Color accent = Color.FromArgb(0, 224, 184);
    Color accent2 = Color.FromArgb(230, 0, 126);
    Color text = Color.FromArgb(235, 238, 242);
    Color muted = Color.FromArgb(155, 163, 175);
    Color good = Color.FromArgb(46, 204, 113);
    Color bad = Color.FromArgb(231, 76, 60);
    Color warn = Color.FromArgb(241, 196, 15);

    Label lblDev, lblDevDetail;
    Label lblPower, lblPowerDetail;
    Label lblJava, lblJavaDetail;
    Label lblJar, lblJarDetail;
    Label lblMsg;
    Button btnUpdate, btnPower, btnGlobal, btnRestart, btnHelp, btnClose;
    bool autoDisabled = false;
    FlowLayoutPanel flowPanel;
    List<Panel> rows = new List<Panel>();
    Panel fixesPanel;
    RichTextBox fixTextBox;

    public V2UpdaterGui()
    {
        Text = TitleText;
        Width = 900;
        Height = 700;
        MinimumSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        ForeColor = text;
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleMode = AutoScaleMode.Dpi;

        Panel header = new Panel();
        header.Dock = DockStyle.Top;
        header.Height = 92;
        header.Paint += delegate(object s, PaintEventArgs e)
        {
            using (LinearGradientBrush b = new LinearGradientBrush(header.ClientRectangle,
                Color.FromArgb(22, 26, 33), Color.FromArgb(15, 17, 21), 0f))
                e.Graphics.FillRectangle(b, header.ClientRectangle);
            using (Pen p = new Pen(accent, 3f))
                e.Graphics.DrawLine(p, 24, header.Height - 2, header.Width - 24, header.Height - 2);
        };
        Label t = new Label();
        t.Text = "DDJ-SX V2 Updater";
        t.Font = new Font("Segoe UI", 24f, FontStyle.Bold);
        t.ForeColor = text;
        t.AutoSize = true;
        t.Location = new Point(28, 18);
        Label st = new Label();
        st.Text = "Firmware V2 · USB-Power-Fix · Windows-Vorbereitung · offizielle Update-Logik";
        st.Font = new Font("Segoe UI", 10f);
        st.ForeColor = muted;
        st.AutoSize = true;
        st.Location = new Point(31, 62);
        header.Controls.Add(t);
        header.Controls.Add(st);

        Panel bottom = new Panel();
        bottom.Dock = DockStyle.Bottom;
        bottom.Height = 82;
        bottom.BackColor = Color.FromArgb(18, 20, 25);

        btnUpdate = MakeButton("Update starten", 20, 20, 190, accent, Color.FromArgb(10, 20, 18), true);
        btnPower = MakeButton("Sparmodus pruefen", 218, 20, 165, card2, text, false);
        btnGlobal = MakeButton("Systemweit aus", 391, 20, 128, card2, text, false);
        btnRestart = MakeButton("USB neu starten", 527, 20, 140, card2, text, false);
        btnHelp = MakeButton("Update-Modus", 675, 20, 118, card2, text, false);
        btnClose = MakeButton("Schliessen", 801, 20, 96, card2, text, false);
        bottom.Controls.AddRange(new Control[] { btnUpdate, btnPower, btnGlobal, btnRestart, btnHelp, btnClose });

        btnUpdate.Click += delegate { StartUpdate(); };
        btnPower.Click += delegate { CheckAndFixPower(true); RefreshAll(); };
        btnGlobal.Click += delegate { DisableGlobal(); };
        btnRestart.Click += delegate { RestartUsb(); };
        btnHelp.Click += delegate { ShowHelp(); };
        btnClose.Click += delegate { Close(); };

        Panel content = new Panel();
        content.Dock = DockStyle.Fill;
        content.AutoScroll = true;
        content.Padding = new Padding(24, 14, 24, 14);

        flowPanel = new FlowLayoutPanel();
        flowPanel.Dock = DockStyle.Fill;
        flowPanel.FlowDirection = FlowDirection.TopDown;
        flowPanel.WrapContents = false;
        flowPanel.AutoScroll = true;
        flowPanel.BackColor = bg;
        content.Controls.Add(flowPanel);

        Panel r1 = MakeRow("DDJ-SX Verbindung", "USB-Geraet VID_08E4 & PID_0171", out lblDevDetail, out lblDev);
        Panel r2 = MakeRow("USB-Sparmodus (Windows)", "SelectiveSuspend / EnhancedPowerManagement / IdleIrp", out lblPowerDetail, out lblPower);
        Panel r3 = MakeRow("Java fuer den Updater", "Der offizielle Updater braucht Java (JRE)", out lblJavaDetail, out lblJava);
        Panel r4 = MakeRow("V2-Image in der EXE", "Eingebettete Updater-JAR mit gepatchter Firmware", out lblJarDetail, out lblJar);
        rows.Add(r1); rows.Add(r2); rows.Add(r3); rows.Add(r4);
        flowPanel.Controls.Add(r1);
        flowPanel.Controls.Add(r2);
        flowPanel.Controls.Add(r3);
        flowPanel.Controls.Add(r4);

        fixesPanel = new Panel();
        fixesPanel.Width = 850;
        fixesPanel.Height = 250;
        fixesPanel.BackColor = card;
        fixesPanel.Margin = new Padding(0, 10, 0, 10);
        Label fh = new Label();
        fh.Text = "Was V2 bringt";
        fh.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        fh.ForeColor = accent;
        fh.Location = new Point(18, 12);
        fh.AutoSize = true;
        fixesPanel.Controls.Add(fh);

        fixTextBox = new RichTextBox();
        fixTextBox.BorderStyle = BorderStyle.None;
        fixTextBox.BackColor = card;
        fixTextBox.ForeColor = text;
        fixTextBox.Font = new Font("Consolas", 9.5f);
        fixTextBox.ReadOnly = true;
        fixTextBox.TabStop = false;
        fixTextBox.Location = new Point(18, 44);
        fixTextBox.Width = 810;
        fixTextBox.Height = 190;
        fixTextBox.Text =
            "[OK] USB-Descriptor: bus-powered -> self-powered (iPad 'draws too much power')\r\n" +
            "[OK] Version 2.00 + Updater-Anzeige 'V2 / by AirichDE'\r\n" +
            "[OK] Boot-LED-Sequenzer ~5x schneller (80 -> 16 Ticks, getestet)\r\n" +
            "[OK] Update nur mit Netzteil (Akku wird vor Start gesperrt)\r\n" +
            "[OK] Windows: USB-Sparmodus fuer das DDJ-SX automatisch aus\r\n" +
            "[OK] USB-Re-Enumeration am PC: Button 'USB neu starten'\r\n" +
            "[OK] Offizieller Java-Updater mit V2-Firmware im EXE eingebettet\r\n" +
            "[OK] Checkliste: Geraet (nur aktive), Sparmodus, Java, Image\r\n" +
            "\r\n" +
            "Noch offen (Firmware):\r\n" +
            "[--] Watchdog in der Firmware gegen Control-Freeze\r\n" +
            "[--] Demo-/Sleep-Mode-Pfad\r\n" +
            "[--] Jog-/Touch-Kalibrierung\r\n" +
            "[--] Pad-Debounce / Velocity";
        fixesPanel.Controls.Add(fixTextBox);
        flowPanel.Controls.Add(fixesPanel);

        lblMsg = new Label();
        lblMsg.AutoSize = false;
        lblMsg.Width = 850;
        lblMsg.Height = 40;
        lblMsg.ForeColor = muted;
        lblMsg.Font = new Font("Segoe UI", 9f);
        flowPanel.Controls.Add(lblMsg);

        Controls.Add(content);
        Controls.Add(bottom);
        Controls.Add(header);

        Resize += delegate { LayoutDynamic(); };
        Load += delegate
        {
            FitToScreen();
            LayoutDynamic();
            CheckAndFixPower(false);
            RefreshAll();
            flowPanel.AutoScrollPosition = new Point(0, 0);
            ActiveControl = null;
        };
    }

    void FitToScreen()
    {
        Rectangle wa = Screen.FromControl(this).WorkingArea;
        int w = Math.Min(920, wa.Width - 40);
        int h = Math.Min(720, wa.Height - 40);
        Width = Math.Max(MinimumSize.Width, w);
        Height = Math.Max(MinimumSize.Height, h);
        Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
    }

    void LayoutDynamic()
    {
        if (flowPanel == null) return;
        int w = flowPanel.ClientSize.Width - 8;
        if (w < 500) w = 500;
        foreach (Panel r in rows)
        {
            r.Width = w;
            foreach (Control c in r.Controls)
            {
                Label l = c as Label;
                if (l != null && l.TextAlign == ContentAlignment.MiddleRight)
                    l.Location = new Point(r.Width - 185, l.Location.Y);
            }
        }
        if (fixesPanel != null)
        {
            fixesPanel.Width = w;
            if (fixTextBox != null) fixTextBox.Width = Math.Max(300, fixesPanel.Width - 36);
            if (lblMsg != null) lblMsg.Width = w;
        }
    }

    Button MakeButton(string text, int x, int y, int w, Color back, Color fore, bool big)
    {
        Button b = new Button();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Width = w;
        b.Height = big ? 44 : 38;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = big ? 0 : 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(55, 62, 74);
        b.BackColor = back;
        b.ForeColor = fore;
        b.Font = new Font("Segoe UI", big ? 11f : 9.5f, big ? FontStyle.Bold : FontStyle.Regular);
        b.Cursor = Cursors.Hand;
        return b;
    }

    Panel MakeRow(string title, string detail, out Label detailLabel, out Label badge)
    {
        Panel p = new Panel();
        p.Width = 850;
        p.Height = 72;
        p.BackColor = card;
        p.Margin = new Padding(0, 0, 0, 8);

        Panel bar = new Panel();
        bar.Dock = DockStyle.Left;
        bar.Width = 5;
        bar.BackColor = Color.FromArgb(80, 90, 105);
        p.Controls.Add(bar);

        Label lt = new Label();
        lt.Text = title;
        lt.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        lt.ForeColor = text;
        lt.Location = new Point(20, 10);
        lt.AutoSize = true;
        p.Controls.Add(lt);

        detailLabel = new Label();
        detailLabel.Text = detail;
        detailLabel.Font = new Font("Segoe UI", 9f);
        detailLabel.ForeColor = muted;
        detailLabel.Location = new Point(20, 38);
        detailLabel.AutoSize = true;
        p.Controls.Add(detailLabel);

        badge = new Label();
        badge.Text = "...";
        badge.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        badge.ForeColor = muted;
        badge.TextAlign = ContentAlignment.MiddleRight;
        badge.Location = new Point(670, 18);
        badge.Width = 160;
        badge.Height = 28;
        p.Controls.Add(badge);
        return p;
    }

    void RefreshAll()
    {
        List<string> devs = FindDevices();
        if (devs.Count > 0)
        {
            lblDev.Text = "VERBUNDEN";
            lblDev.ForeColor = good;
            lblDevDetail.Text = devs[0] + (devs.Count > 1 ? "  (+" + (devs.Count - 1) + ")" : "");
        }
        else
        {
            lblDev.Text = "NICHT GEFUNDEN";
            lblDev.ForeColor = bad;
            lblDevDetail.Text = "DDJ-SX einschalten und USB direkt am PC anschliessen (kein Hub).";
        }

        int total, off, on, unset;
        PowerStats(devs, out total, out off, out on, out unset);
        if (total == 0)
        {
            lblPower.Text = "KEIN GERAET";
            lblPower.ForeColor = bad;
            lblPowerDetail.Text = "Ohne Geraet keine Geraeteinstanz.";
        }
        else if (off == total)
        {
            lblPower.Text = "AUS (gut)";
            lblPower.ForeColor = good;
            lblPowerDetail.Text = "Sparmodus ist fuer das DDJ-SX deaktiviert." + (autoDisabled ? "  (automatisch gesetzt)" : "");
        }
        else
        {
            lblPower.Text = "AN";
            lblPower.ForeColor = warn;
            lblPowerDetail.Text = "Sparmodus ist noch aktiv: 0=" + off + ", 1=" + on + ", unset=" + unset + ". Button 'Sparmodus pruefen'.";
        }

        string java = FindJava();
        if (java != null)
        {
            lblJava.Text = "OK";
            lblJava.ForeColor = good;
            lblJavaDetail.Text = java;
        }
        else
        {
            lblJava.Text = "FEHLT";
            lblJava.ForeColor = bad;
            lblJavaDetail.Text = "Java (JRE) installieren. Der offizielle Updater braucht Java.";
        }

        string jarErr;
        if (CheckEmbeddedJar(out jarErr))
        {
            lblJar.Text = "OK";
            lblJar.ForeColor = good;
            lblJarDetail.Text = "DDJ-SX_Updater_V2.jar im EXE eingebettet, USB-Descriptor C0 00.";
        }
        else
        {
            lblJar.Text = "FEHLER";
            lblJar.ForeColor = bad;
            lblJarDetail.Text = jarErr;
        }

        if (lblMsg != null)
            lblMsg.Text = "Hinweis: Dies ist ein Test-Build fuer dein Geraet. Nicht oeffentlich weitergeben (Pioneer-Firmware).";
    }

    List<string> FindDevices()
    {
        List<string> res = new List<string>();
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -Command \"Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -like 'USB\\VID_08E4&PID_0171*' } | ForEach-Object { $_.InstanceId }\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = Process.Start(psi);
            string o = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            foreach (string line in o.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string s = line.Trim();
                if (s.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase)) res.Add(s);
            }
        }
        catch { }
        return res;
    }

    string RegPathFor(string instanceId)
    {
        if (instanceId == null) return null;
        if (!instanceId.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase)) return null;
        return @"SYSTEM\CurrentControlSet\Enum\USB\" + instanceId.Substring(4);
    }

    void PowerStats(List<string> ids, out int total, out int off, out int on, out int unset)
    {
        total = off = on = unset = 0;
        foreach (string id in ids)
        {
            string rp = RegPathFor(id);
            if (rp == null) continue;
            using (RegistryKey instKey = Registry.LocalMachine.OpenSubKey(rp))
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

    static bool IsAdmin()
    {
        WindowsIdentity id = WindowsIdentity.GetCurrent();
        WindowsPrincipal p = new WindowsPrincipal(id);
        return p.IsInRole(WindowsBuiltInRole.Administrator);
    }

    void CheckAndFixPower(bool announce)
    {
        if (!IsAdmin())
        {
            if (announce) MessageBox.Show("Fuer das Ausschalten des USB-Sparmodus sind Adminrechte noetig.", TitleText);
            return;
        }
        List<string> ids = FindDevices();
        if (ids.Count == 0)
        {
            if (announce) MessageBox.Show("Kein DDJ-SX angeschlossen - nichts zu aendern.", TitleText);
            return;
        }
        bool changed = false;
        try
        {
            foreach (string id in ids)
            {
                string rp = RegPathFor(id);
                if (rp == null) continue;
                using (RegistryKey instKey = Registry.LocalMachine.OpenSubKey(rp, true))
                {
                    if (instKey == null) continue;
                    using (RegistryKey dp = instKey.OpenSubKey("Device Parameters", true))
                    {
                        RegistryKey target = dp;
                        if (target == null) target = instKey.CreateSubKey("Device Parameters");
                        if (target == null) continue;
                        Object a = target.GetValue("SelectiveSuspendEnabled");
                        Object b = target.GetValue("EnhancedPowerManagementEnabled");
                        Object c = target.GetValue("AllowIdleIrpInD3");
                        bool already = a != null && b != null && c != null
                            && Convert.ToInt32(a) == 0 && Convert.ToInt32(b) == 0 && Convert.ToInt32(c) == 0;
                        if (!already)
                        {
                            target.SetValue("SelectiveSuspendEnabled", 0, RegistryValueKind.DWord);
                            target.SetValue("EnhancedPowerManagementEnabled", 0, RegistryValueKind.DWord);
                            target.SetValue("AllowIdleIrpInD3", 0, RegistryValueKind.DWord);
                            changed = true;
                        }
                        if (dp == null) target.Close();
                    }
                }
            }
        if (changed)
        {
            autoDisabled = true;
            if (announce)
                MessageBox.Show("USB-Sparmodus war aktiv und wurde fuer das DDJ-SX ausgeschaltet.", TitleText);
        }
        else if (announce)
        {
            MessageBox.Show("USB-Sparmodus ist bereits aus (oder kein DDJ-SX gefunden).", TitleText);
        }
        }
        catch (Exception ex)
        {
            if (announce) MessageBox.Show("Fehler beim USB-Sparmodus: " + ex.Message, TitleText);
        }
    }

    void RestartUsb()
    {
        List<string> ids = FindDevices();
        if (ids.Count == 0)
        {
            MessageBox.Show("Kein DDJ-SX angeschlossen.", TitleText);
            return;
        }
        if (!IsAdmin())
        {
            MessageBox.Show("Adminrechte noetig.", TitleText);
            return;
        }
        DialogResult r = MessageBox.Show(
            "USB-Geraet neu starten (Re-Enumeration)?\r\n" +
            "Das kann bei eingefrorenem Control-Teil helfen, ersetzt aber keinen Power-Cycle.",
            TitleText, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (r != DialogResult.Yes) return;
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -Command \"Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -like 'USB\\VID_08E4&PID_0171\\*' } | ForEach-Object { Disable-PnpDevice -InstanceId $_.InstanceId -Confirm:$false -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 500; Enable-PnpDevice -InstanceId $_.InstanceId -Confirm:$false -ErrorAction SilentlyContinue }\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = Process.Start(psi);
            p.WaitForExit();
            RefreshAll();
            MessageBox.Show("USB-Re-Enumeration ausgeloest. Status neu pruefen.", TitleText);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Fehler: " + ex.Message, TitleText);
        }
    }

    void DisableGlobal()
    {
        string[] args = new string[] {
            "/setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0",
            "/setdcvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0",
            "/setactive SCHEME_CURRENT"
        };
        bool ok = true;
        foreach (string a in args)
        {
            ProcessStartInfo psi = new ProcessStartInfo("powercfg.exe", a);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = Process.Start(psi);
            p.WaitForExit();
            if (p.ExitCode != 0) ok = false;
        }
        MessageBox.Show(ok ? "Systemweite USB-Selektiv-Suspendierung aus." : "powercfg meldete einen Fehler.", TitleText);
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
        return null;
    }

    bool CheckEmbeddedJar(out string err)
    {
        err = null;
        try
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(ResJar))
            {
                if (s == null) { err = "Ressource " + ResJar + " fehlt"; return false; }
                using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry e = z.GetEntry("updater.bin");
                    if (e == null) { err = "updater.bin fehlt in JAR"; return false; }
                    using (Stream es = e.Open())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        es.CopyTo(ms);
                        byte[] d = ms.ToArray();
                        if (d.Length != 176128) { err = "falsche Groesse " + d.Length; return false; }
                        if (d[0x29733] != 0xC0 || d[0x29734] != 0x00)
                        { err = "USB-Descriptor nicht gepatcht"; return false; }
                        if (d[0x24] != 0x02 || d[0x26] != 0x00)
                        { err = "Version nicht 2.00 (" + d[0x24].ToString("X2") + " " + d[0x26].ToString("X2") + ")"; return false; }
                    }
                }
            }
            return true;
        }
        catch (Exception ex) { err = ex.Message; return false; }
    }

    void StartUpdate()
    {
        if (SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Online)
        {
            MessageBox.Show(
                "Netzteil anschliessen!\r\n\r\n" +
                "Das Update ist auf Akku gesperrt, weil ein Stromausfall mitten im Flash\r\n" +
                "das Geraet in den Fehlerzustand bringen kann.\r\n\r\n" +
                "Laptop ans Netzteil anschliessen und erneut 'Update starten' klicken.",
                TitleText, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string java = FindJava();
        if (java == null)
        {
            MessageBox.Show("Java (JRE) nicht gefunden. Bitte Java installieren.", TitleText);
            return;
        }
        DialogResult r = MessageBox.Show(
            "DDJ-SX im Update-Modus?\r\n\r\n" +
            "Geraet aus, USB direkt am PC, am linken Deck SHIFT + SYNC halten,\r\n" +
            "einschalten bis die Levelmeter blinken, dann loslassen.\r\n\r\n" +
            "Jetzt den offiziellen Updater mit dem V2-Image oeffnen?",
            TitleText, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (r != DialogResult.Yes) return;

        try
        {
            string dir = Path.Combine(Path.GetTempPath(), "DDJSX-V2");
            Directory.CreateDirectory(dir);
            string jar = Path.Combine(dir, "DDJ-SX_Updater_V2.jar");
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(ResJar))
            using (FileStream f = new FileStream(jar, FileMode.Create, FileAccess.Write))
                s.CopyTo(f);

            ProcessStartInfo psi = new ProcessStartInfo(java, "-jar \"" + jar + "\"");
            psi.UseShellExecute = false;
            psi.WorkingDirectory = dir;
            Process.Start(psi);
            lblMsg.Text = "Updater-Fenster geoeffnet. Dort 'Start' klicken und warten. Nicht ausschalten/USB ziehen.";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Fehler beim Start: " + ex.Message, TitleText);
        }
    }

    void ShowHelp()
    {
        MessageBox.Show(
            "Update-Modus:\r\n\r\n" +
            "1. DDJ-SX ausschalten.\r\n" +
            "2. USB-Kabel direkt zum PC (kein Hub).\r\n" +
            "3. Am linken Deck SHIFT + SYNC gedrueckt halten.\r\n" +
            "4. Geraet einschalten, bis die Levelmeter-LEDs blinken.\r\n" +
            "5. Loslassen, dann 'Update starten' klicken.\r\n" +
            "6. Im Updater-Fenster 'Start' klicken.\r\n\r\n" +
            "Nicht waehrend des Updates ausschalten oder USB ziehen.",
            TitleText);
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new V2UpdaterGui());
    }
}
