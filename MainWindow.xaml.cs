using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media;
using System.Windows.Threading;

namespace MortyTV;

public partial class MainWindow : Window
{
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2.6) };
    static readonly string sdk = Environment.GetEnvironmentVariable("ANDROID_HOME")
        ?? Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Android","Sdk");
    static readonly string emulator = Path.Combine(sdk,"emulator","emulator.exe");
    static readonly string adb = Path.Combine(sdk,"platform-tools","adb.exe");

    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += (_,_) => HideSplash();
    }

    void Start(object sender, RoutedEventArgs e)
    {
        ShowSplash();
        Refresh(sender,e);
    }
    void Replay(object sender, MouseButtonEventArgs e) => ShowSplash();
    void Skip(object sender, MouseButtonEventArgs e) => HideSplash();
    void ShowSplash()
    {
        timer.Stop();
        Splash.Visibility = Visibility.Visible;
        Spin.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromSeconds(2.6)));
        Tilt.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(-8,8,TimeSpan.FromSeconds(.42)){
            AutoReverse=true,RepeatBehavior=new RepeatBehavior(3),EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
        Bounce.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(320,0,TimeSpan.FromSeconds(.85)){
            EasingFunction=new BackEase{Amplitude=.35}});
        timer.Start();
    }
    void HideSplash()
    {
        timer.Stop();
        Splash.Visibility=Visibility.Collapsed;
    }

    static ProcessStartInfo Command(string exe, params string[] args)
    {
        var info = new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true};
        foreach(var arg in args) info.ArgumentList.Add(arg);
        return info;
    }
    static async Task<string> Execute(string exe, params string[] args)
    {
        var info=Command(exe,args);
        info.RedirectStandardOutput=info.RedirectStandardError=true;
        using var process=Process.Start(info)!;
        var output=process.StandardOutput.ReadToEndAsync();
        var errors=process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var result=(await output).Trim();
        if(process.ExitCode!=0) throw new Exception(result+" "+await errors);
        return result;
    }

    async void Refresh(object sender,RoutedEventArgs e)
    {
        Launch.IsEnabled=false;
        Devices.ItemsSource=null;
        Status.Text="В Android Studio установите Android Emulator и Platform-Tools. Создайте Android TV в Device Manager и нажмите «Обновить».";
        if(!File.Exists(emulator)) return;
        try
        {
            var names=(await Execute(emulator,"-list-avds")).Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            if(names.Length==0) return;
            Devices.ItemsSource=names;
            Devices.SelectedIndex=Array.FindIndex(names,n=>n.Contains("TV",StringComparison.OrdinalIgnoreCase)) is int i && i>=0 ? i : 0;
            Launch.IsEnabled=true;
            Status.Text="Выберите Android TV. После загрузки перетащите APK сюда. Для переноса окна на телевизор нажмите Win + Shift + →.";
        }
        catch(Exception ex){Status.Text=ex.Message;}
    }

    void RunTV(object sender,RoutedEventArgs e)
    {
        if(Devices.SelectedItem is not string avd) return;
        try
        {
            Process.Start(Command(emulator,"-avd",avd))?.Dispose();
            Status.Text="Запуск "+avd+" в отдельном окне. Дождитесь главного экрана Android.";
        }
        catch(Exception ex){Status.Text=ex.Message;}
    }

    void Pick(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Filter="Android (*.apk)|*.apk"};
        if(dialog.ShowDialog()==true) Install(dialog.FileName);
    }
    void InstallDrop(object sender,DragEventArgs e)
    {
        if(e.Data.GetData(DataFormats.FileDrop) is string[] {Length:1} files) Install(files[0]);
    }
    async void Install(string path)
    {
        if(!path.EndsWith(".apk",StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return;
        if(!File.Exists(adb) || Devices.SelectedItem is not string avd)
        {
            Status.Text="Установите Platform-Tools и выберите виртуальное устройство.";
            return;
        }
        IsEnabled=false;
        try
        {
            Status.Text="Поиск "+avd+"…";
            foreach(var line in (await Execute(adb,"devices")).Split('\n'))
            {
                if(!line.StartsWith("emulator-") || !line.Trim().EndsWith("\tdevice")) continue;
                var serial=line.Split('\t')[0];
                if((await Execute(adb,"-s",serial,"emu","avd","name")).Split('\n')[0].Trim()!=avd) continue;
                Status.Text="Установка "+Path.GetFileName(path);
                Status.Text=await Execute(adb,"-s",serial,"install","-r",path);
                return;
            }
            Status.Text="Запустите "+avd+" и дождитесь загрузки Android.";
        }
        catch(Exception ex){Status.Text=ex.Message;}
        finally{IsEnabled=true;}
    }
}
