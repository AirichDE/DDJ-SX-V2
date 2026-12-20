using System;
using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;

class Program
{
    const string VidPid = "VID_08E4&PID_0171";
    const string PowerSubGroup = "2a737441-1930-4402-8d77-b2bebba308a3";
    const string UsbSelectiveSuspend = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";

    static bool IsAdmin()
    {
        WindowsIdentity id = WindowsIdentity.GetCurrent();
        WindowsPrincipal p = new WindowsPrincipal(id);
        return p.IsInRole(WindowsBuiltInRole.Administrator);
    }

    static void Elevate(string[] args)
    {
        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = Process.GetCurrentProcess().MainModule.FileName;
        string a = "";
        foreach (string s in args) a += " \"" + s + "\"";
        psi.Arguments = a.Trim();
        psi.Verb = "runas";
        try
        {
            Process.Start(psi);
        }
        catch
        {
            Console.WriteLine("UAC abgebrochen - keine Aenderung vorgenommen.");
        }
    }

    static void RunPowercfg(string args)
    {
        ProcessStartInfo psi = new ProcessStartInfo("powercfg.exe", args);
        psi.UseShellExecute = false;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.CreateNoWindow = true;
        Process p = Process.Start(psi);
        string o = p.StandardOutput.ReadToEnd();
        string e = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
            Console.WriteLine("powercfg " + args + " -> Fehler " + p.ExitCode + " " + e.Trim());
        else
            Console.WriteLine("powercfg " + args + " -> OK");
    }

    static int Main(string[] args)
    {
        bool status = false;
        bool enable = false;
        bool global = false;
        foreach (string a in args)
        {
            string l = a.ToLowerInvariant();
            if (l == "--status") status = true;
            if (l == "--enable") enable = true;
            if (l == "--global") global = true;
        }

        if (!status && !IsAdmin())
        {
            Console.WriteLine("Administratorrechte werden fuer die Aenderung benoetigt - UAC wird angefordert ...");
            Elevate(args);
            return 0;
        }

        int found = 0;
        Console.WriteLine("Suche USB-Geraet " + VidPid + " ...");
        using (RegistryKey usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB"))
        {
            if (usb == null)
            {
                Console.WriteLine("USB-Enum-Schluessel nicht lesbar.");
                return 2;
            }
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
                            found++;
                            string friendly = Convert.ToString(instKey.GetValue("FriendlyName"));
                            string desc = Convert.ToString(instKey.GetValue("DeviceDesc"));
                            Console.WriteLine("Gefunden: " + dev + "\\" + inst);
                            if (friendly != null && friendly.Length > 0) Console.WriteLine("  Name: " + friendly);
                            if (desc != null && desc.Length > 0) Console.WriteLine("  Desc: " + desc);

                            RegistryKey dp = null;
                            try
                            {
                                dp = instKey.OpenSubKey("Device Parameters", !status);
                                if (dp == null && !status)
                                    dp = instKey.CreateSubKey("Device Parameters");
                                if (dp == null)
                                {
                                    Console.WriteLine("  Device Parameters: nicht vorhanden");
                                    continue;
                                }
                                object ss = dp.GetValue("SelectiveSuspendEnabled");
                                object ep = dp.GetValue("EnhancedPowerManagementEnabled");
                                object d3 = dp.GetValue("AllowIdleIrpInD3");
                                Console.WriteLine("  SelectiveSuspendEnabled=" + (ss == null ? "(nicht gesetzt)" : ss.ToString()));
                                Console.WriteLine("  EnhancedPowerManagementEnabled=" + (ep == null ? "(nicht gesetzt)" : ep.ToString()));
                                Console.WriteLine("  AllowIdleIrpInD3=" + (d3 == null ? "(nicht gesetzt)" : d3.ToString()));
                                if (!status)
                                {
                                    int v = enable ? 1 : 0;
                                    dp.SetValue("SelectiveSuspendEnabled", v, RegistryValueKind.DWord);
                                    dp.SetValue("EnhancedPowerManagementEnabled", v, RegistryValueKind.DWord);
                                    dp.SetValue("AllowIdleIrpInD3", v, RegistryValueKind.DWord);
                                    Console.WriteLine("  -> gesetzt auf " + v + " (0 = USB-Sparmodus aus)");
                                }
                            }
                            finally
                            {
                                if (dp != null) dp.Close();
                            }
                        }
                    }
                }
            }
        }

        if (found == 0)
        {
            Console.WriteLine("Kein Geraet " + VidPid + " in der Registry gefunden. Ist das DDJ-SX angeschlossen und eingeschaltet?");
            return 1;
        }

        if (global && !status)
        {
            string val = enable ? "1" : "0";
            RunPowercfg("/setacvalueindex SCHEME_CURRENT " + PowerSubGroup + " " + UsbSelectiveSuspend + " " + val);
            RunPowercfg("/setdcvalueindex SCHEME_CURRENT " + PowerSubGroup + " " + UsbSelectiveSuspend + " " + val);
            RunPowercfg("/setactive SCHEME_CURRENT");
        }

        if (!status)
        {
            Console.WriteLine();
            Console.WriteLine("Fertig. Windows muss das Geraet neu einlesen:");
            Console.WriteLine("  USB-Kabel abziehen/anstecken oder Geraet aus/ein schalten.");
            Console.WriteLine("Hinweis: --global setzt zusaetzlich die systemweite USB-Selektiv-Suspendierung.");
        }
        return 0;
    }
}
