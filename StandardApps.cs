using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace MortyTV;

public partial class MainWindow
{
    record TvApp(string Name, string Package, string? Abi=null, string? Url=null, string? Hash=null);
    static readonly TvApp[] apps = [
        new("YouTube","com.google.android.youtube.tv"),
        new("VK Видео","com.vk.tv","arm64-v8a","https://vk.ru/atv",
            "5492FE5FBA4941220B4AA1D0F17CE9F0782872342F92F569D2461AC019233237"),
        new("Кинопоиск","ru.kinopoisk.tv"),
        new("VLC","org.videolan.vlc","x86_64","https://get.videolan.org/vlc-android/3.7.1/VLC-Android-3.7.1-x86_64.apk",
            "4646633EDE40C4784C5584087CFFC5C60CC45B16966AE0B36CEDD784D7C4A11E"),
        new("StealthSurf VPN","net.stealthsurf.android","x86_64","https://cdn.stealthsurf.io/app/android/latest/StealthSurf-android-x86_64.apk",
            "93E023382CF85980814F374A0F519B6F5CF96E23F416ADAD4AEBDE428AB1CB4F")
    ];
    static readonly HttpClient http = new(){MaxResponseContentBufferSize=100_000_000,Timeout=TimeSpan.FromMinutes(20)};
    static Task<string> Shell(string serial,params string[] args) =>
        Execute(adb,["-s",serial,"shell",..args]);

    static async Task<string> FindDevice(string avd)
    {
        foreach(var line in (await Execute(adb,"devices")).Split('\n'))
        {
            if(!line.StartsWith("emulator-") || !line.Trim().EndsWith("\tdevice")) continue;
            var serial=line.Split('\t')[0];
            if((await Execute(adb,"-s",serial,"emu","avd","name")).Split('\n')[0].Trim()==avd
                && await Shell(serial,"getprop","sys.boot_completed")=="1") return serial;
        }
        throw new InvalidOperationException("Запустите "+avd+" и дождитесь загрузки Android.");
    }

    static async Task Download(string serial,TvApp app)
    {
        var local=Path.Combine(AppContext.BaseDirectory,"launcher","StealthSurf.apk");
        var bytes=app==apps[4] && File.Exists(local)?await File.ReadAllBytesAsync(local):await http.GetByteArrayAsync(app.Url!);
        if(Convert.ToHexString(SHA256.HashData(bytes))!=app.Hash)
            throw new Exception("APK изменился. Установка отменена.");
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".apk");
        try
        {
            await File.WriteAllBytesAsync(path,bytes);
            var result=await Execute(adb,"-s",serial,"install",path);
            if(!result.Contains("Success")) throw new Exception(result);
        }
        finally { File.Delete(path); }
    }

    void Setup(object sender,RoutedEventArgs e) => Configure(null);
    void OpenTile(object sender,RoutedEventArgs e) => Configure(apps[int.Parse((string)((Button)sender).CommandParameter)]);

    async void Configure(TvApp? selected)
    {
        if(Devices.SelectedItem is not string avd || !File.Exists(adb))
        {
            Status.Text="Нужен запущенный Android TV с Google Play и Android SDK Platform-Tools.";
            return;
        }
        IsEnabled=false;
        try
        {
            Status.Text="Проверяем приложения на "+avd+"…";
            var serial=await FindDevice(avd);
            var packages=(await Shell(serial,"pm","list","packages")).Split('\n',StringSplitOptions.TrimEntries).ToHashSet();
            var abis=(await Shell(serial,"getprop","ro.product.cpu.abilist")).Split(',');
            var notes=new List<string>();
            TvApp[] queue=selected is null ? [apps[4],apps[3],apps[1],apps[0]] : [selected];
            foreach(var app in queue)
            {
                bool installed=packages.Contains("package:"+app.Package);
                if(!installed && app.Url!=null && (abis.Contains(app.Abi) ||
                    app==apps[1] && abis.Contains("armeabi-v7a")))
                {
                    Status.Text="Загрузка и установка • "+app.Name;
                    try { await Download(serial,app); installed=true; }
                    catch(Exception ex){notes.Add(app.Name+" — "+ex.Message);}
                }
                if(installed)
                {
                    if(selected!=null)
                    {
                        var output=await Shell(serial,"monkey","-p",app.Package,"-c","android.intent.category.LEANBACK_LAUNCHER","-c","android.intent.category.LAUNCHER","1");
                        if(!output.Contains("Events injected: 1")) throw new Exception("Не удалось запустить "+app.Name);
                    }
                    notes.Add(app.Name+" — готово");
                }
                else if(selected==null && app!=apps[0]) notes.Add(app.Name+" — попробуйте через плитку");
                else if(packages.Contains("package:com.android.vending"))
                {
                    var output=await Shell(serial,"am","start","-a","android.intent.action.VIEW","-d","market://details?id="+app.Package,"-p","com.android.vending");
                    if(output.Contains("Error:")) throw new Exception(output);
                    notes.Add(app.Name+" — подтвердите установку в Google Play на ТВ");
                }
                else notes.Add(app.Name+" — нужен образ ТВ с Google Play");
            }
            Status.Text=string.Join(" • ",notes);
        }
        catch(Exception ex){Status.Text=ex.Message;}
        finally{IsEnabled=true;}
    }
}
