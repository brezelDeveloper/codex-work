using System;
using System.IO;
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

        var player = new MediaElement { LoadedBehavior = MediaState.Manual, Stretch = Stretch.Uniform };
        const double travel = 8;
        var exit = new Button {
            Content = "강제 종료", MinWidth = 108, MinHeight = 44, Margin = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom
        };
        var scene = new Grid();
        scene.Children.Add(player);
        scene.Children.Add(exit);
        var window = new Window {
            Title = "영상", Content = scene, Background = Brushes.Black,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -travel, Top = -travel,
            Width = SystemParameters.PrimaryScreenWidth + 2 * travel,
            Height = SystemParameters.PrimaryScreenHeight + 2 * travel
        };
        exit.Click += delegate { window.Close(); };
        var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        settle.Tick += delegate {
            settle.Stop();
            window.Left = window.Top = -travel;
        };
        Point lastPointer = new Point(double.NaN, double.NaN);
        window.MouseMove += delegate(object sender, System.Windows.Input.MouseEventArgs e) {
            Point local = e.GetPosition(window);
            // Keep the window still while the pointer approaches the exit button.
            if (local.X >= window.ActualWidth - exit.ActualWidth - exit.Margin.Right - 2 * travel &&
                local.Y >= window.ActualHeight - exit.ActualHeight - exit.Margin.Bottom - 2 * travel) {
                settle.Stop();
                return;
            }
            Point screen = window.PointToScreen(local);
            if (screen == lastPointer) return;
            lastPointer = screen;
            window.Left = local.X < window.ActualWidth / 2 ? 0 : -2 * travel;
            window.Top = local.Y < window.ActualHeight / 2 ? 0 : -2 * travel;
            settle.Stop();
            settle.Start();
        };
        player.MediaEnded += delegate {
            player.Position = TimeSpan.Zero;
            player.Play();
        };
        player.MediaFailed += delegate(object sender, ExceptionRoutedEventArgs e) {
            MessageBox.Show(window, "영상을 재생할 수 없습니다.\n" + e.ErrorException.Message, "재생 오류");
            window.Close();
        };
        window.Closed += delegate { settle.Stop(); player.Close(); };
        window.Loaded += delegate { player.Source = new Uri(video); player.Play(); };
        new Application().Run(window);
    }
}
