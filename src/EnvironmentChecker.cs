using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Security.Principal;
using System.ServiceProcess;

namespace NvidiaPanelTool
{
    public class EnvResult
    {
        public bool IsAdmin;
        public bool HasNvidiaGpu;
        public string GpuName = string.Empty;
        public string GpuShortName = string.Empty;
        public string GpuDriver = string.Empty;
        public string GpuDriverWin = string.Empty;
        public ServiceControllerStatus? NvStatus;
        public int NvStart = -1;
        public ServiceControllerStatus? FwStatus;
        public int FwStart = -1;
        public bool PanelInstalled;
        public string PanelVersion = string.Empty;
        public bool CanInstall;
        public List<string> Blockers = new List<string>();
    }

    /// <summary>只在用户点击检测时调用，程序启动时不执行任何查询。</summary>
    public static class EnvironmentChecker
    {
        /// <param name="quiet">为真时不写日志，只更新状态，供操作后的静默刷新使用。</param>
        public static EnvResult Check(Logger log, bool quiet = false)
        {
            var r = new EnvResult();
            Action<string> W = quiet ? (Action<string>)(s => { }) : (s => log.Write(s));

            r.IsAdmin = IsAdmin();
            W(Lang.T("LogAdmin"));

            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT Name, DriverVersion FROM Win32_VideoController"))
                {
                    foreach (ManagementObject mo in searcher.Get())
                    {
                        string name = Convert.ToString(mo["Name"]);
                        if (!string.IsNullOrEmpty(name) &&
                            name.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            r.HasNvidiaGpu = true;
                            r.GpuName = name.Trim();
                            r.GpuShortName = ShortName(r.GpuName);
                            r.GpuDriverWin = Convert.ToString(mo["DriverVersion"]);
                            r.GpuDriver = ResolveDriverVersion(r.GpuDriverWin);
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                W("WMI: " + ex.Message);
            }

            if (r.HasNvidiaGpu)
                W(Lang.T("LogDriver", r.GpuShortName + " / " + r.GpuDriver));
            else
                W(Lang.T("LogDriver", Lang.T("NoDriver")));

            r.NvStatus = ServiceManager.GetStatus(ServiceManager.NvDisplay);
            r.NvStart = ServiceManager.GetStartValue(ServiceManager.NvDisplay);
            W(Lang.T("LogNvSvc", RunText(r.NvStatus)));

            r.FwStatus = ServiceManager.GetStatus(ServiceManager.Mpssvc);
            r.FwStart = ServiceManager.GetStartValue(ServiceManager.Mpssvc);
            W(Lang.T("LogFirewall", RunText(r.FwStatus)));

            string ver = QueryPanelVersion();
            r.PanelInstalled = !string.IsNullOrEmpty(ver);
            r.PanelVersion = ver ?? string.Empty;
            W(Lang.T("LogPanel",
                r.PanelInstalled ? Lang.T("Installed") + " " + r.PanelVersion : Lang.T("NotInstalled")));

            if (!r.HasNvidiaGpu) r.Blockers.Add(Lang.T("NoDriver"));
            if (r.FwStatus != ServiceControllerStatus.Running) r.Blockers.Add(Lang.T("FirewallNotRun"));
            if (r.NvStatus != ServiceControllerStatus.Running) r.Blockers.Add(Lang.T("NvNotRun"));
            r.CanInstall = r.Blockers.Count == 0;

            W(r.CanInstall ? Lang.T("EnvPass") : Lang.T("EnvFail"));
            foreach (var b in r.Blockers) W("  - " + b);
            W(Lang.T("LogCheckDone"));

            return r;
        }

        /// <summary>服务状态只分运行与未运行两种，不再显示启动类型。</summary>
        private static string RunText(ServiceControllerStatus? st)
        {
            return st == ServiceControllerStatus.Running ? Lang.T("Running") : Lang.T("NotRunning");
        }

        /// <summary>去掉厂商前缀，只留型号，供窄界面显示。</summary>
        public static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return full;
            string[] prefixes = { "NVIDIA GeForce ", "NVIDIA ", "GeForce " };
            foreach (var p in prefixes)
            {
                if (full.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                    return full.Substring(p.Length).Trim();
            }
            return full.Trim();
        }

        /// <summary>优先取 nvidia-smi 的版本号，其次由 Windows 格式换算，最后回退原值。</summary>
        public static string ResolveDriverVersion(string winVersion)
        {
            string smi = QueryNvidiaSmi();
            if (!string.IsNullOrEmpty(smi)) return smi;

            string conv = ConvertWindowsToNvidia(winVersion);
            if (!string.IsNullOrEmpty(conv)) return conv;

            return winVersion ?? string.Empty;
        }

        /// <summary>32.0.16.2147 换算为 621.47：后两段拼接，取末五位拆分。</summary>
        public static string ConvertWindowsToNvidia(string winVersion)
        {
            if (string.IsNullOrEmpty(winVersion)) return null;
            var parts = winVersion.Split('.');
            if (parts.Length != 4) return null;

            string combined = parts[2] + parts[3];
            if (combined.Length < 5) return null;

            string tail = combined.Substring(combined.Length - 5);
            return tail.Substring(0, 3) + "." + tail.Substring(3, 2);
        }

        private static string QueryNvidiaSmi()
        {
            string[] candidates = { "nvidia-smi", @"C:\Windows\System32\nvidia-smi.exe" };
            foreach (var exe in candidates)
            {
                try
                {
                    var psi = new ProcessStartInfo(exe,
                        "--query-gpu=driver_version --format=csv,noheader");
                    psi.UseShellExecute = false;
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    psi.CreateNoWindow = true;
                    using (var p = Process.Start(psi))
                    {
                        string output = p.StandardOutput.ReadToEnd();
                        if (!p.WaitForExit(6000)) { try { p.Kill(); } catch { } continue; }
                        if (p.ExitCode != 0) continue;
                        string first = output.Trim().Split('\n')[0].Trim();
                        if (!string.IsNullOrEmpty(first)) return first;
                    }
                }
                catch { }
            }
            return null;
        }

        public static string QueryPanelVersion()
        {
            try
            {
                const string cmd =
                    "$p=Get-AppxPackage -Name NVIDIACorp.NVIDIAControlPanel -ErrorAction SilentlyContinue;" +
                    "if($p){$p.Version.ToString()}";
                var psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -Command \"" + cmd + "\"");
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                using (var p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(20000);
                    return output;
                }
            }
            catch { return string.Empty; }
        }

        public static bool IsAdmin()
        {
            try
            {
                var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }
}
