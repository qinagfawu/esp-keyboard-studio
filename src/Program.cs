using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace EspKeyboardStudio
{
    internal static class Program
    {
        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        private const string ShowEventName = "Local\\EspKeyboardStudio.Show";

        [STAThread]
        private static void Main()
        {
            Log("start package=" + (AppIdentity.HasPackageIdentity ? AppIdentity.GetFullName() : "(none)") +
                " base=" + AppDomain.CurrentDomain.BaseDirectory +
                " settings=" + AppSettings.GetDefaultPath());
            bool highResTimer = false;
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                timeBeginPeriod(1);
                highResTimer = true;
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Log("UI exception: " + e.Exception.ToString());
                    MessageBox.Show(
                        "ESP-KeyBoard Studio 发生未处理的错误：\r\n\r\n" + e.Exception.Message,
                        "ESP-KeyBoard Studio",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                };

                bool createdNew;
                using (Mutex mutex = new Mutex(true, "Local\\EspKeyboardStudio", out createdNew))
                {
                    if (!createdNew)
                    {
                        if (SignalExistingInstance())
                        {
                            Log("signaled existing instance");
                            return;
                        }
                        Log("already running, signal failed");
                        MessageBox.Show(
                            "ESP-KeyBoard Studio 已经在运行，但未能把已有窗口唤到前台。请检查系统托盘（包括 \"^\" 展开区）或任务管理器中的 EspKeyboardStudio 进程。",
                            "ESP-KeyBoard Studio",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return;
                    }

                    using (EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                    {
                        AppSettings settings = AppSettings.Load(AppSettings.GetDefaultPath());
                        SpectrumAnalyzer analyzer = new SpectrumAnalyzer();
                        WasapiLoopback loopback = new WasapiLoopback();
                        EffectEngine engine = new EffectEngine(settings, analyzer);

                        using (MainForm form = new MainForm(settings, analyzer, loopback, engine))
                        {
                            // 强制创建窗口句柄，这样重复启动时的唤出请求在消息循环开始前也能排队。
                            IntPtr unused = form.Handle;
                            StartShowListener(form, showEvent);
                            // 后台高频轮询按键状态，供打字涟漪使用；不安装全局键盘钩子，不干扰其他程序输入。
                            GlobalKeyPoller.Start();
                            try
                            {
                                Application.Run(form);
                            }
                            finally
                            {
                                GlobalKeyPoller.Stop();
                            }
                        }
                        Log("normal exit");
                    }
                }
            }
            catch (Exception ex)
            {
                Log("FATAL: " + ex.ToString());
                MessageBox.Show(
                    "ESP-KeyBoard Studio 启动失败：\r\n\r\n" + ex.Message,
                    "ESP-KeyBoard Studio",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                if (highResTimer)
                    timeEndPeriod(1);
            }
        }

        private static bool SignalExistingInstance()
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    using (EventWaitHandle showEvent = EventWaitHandle.OpenExisting(ShowEventName))
                    {
                        showEvent.Set();
                        return true;
                    }
                }
                catch (WaitHandleCannotBeOpenedException)
                {
                    Thread.Sleep(50);
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            }
            return false;
        }

        private static void StartShowListener(MainForm form, EventWaitHandle showEvent)
        {
            Thread listener = new Thread(delegate()
            {
                try
                {
                    while (true)
                    {
                        if (!showEvent.WaitOne(500))
                            continue;
                        if (form.IsDisposed)
                            break;
                        try
                        {
                            form.BeginInvoke(new MethodInvoker(delegate
                            {
                                if (!form.IsDisposed)
                                    form.ShowMainWindow();
                            }));
                        }
                        catch (ObjectDisposedException)
                        {
                            break;
                        }
                        catch (InvalidOperationException)
                        {
                        }
                    }
                }
                catch (ObjectDisposedException)
                {
                }
            });
            listener.IsBackground = true;
            listener.Name = "ESP-KeyBoard show listener";
            listener.Start();
        }

        internal static void Log(string text)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + text + Environment.NewLine;
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EspKeyboardStudio");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "app.log"), line);
            }
            catch
            {
            }
            try
            {
                File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.log"), line);
            }
            catch
            {
            }
        }
    }
}
