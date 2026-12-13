using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace GlassControls
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "GlassControls.SingleInstance.v2", out created))
            {
                if (!created)
                {
                    MessageBox.Show("Glass Controls ya está abierto.", "Glass Controls",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    Native.SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log(e.Exception); };
                    AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                    {
                        Log(e.ExceptionObject as Exception);
                    };

                    // Open compact (about 732x446); the window is resizable and
                    // keeps the 1180:720 canvas ratio. Shrink only on tiny screens.
                    Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                    float scale = 0.62f;
                    float fit = Math.Min((wa.Width - 40f) / L.W, (wa.Height - 40f) / L.H);
                    if (scale > fit) scale = fit;
                    if (scale < 0.5f) scale = 0.5f;
                    Ui.Scale = scale;

                    if (Loc.LoadCode() == null)
                    {
                        using (LanguageForm picker = new LanguageForm(false))
                        {
                            picker.ShowDialog();
                            if (!picker.Chosen) Loc.Save(0);
                        }
                    }

                    Application.Run(new MainForm(ProfileStore.Load()));
                }
                catch (Exception ex)
                {
                    Log(ex);
                    MessageBox.Show("No se pudo iniciar Glass Controls:\r\n" + ex.Message, "Glass Controls",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        static void Log(Exception ex)
        {
            if (ex == null) return;
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GlassControls");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "error.log"),
                    DateTime.Now.ToString("s") + "  " + ex + "\r\n\r\n");
            }
            catch { }
        }
    }
}
