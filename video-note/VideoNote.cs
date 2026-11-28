using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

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
        var window = new Window {
            Title = "영상", Width = 880, Height = 540, Content = player,
            Background = Brushes.Black, WindowStartupLocation = WindowStartupLocation.CenterScreen
        };
        bool finished = false;
        player.MediaEnded += delegate { finished = true; window.Close(); };
        player.MediaFailed += delegate(object sender, ExceptionRoutedEventArgs e) {
            MessageBox.Show(window, "영상을 재생할 수 없습니다.\n" + e.ErrorException.Message, "재생 오류");
            window.Close();
        };
        window.KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.Key == Key.Escape) window.Close();
        };
        window.Loaded += delegate { player.Source = new Uri(video); player.Play(); };
        new Application().Run(window);

        if (!finished) return;
        try
        {
            string message = File.ReadAllText(Path.Combine(folder, "message.txt"), Encoding.UTF8);
            string note = Path.Combine(folder, "깜짝메모.txt");
            if (File.Exists(note))
                note = Path.Combine(folder, "깜짝메모-" + Guid.NewGuid().ToString("N") + ".txt");
            using (var file = new FileStream(note, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(file, new UTF8Encoding(true)))
                writer.Write(message);
        }
        catch (Exception e)
        {
            MessageBox.Show("메모를 만들 수 없습니다.\n" + e.Message, "메모 저장 오류");
        }
    }
}
