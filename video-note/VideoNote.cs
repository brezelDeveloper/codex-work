using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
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
            if (!File.Exists(video))
            {
                MessageBox.Show("프로그램과 같은 폴더에 video.mp4를 넣어 주세요.", "영상 찾기");
                return;
            }
            RunPlayer(video, request);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")]
    static extern bool RegisterShellHookWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool DeregisterShellHookWindow(IntPtr window);

    enum Phase { Intro, Choice, Ambient, Burst, Finale }
    readonly Window window = CreateWindow();
    readonly MediaElement player = new MediaElement {
        LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform
    };
    readonly DispatcherTimer timer = new DispatcherTimer();
    readonly Random random = new Random();
    Phase phase;
    int remaining;
    bool clipPlaying;
    HwndSource source;
    int shellMessage;

    static void RunPlayer(string video, EventWaitHandle request)
    {
        var app = new Application();
        var show = new VideoNote();
        show.window.Content = show.player;
        show.player.MediaEnded += delegate { show.VideoEnded(); };
        show.player.MediaFailed += delegate(object sender, ExceptionRoutedEventArgs e) {
            show.timer.Stop();
            MessageBox.Show(show.window, "영상을 재생할 수 없습니다.\n" + e.ErrorException.Message, "재생 오류");
            show.window.Close();
        };
        show.timer.Tick += delegate { show.OnTimer(); };
        show.window.Loaded += delegate { show.player.Source = new Uri(video); show.player.Play(); };
        show.window.Closing += delegate { show.timer.Stop(); show.StopListening(); show.player.Close(); };
        var listener = ThreadPool.RegisterWaitForSingleObject(request, delegate {
            app.Dispatcher.BeginInvoke(new Action(app.Shutdown));
        }, null, Timeout.Infinite, true);
        try { app.Run(show.window); }
        finally { listener.Unregister(null); }
    }

    void VideoEnded()
    {
        if (phase == Phase.Finale) { window.Close(); return; }
        if (phase != Phase.Intro) return;
        phase = Phase.Choice;
        var panel = new StackPanel {
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        panel.Children.Add(new TextBlock {
            Text = "새 창을 열거나 기다리면 랩 효과음이 나고, 마지막에 영상이 한 번 더 재생됩니다.\n언제든 같은 파일을 다시 실행하면 종료됩니다.",
            Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, MaxWidth = 460, Margin = new Thickness(12)
        });
        var start = new Button { Content = "효과음 모드 시작", Padding = new Thickness(10) };
        var quit = new Button { Content = "끝내기", Padding = new Thickness(10) };
        start.Click += delegate { StartAmbient(); };
        quit.Click += delegate { window.Close(); };
        panel.Children.Add(start);
        panel.Children.Add(quit);
        window.Content = panel;
    }

    void StartAmbient()
    {
        var handle = new WindowInteropHelper(window).Handle;
        source = HwndSource.FromHwnd(handle);
        shellMessage = RegisterWindowMessage("SHELLHOOK");
        if (shellMessage == 0 || !RegisterShellHookWindow(handle)) {
            source = null;
            MessageBox.Show(window, "새 창 알림을 받을 수 없어 효과음 모드를 종료합니다.", "우사기");
            window.Close();
            return;
        }
        source.AddHook(WindowEvent);
        phase = Phase.Ambient;
        remaining = random.Next(3, 6);
        window.Title = "우사기 효과음 · 같은 파일을 다시 실행하면 종료";
        window.WindowState = WindowState.Minimized;
        window.Content = new TextBlock {
            Text = window.Title, Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
        };
        Schedule(random.Next(4000, 9001));
    }

    IntPtr WindowEvent(IntPtr hwnd, int message, IntPtr kind, IntPtr target, ref bool handled)
    {
        const int WindowCreated = 1;
        if (message == shellMessage && kind.ToInt64() == WindowCreated && target != hwnd &&
            phase == Phase.Ambient && !clipPlaying)
            PlayClip();
        return IntPtr.Zero;
    }

    void StopListening()
    {
        if (source == null) return;
        DeregisterShellHookWindow(source.Handle);
        source.RemoveHook(WindowEvent);
        source = null;
    }

    void Schedule(int milliseconds)
    {
        timer.Stop();
        timer.Interval = TimeSpan.FromMilliseconds(milliseconds);
        timer.Start();
    }

    void PlayClip()
    {
        int length = phase == Phase.Burst ? 550 : 900;
        double duration = player.NaturalDuration.HasTimeSpan ? player.NaturalDuration.TimeSpan.TotalMilliseconds : 0;
        player.Position = TimeSpan.FromMilliseconds(random.NextDouble() * Math.Max(0, duration - length - 100));
        player.Volume = 0.3;
        clipPlaying = true;
        player.Play();
        Schedule(length);
    }

    void OnTimer()
    {
        timer.Stop();
        if (!clipPlaying) { PlayClip(); return; }
        player.Pause();
        clipPlaying = false;
        if (--remaining == 0) {
            if (phase == Phase.Burst) {
                phase = Phase.Finale;
                window.Content = player;
                window.Title = "영상";
                window.WindowState = WindowState.Normal;
                player.Position = TimeSpan.Zero;
                player.Volume = 0.5;
                player.Play();
                return;
            }
            StopListening();
            phase = Phase.Burst;
            remaining = 5;
        }
        Schedule(phase == Phase.Burst ? 140 : random.Next(4000, 9001));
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
