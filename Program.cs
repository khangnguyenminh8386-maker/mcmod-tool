using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MCModTool
{
    internal static class Program
    {
        /// <summary>True khi tien trinh chay o quyen thap (vd. exe nam trong thu muc bi gan nhan Low Integrity)
        /// nen khong ghi duoc vao thu muc nguoi dung / Temp — chi ghi duoc vao AppData\LocalLow.</summary>
        public static bool WriteRestricted;

        public static string LowSaveDirectory
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "MCModTool"); }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += Application_ThreadException;
                AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

                WriteRestricted = !CanWriteSomewhere();

                string startup = null;
                if (args != null && args.Length > 0 && File.Exists(args[0]) &&
                    args[0].EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                {
                    startup = args[0];
                }

                Application.Run(new MainForm(startup));
            }
            catch (Exception ex)
            {
                ReportError(ex);
            }
        }

        /// <summary>Thu ghi 1 file nho vao thu muc nguoi dung / Temp. False = tien trinh bi chan ghi o moi noi.</summary>
        public static bool CanWriteSomewhere()
        {
            string[] dirs = new string[]
            {
                Path.GetTempPath(),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            };
            foreach (string d in dirs)
            {
                if (string.IsNullOrEmpty(d)) continue;
                string probe = Path.Combine(d, ".mcmodtool_probe_" + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    File.WriteAllBytes(probe, new byte[] { 1 });
                    try { File.Delete(probe); } catch { }
                    return true;
                }
                catch { }
            }
            return false;
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportError(e.Exception);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ReportError(e.ExceptionObject as Exception);
        }

        private static void ReportError(Exception ex)
        {
            string message = ex == null ? "Lỗi không xác định." : ex.ToString();
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                string log = Path.Combine(dir, "MCModTool-error.log");
                File.AppendAllText(log, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "]\r\n" + message + "\r\n\r\n");
            }
            catch
            {
                // không ghi được log thì thôi
            }
            try
            {
                MessageBox.Show("Tool gặp lỗi:\n\n" + (ex == null ? message : ex.Message) +
                    "\n\nChi tiết đã ghi vào file MCModTool-error.log cạnh file exe.",
                    "MC Mod Tool - Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
                // bỏ qua
            }
        }
    }
}
