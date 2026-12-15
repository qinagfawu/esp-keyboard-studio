using System;
using System.Drawing;
using System.Windows.Forms;

namespace EspKeyboardStudioTools
{
    internal static class TrayProbe
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            NotifyIcon icon = new NotifyIcon();
            icon.Icon = SystemIcons.Application;
            icon.Text = "TrayProbe";
            icon.Visible = true;

            ApplicationContext context = new ApplicationContext();
            Timer timer = new Timer();
            timer.Interval = 15000;
            timer.Tick += delegate
            {
                timer.Stop();
                icon.Visible = false;
                icon.Dispose();
                context.ExitThread();
            };
            timer.Start();
            Application.Run(context);
        }
    }
}
