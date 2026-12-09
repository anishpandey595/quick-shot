using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace QuickShot
{
    internal static class NativeMethods
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;

        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }

    internal sealed class FlashOverlayForm : Form
    {
        private readonly System.Windows.Forms.Timer _fadeTimer;
        private double _opacity = 0.28;

        public FlashOverlayForm(Rectangle bounds)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            BackColor = Color.Black;
            ShowInTaskbar = false;
            TopMost = true;
            Opacity = _opacity;

            _fadeTimer = new System.Windows.Forms.Timer();
            _fadeTimer.Interval = 15;
            _fadeTimer.Tick += OnFadeTick;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT |
                              NativeMethods.WS_EX_NOACTIVATE |
                              NativeMethods.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _fadeTimer.Start();
        }

        private void OnFadeTick(object sender, EventArgs e)
        {
            _opacity -= 0.03;
            if (_opacity <= 0.0)
            {
                _fadeTimer.Stop();
                Opacity = 0.0;
                Close();
                return;
            }
            Opacity = _opacity;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _fadeTimer != null)
            {
                _fadeTimer.Stop();
                _fadeTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class ShutterAudio
    {
        private static readonly byte[] ShutterWavBytes = BuildShutterWav();

        public static void PlayAsync()
        {
            MemoryStream stream = new MemoryStream(ShutterWavBytes, false);
            SoundPlayer player = new SoundPlayer(stream);
            player.Play();
        }

        private static byte[] BuildShutterWav()
        {
            const int sampleRate = 44100;
            const int durationMs = 150;
            int numSamples = (sampleRate * durationMs) / 1000;
            byte[] wav = new byte[44 + numSamples * 2];

            // RIFF header (PCM, 1 channel, 16-bit, 44100 Hz)
            WriteAscii(wav, 0, "RIFF");
            WriteInt32(wav, 4, 36 + numSamples * 2);
            WriteAscii(wav, 8, "WAVE");
            WriteAscii(wav, 12, "fmt ");
            WriteInt32(wav, 16, 16);
            WriteInt16(wav, 20, 1);
            WriteInt16(wav, 22, 1);
            WriteInt32(wav, 24, sampleRate);
            WriteInt32(wav, 28, sampleRate * 2);
            WriteInt16(wav, 32, 2);
            WriteInt16(wav, 34, 16);
            WriteAscii(wav, 36, "data");
            WriteInt32(wav, 40, numSamples * 2);

            uint rng = 0x13579BDFu;
            for (int i = 0; i < numSamples; i++)
            {
                double tMs = (i * 1000.0) / sampleRate;
                double sample = 0.0;

                // First mechanical shutter blade click (0 - 22ms)
                if (tMs < 22.0)
                {
                    double env = Math.Exp(-tMs / 4.2);
                    rng = rng * 1664525u + 1013904223u;
                    double noise = ((int)(rng >> 16) / 32768.0) - 1.0;
                    double body = Math.Sin(2.0 * Math.PI * 380.0 * (tMs / 1000.0)) * 0.45 +
                                  Math.Sin(2.0 * Math.PI * 1950.0 * (tMs / 1000.0)) * 0.35;
                    sample += env * (noise * 0.65 + body) * 0.72;
                }

                // Second return shutter click (52 - 78ms)
                if (tMs >= 52.0 && tMs < 78.0)
                {
                    double dt = tMs - 52.0;
                    double env = Math.Exp(-dt / 4.8);
                    rng = rng * 1664525u + 1013904223u;
                    double noise = ((int)(rng >> 16) / 32768.0) - 1.0;
                    double body = Math.Sin(2.0 * Math.PI * 460.0 * (dt / 1000.0)) * 0.40 +
                                  Math.Sin(2.0 * Math.PI * 2350.0 * (dt / 1000.0)) * 0.35;
                    sample += env * (noise * 0.60 + body) * 0.60;
                }

                if (sample > 1.0) sample = 1.0;
                if (sample < -1.0) sample = -1.0;
                short pcm = (short)(sample * 32767.0);
                WriteInt16(wav, 44 + i * 2, pcm);
            }

            return wav;
        }

        private static void WriteAscii(byte[] buf, int offset, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                buf[offset + i] = (byte)text[i];
            }
        }

        private static void WriteInt32(byte[] buf, int offset, int value)
        {
            buf[offset] = (byte)(value & 0xFF);
            buf[offset + 1] = (byte)((value >> 8) & 0xFF);
            buf[offset + 2] = (byte)((value >> 16) & 0xFF);
            buf[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private static void WriteInt16(byte[] buf, int offset, short value)
        {
            buf[offset] = (byte)(value & 0xFF);
            buf[offset + 1] = (byte)((value >> 8) & 0xFF);
        }
    }

    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int HotkeyId = 0x5153; // "QS"
        private readonly Action _onHotkey;
        private bool _registered;

        public HotkeyWindow(Action onHotkey)
        {
            _onHotkey = onHotkey;
            CreateHandle(new CreateParams());
            _registered = NativeMethods.RegisterHotKey(
                Handle,
                HotkeyId,
                NativeMethods.MOD_ALT,
                (uint)Keys.Q);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                if (_onHotkey != null)
                {
                    _onHotkey();
                }
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (_registered && Handle != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyId);
                _registered = false;
            }
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }

    internal static class Program
    {
        private const string TrayMutexName = @"Local\QuickShotTrayMutex";

        [STAThread]
        private static void Main(string[] args)
        {
            NativeMethods.SetProcessDPIAware();

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--tray", StringComparison.OrdinalIgnoreCase))
            {
                RunTrayMode();
                return;
            }

            CaptureAndSave(waitForFeedback: true);
        }

        private static string GetScreenshotsFolder()
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            string folder = Path.Combine(pictures, "Screenshots");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        private static void CaptureAndSave(bool waitForFeedback)
        {
            Thread.Sleep(150);

            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            using (Bitmap bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);
                }

                Clipboard.SetDataObject(bmp, true);

                // Trigger shutter sound + subtle dark flash immediately after capture/clipboard copy
                Stopwatch feedbackWatch = Stopwatch.StartNew();
                ShutterAudio.PlayAsync();

                if (waitForFeedback)
                {
                    using (FlashOverlayForm flash = new FlashOverlayForm(bounds))
                    {
                        Application.Run(flash);
                    }
                }
                else
                {
                    FlashOverlayForm flash = new FlashOverlayForm(bounds);
                    flash.FormClosed += delegate { flash.Dispose(); };
                    flash.Show();
                }

                string folder = GetScreenshotsFolder();
                string fileName = string.Format("QuickShot_{0}.png", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                string fullPath = Path.Combine(folder, fileName);
                bmp.Save(fullPath, ImageFormat.Png);

                if (waitForFeedback)
                {
                    int remaining = 180 - (int)feedbackWatch.ElapsedMilliseconds;
                    if (remaining > 0)
                    {
                        Thread.Sleep(remaining);
                    }
                }
            }
        }

        private static void RunTrayMode()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, TrayMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                ContextMenuStrip menu = new ContextMenuStrip();

                ToolStripMenuItem captureItem = new ToolStripMenuItem("Take Screenshot Now (Alt+Q)");
                captureItem.Click += delegate { CaptureAndSave(waitForFeedback: false); };

                ToolStripMenuItem openFolderItem = new ToolStripMenuItem("Open Screenshots Folder");
                openFolderItem.Click += delegate
                {
                    string folder = GetScreenshotsFolder();
                    Process.Start("explorer.exe", folder);
                };

                ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
                exitItem.Click += delegate { Application.ExitThread(); };

                menu.Items.Add(captureItem);
                menu.Items.Add(openFolderItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(exitItem);

                using (NotifyIcon trayIcon = new NotifyIcon())
                using (HotkeyWindow hotkeyWindow = new HotkeyWindow(delegate { CaptureAndSave(waitForFeedback: false); }))
                {
                    trayIcon.Icon = appIcon;
                    trayIcon.Text = "QuickShot (Alt+Q)";
                    trayIcon.ContextMenuStrip = menu;
                    trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
                    {
                        if (e.Button == MouseButtons.Left)
                        {
                            CaptureAndSave(waitForFeedback: false);
                        }
                    };
                    trayIcon.Visible = true;

                    Application.Run();
                    trayIcon.Visible = false;
                }

                if (appIcon != null)
                {
                    appIcon.Dispose();
                }
                menu.Dispose();
                GC.KeepAlive(mutex);
            }
        }
    }
}
