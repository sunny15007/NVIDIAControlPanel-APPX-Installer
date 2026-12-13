using System;
using System.Diagnostics;
using System.ServiceProcess;
using Microsoft.Win32;

namespace NvidiaPanelTool
{
    /// <summary>服务的查询、启动类型修改与启停。</summary>
    public static class ServiceManager
    {
        public const string Mpssvc = "mpssvc";
        public const string Bfe = "bfe";
        public const string NvDisplay = "NVDisplay.ContainerLocalSystem";

        /// <summary>服务是否存在于本机。</summary>
        public static bool Exists(string name)
        {
            try
            {
                using (var sc = new ServiceController(name))
                {
                    var ignored = sc.Status;
                    return true;
                }
            }
            catch { return false; }
        }

        public static ServiceControllerStatus? GetStatus(string name)
        {
            try
            {
                using (var sc = new ServiceController(name))
                    return sc.Status;
            }
            catch { return null; }
        }

        /// <summary>读取注册表 Start 值：2 自动，3 手动，4 禁用。读不到返回 -1。</summary>
        public static int GetStartValue(string name)
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + name, false))
                {
                    if (key == null) return -1;
                    object v = key.GetValue("Start");
                    if (v == null) return -1;
                    return Convert.ToInt32(v);
                }
            }
            catch { return -1; }
        }

        /// <summary>用 sc config 改启动类型。走 SCM，改完状态查询即刻正确。</summary>
        public static bool SetStartValue(string name, int value, out string output)
        {
            string word = value == 4 ? "disabled" : (value == 2 ? "auto" : (value == 3 ? "demand" : null));
            output = string.Empty;
            if (word == null) { output = "invalid start value: " + value; return false; }
            try
            {
                var psi = new ProcessStartInfo("sc.exe", "config " + name + " start= " + word);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                using (var p = Process.Start(psi))
                {
                    output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(15000);
                    return p.ExitCode == 0;
                }
            }
            catch (Exception ex) { output = ex.Message; return false; }
        }

        public static bool Start(string name, out string error)
        {
            error = null;
            try
            {
                using (var sc = new ServiceController(name))
                {
                    if (sc.Status == ServiceControllerStatus.Running) return true;
                    if (sc.Status != ServiceControllerStatus.StartPending) sc.Start();
                    sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(25));
                    return true;
                }
            }
            catch (Exception ex)
            {
                // 抛异常不等于没起来，可能是等待超时。复查实际状态，避免误报。
                if (GetStatus(name) == ServiceControllerStatus.Running) return true;
                error = ex.Message;
                return false;
            }
        }

        public static bool Stop(string name, out string error)
        {
            error = null;
            try
            {
                using (var sc = new ServiceController(name))
                {
                    if (sc.Status == ServiceControllerStatus.Stopped) return true;
                    if (sc.Status != ServiceControllerStatus.StopPending) sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(25));
                    return true;
                }
            }
            catch (Exception ex)
            {
                // 同上，异常后复查，已停止即视为成功。
                if (GetStatus(name) == ServiceControllerStatus.Stopped) return true;
                error = ex.Message;
                return false;
            }
        }

        /// <summary>直接写注册表改 Start 值。mpssvc 的 SCM 权限受限，sc config 会报拒绝访问 5。</summary>
        public static bool SetStartValueDirect(string name, int value, out string error)
        {
            error = null;
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Services\" + name, true))
                {
                    if (key == null) { error = "registry key not found"; return false; }
                    key.SetValue("Start", value, RegistryValueKind.DWord);
                    return true;
                }
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        /// <summary>该服务是否接受停止请求。mpssvc 为 false。</summary>
        public static bool AcceptsStop(string name)
        {
            try
            {
                using (var sc = new ServiceController(name))
                {
                    var ignored = sc.CanStop;
                    return sc.CanStop;
                }
            }
            catch { return false; }
        }

        public static string StatusText(ServiceControllerStatus? st)
        {
            if (st == null) return Lang.T("NotFound");
            switch (st.Value)
            {
                case ServiceControllerStatus.Running: return Lang.T("Running");
                case ServiceControllerStatus.Stopped: return Lang.T("Stopped");
                case ServiceControllerStatus.StartPending: return Lang.T("Starting");
                case ServiceControllerStatus.StopPending: return Lang.T("Stopping");
                default: return st.Value.ToString();
            }
        }

        public static string StartValueText(int v)
        {
            switch (v)
            {
                case 2: return Lang.T("AutoStart");
                case 3: return Lang.T("ManualStart");
                case 4: return Lang.T("DisabledStart");
                default: return Lang.T("NotFound");
            }
        }
    }
}
