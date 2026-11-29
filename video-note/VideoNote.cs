using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        var scene = new Grid { Background = Brushes.Black };
        scene.Children.Add(player);
        var warning = new TextBlock {
            Text = "보고 있어.", Foreground = Brushes.OrangeRed, Background = Brushes.Black,
            FontSize = 24, Padding = new Thickness(8), Margin = new Thickness(18),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        };
        scene.Children.Add(warning);
        warning.MouseEnter += delegate {
            warning.HorizontalAlignment = warning.HorizontalAlignment == HorizontalAlignment.Left
                ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        };

        var exit = new Button {
            Content = "즉시 종료 (Esc)", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(12),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom
        };
        scene.Children.Add(exit);
        var window = new Window {
            Title = "영상", Width = 880, Height = 540, MinWidth = 360, MinHeight = 200, Content = scene,
            Background = Brushes.Black, WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        var app = new Application();
        bool canClose = false;
        Action finish = delegate { canClose = true; window.Close(); };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += delegate { timer.Stop(); warning.Text = "보고 있어."; };
        window.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
            if (canClose) return;
            e.Cancel = true;
            warning.Text = "아직 보고 있어.";
            timer.Stop();
            timer.Start();
        };
        app.SessionEnding += delegate { canClose = true; };
        window.Closed += delegate { timer.Stop(); player.Close(); };
        exit.Click += delegate { finish(); };
        player.MediaEnded += delegate { finish(); };
        player.MediaFailed += delegate(object sender, ExceptionRoutedEventArgs e) {
            MessageBox.Show(window, "영상을 재생할 수 없습니다.\n" + e.ErrorException.Message, "재생 오류");
            finish();
        };
        window.PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.Key == Key.Escape) finish();
        };
        window.Loaded += delegate { player.Source = new Uri(video); player.Play(); };
        app.Run(window);
    }
}
