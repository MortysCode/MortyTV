using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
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
    static string sdk = AndroidRuntime.Configured?AndroidRuntime.Root:Environment.GetEnvironmentVariable("ANDROID_HOME")
        ?? Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Android","Sdk");
    static string emulator => Path.Combine(sdk,"emulator","emulator.exe");
    static string adb => Path.Combine(sdk,"platform-tools","adb.exe");

    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += (_,_) => HideSplash();
    }

    async void Start(object sender, RoutedEventArgs e)
    {
        LoadPreferences();
        if(prefs.Intro) ShowSplash(); else HideSplash();
        StartController();
        await RefreshDevices();
        if(Devices.Items.Count==0 || !File.Exists(adb))
        {
            ShowInstaller();
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--tv") && Devices.Items.Contains("MortyTV"))
        {
            Devices.SelectedItem="MortyTV";
            HideSplash();
            RunTV(sender,e);
        }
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
        if(booting) Topmost=false;
        Splash.Visibility=Visibility.Collapsed;
    }
    bool booting;

    static ProcessStartInfo Command(string exe, params string[] args)
    {
        var info = new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true};
        if(exe==emulator && sdk==AndroidRuntime.Root)
        {
            info.Environment["ANDROID_HOME"]=sdk;
            info.Environment["ANDROID_SDK_ROOT"]=sdk;
            info.Environment["ANDROID_AVD_HOME"]=AndroidRuntime.Avds;
        }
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

    async void Refresh(object sender,RoutedEventArgs e) => await RefreshDevices();
    async Task RefreshDevices()
    {
        Launch.Content="Настроить ТВ";
        Devices.ItemsSource=null;
        Status.Text="Нажмите «Настроить ТВ» для первой установки.";
        if(!File.Exists(emulator)) return;
        try
        {
            var names=(await Execute(emulator,"-list-avds")).Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            if(names.Length==0) return;
            Devices.ItemsSource=names;
            var preferred=Array.IndexOf(names,prefs.Device);
            Devices.SelectedIndex=preferred>=0?preferred:Math.Max(0,Array.FindIndex(names,n=>n.Contains("TV",StringComparison.OrdinalIgnoreCase)));
            Launch.Content="Запустить ТВ";
            Status.Text="Устройство выбрано. Для установки APK перетащите файл в окно после запуска ТВ.";
        }
        catch(Exception ex){Status.Text=ex.Message;}
    }

    async void RunTV(object sender,RoutedEventArgs e)
    {
        if(Devices.SelectedItem is not string avd || !File.Exists(adb))
        {
            ShowInstaller();
            return;
        }
        Launch.IsEnabled=Devices.IsEnabled=false;
        try
        {
            Status.Text="Проверяем "+avd+"…";
            if(await Ready(avd))
            {
                return;
            }
            if(sdk==AndroidRuntime.Root&&!await AccelerationReady())return;
            var info=Command(emulator,"-avd",avd,"-no-metrics");
            info.Environment["ANDROID_HOME"]=sdk;
            booting=true;
            ShowSplash();
            timer.Stop();
            Topmost=true;
            Spin.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromSeconds(4)){RepeatBehavior=RepeatBehavior.Forever});
            using var process=Process.Start(info)!;
            for(int i=0;i<240;i++)
            {
                Status.Text=$"Загрузка {avd} в отдельном окне… {i} с";
                BootLabel.Text=$"Загрузка Android TV • {i} с";
                await Task.Delay(1000);
                if(await Ready(avd))
                {
                    return;
                }
                if(process.HasExited && process.ExitCode!=0)
                    throw new Exception($"Эмулятор завершился с кодом {process.ExitCode}. Проверьте образ и виртуализацию.");
            }
            Status.Text="За четыре минуты ТВ не подключилось. Проверьте окно эмулятора и сообщения об ошибках.";
        }
        catch(Exception ex){Status.Text=ex.Message;}
        finally
        {
            if(booting){HideSplash(); booting=false; BootLabel.Text="";}
            Launch.IsEnabled=Devices.IsEnabled=true;
        }
    }

    async Task<bool> Ready(string avd)
    {
        try
        {
            var serial=await FindDevice(avd);
            if(booting)HideSplash();
            var title=$"Android Emulator - {avd}:{serial["emulator-".Length..]}";
            var window=FindWindow(null,title);
            if(window!=IntPtr.Zero)
            {
                if(IsIconic(window)) ShowWindow(window,9);
                SetForegroundWindow(window);
            }
            Status.Text="ТВ готово. Управление — стрелки и Enter или геймпад.";
            if(avd=="MortyTV"&&sdk==AndroidRuntime.Root&&File.Exists(AndroidRuntime.Pending))
            {
                Status.Text="Настраиваем домашний экран…";
                await SetHome(serial,true);
                File.Delete(AndroidRuntime.Pending);
                Status.Text="MortyTV готово.";
                await EnsureVpn(serial);
                return true;
            }
            var home=await Shell(serial,"cmd","package","resolve-activity","--brief","-a","android.intent.action.MAIN","-c","android.intent.category.HOME");
            if(home.EndsWith(MortyHome))
            {
                await Shell(serial,"am","start","-n",MortyHome,"--ez","intro","true");
                await EnsureVpn(serial);
            }
            else if(avd=="MortyTV")await EnsureVpn(serial);
            return true;
        }
        catch(InvalidOperationException){ return false; }
    }

    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindow(string? className,string title);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);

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
            var serial=await FindDevice(avd);
            Status.Text="Установка "+Path.GetFileName(path);
            Status.Text=await Execute(adb,"-s",serial,"install","-r",path);
        }
        catch(Exception ex){Status.Text=ex.Message;}
        finally{IsEnabled=true;}
    }
}

