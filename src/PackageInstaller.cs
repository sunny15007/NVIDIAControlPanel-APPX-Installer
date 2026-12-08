using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace NvidiaPanelTool
{
    /// <summary>释放嵌入的 appx 并部署，最终以实际注册结果判定成败。</summary>
    public static class PackageInstaller
    {
        public static bool Install(Logger log, out string error)
        {
            error = null;
            string tempFile = Path.Combine(Path.GetTempPath(),
                "NCP_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".appx");

            try
            {
                long size;
                if (!ExtractEmbedded(tempFile, out size, out error)) return false;
                log.Write(Lang.T("LogExtract", size.ToString("N0")));

                log.Write(Lang.T("LogDeploy"));
                if (!Deploy(tempFile, out error)) return false;

                string ver = EnvironmentChecker.QueryPanelVersion();
                bool ok = !string.IsNullOrEmpty(ver);
                log.Write(Lang.T("LogVerify", ok ? Lang.T("Installed") + " " + ver : Lang.T("NotInstalled")));
                if (!ok)
                {
                    error = "registration check failed";
                    return false;
                }

                log.Write(Lang.T("LogInstallOk", ver));
                return true;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                    log.Write(Lang.T("LogCleanup"));
                }
                catch { }
            }
        }

        private static bool ExtractEmbedded(string target, out long size, out string error)
        {
            size = 0;
            error = null;
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                string resName = asm.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("NVIDIAControlPanel.appx", StringComparison.OrdinalIgnoreCase));
                if (resName == null)
                {
                    error = "embedded appx not found";
                    return false;
                }
                using (var src = asm.GetManifestResourceStream(resName))
                {
                    if (src == null) { error = "resource stream is null"; return false; }
                    using (var dst = File.Create(target))
                    {
                        src.CopyTo(dst);
                        size = dst.Length;
                    }
                }
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        /// <summary>显示真实 PowerShell 窗口执行部署，失败时红字保留原文并倒计时关闭。</summary>
        private static bool Deploy(string appxPath, out string error)
        {
            error = null;
            string errFile = Path.Combine(Path.GetTempPath(),
                "NCP_err_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt");

            try
            {
                string qa = appxPath.Replace("'", "''");
                string qe = errFile.Replace("'", "''");

                string script =
                    "try {" +
                    " Add-AppxPackage -Path '" + qa + "' -ForceUpdateFromAnyVersion -ErrorAction Stop;" +
                    " Write-Host '';" +
                    " Write-Host '安装完成' -ForegroundColor Green;" +
                    " $code=0; $wait=2" +
                    "} catch {" +
                    " $msg=$_.Exception.Message;" +
                    " Write-Host '';" +
                    " Write-Host '安装失败：' -ForegroundColor Red;" +
                    " Write-Host $msg -ForegroundColor Red;" +
                    " $msg | Out-File -FilePath '" + qe + "' -Encoding UTF8;" +
                    " $code=1; $wait=15" +
                    "};" +
                    "for($i=$wait; $i -gt 0; $i--){" +
                    " Write-Host (\"`r窗口将在 $i 秒后自动关闭...\") -NoNewline;" +
                    " Start-Sleep -Seconds 1" +
                    "};" +
                    "exit $code";

                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

                var psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = false;              // [尺寸] 显示真实控制台窗口
                psi.RedirectStandardOutput = false;
                psi.RedirectStandardError = false;

                using (var p = Process.Start(psi))
                {
                    if (!p.WaitForExit(300000))
                    {
                        try { p.Kill(); } catch { }
                        error = "timeout";
                        return false;
                    }

                    if (p.ExitCode != 0)
                    {
                        try
                        {
                            if (File.Exists(errFile))
                                error = File.ReadAllText(errFile).Trim();
                        }
                        catch { }
                        if (string.IsNullOrEmpty(error)) error = "exit code " + p.ExitCode;
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception ex) { error = ex.Message; return false; }
            finally
            {
                try { if (File.Exists(errFile)) File.Delete(errFile); } catch { }
            }
        }
    }
}
