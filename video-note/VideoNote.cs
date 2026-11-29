using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

class VideoNote
{
    [STAThread]
    static void Main()
    {
        string folder = AppDomain.CurrentDomain.BaseDirectory;
        string video = Path.Combine(folder, "video.mp4");
        if (!File.Exists(video))
        {
            MessageBox.Show("프로그램과 같은 폴더에 video.mp4를 넣어 주세요.", "영상 찾기");
            return;
        }

        string signalName;
        using (var hash = SHA256.Create())
        {
            byte[] path = Encoding.UTF8.GetBytes(video.ToUpperInvariant());
            signalName = @"Local\VideoNote-" + BitConverter.ToString(hash.ComputeHash(path));
        }
        bool firstLaunch;
        using (var request = new EventWaitHandle(false, EventResetMode.AutoReset, signalName, out firstLaunch))
        {
            if (!firstLaunch)
            {
                request.Set();
                return;
            }
            RunPlayer(video, request);
        }
    }

    static void RunPlayer(string video, EventWaitHandle request)
    {
        var app = new Application();
        var player = new MediaElement {
            LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform
        };
        var window = CreateWindow();
        window.Content = player;
        player.MediaEnded += delegate {
            player.Position = TimeSpan.Zero;
            player.Play();
        };
        player.MediaFailed += delegate(object sender, ExceptionRoutedEventArgs e) {
            MessageBox.Show(window, "영상을 재생할 수 없습니다.\n" + e.ErrorException.Message, "재생 오류");
            window.Close();
        };
        window.Loaded += delegate { player.Source = new Uri(video); player.Play(); };

        Action showHere = delegate {
            if (!window.IsVisible || app.Dispatcher.HasShutdownStarted) return;
            var previous = window;
            window = CreateWindow();
            previous.Content = null;
            window.Content = player;
            window.Show();
            app.MainWindow = window;
            previous.Close();
        };
        var listener = ThreadPool.RegisterWaitForSingleObject(request, delegate {
            app.Dispatcher.BeginInvoke(showHere);
        }, null, Timeout.Infinite, false);
        try { app.Run(window); }
        finally { listener.Unregister(null); player.Close(); }
    }

    static Window CreateWindow()
    {
        const double travel = 8;
        var window = new Window {
            Title = "영상", Background = Brushes.Black,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -travel, Top = -travel,
            Width = SystemParameters.PrimaryScreenWidth + 2 * travel,
            Height = SystemParameters.PrimaryScreenHeight + 2 * travel
        };
        var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        settle.Tick += delegate {
            settle.Stop();
            window.Left = window.Top = -travel;
        };
        Point lastPointer = new Point(double.NaN, double.NaN);
        window.MouseMove += delegate(object sender, System.Windows.Input.MouseEventArgs e) {
            Point local = e.GetPosition(window);
            Point screen = window.PointToScreen(local);
            if (screen == lastPointer) return;
            lastPointer = screen;
            window.Left = local.X < window.ActualWidth / 2 ? 0 : -2 * travel;
            window.Top = local.Y < window.ActualHeight / 2 ? 0 : -2 * travel;
            settle.Stop();
            settle.Start();
        };
        window.Closed += delegate { settle.Stop(); };
        return window;
    }
}
