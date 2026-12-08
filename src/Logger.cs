using System;
using System.IO;
using System.Text;

namespace NvidiaPanelTool
{
    /// <summary>把每条操作记录同时写入界面与文本文件。</summary>
    public class Logger
    {
        private readonly string _logFile;
        private readonly object _lock = new object();

        /// <summary>每写一行触发一次，订阅方负责切回 UI 线程。</summary>
        public event Action<string> LineWritten;

        public Logger()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
            try { Directory.CreateDirectory(dir); } catch { }
            _logFile = Path.Combine(dir, "install_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log");
        }

        public string LogDirectory
        {
            get { return Path.GetDirectoryName(_logFile); }
        }

        public void Write(string message)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + message;
            lock (_lock)
            {
                try
                {
                    File.AppendAllText(_logFile, line + Environment.NewLine, new UTF8Encoding(true));
                }
                catch { }
            }
            var handler = LineWritten;
            if (handler != null) handler(line);
        }
    }
}
