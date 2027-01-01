using System.IO;
using System.Windows;

namespace MortyTV;

public partial class MainWindow
{
    const string GoogleHome="com.google.android.tvlauncher/.MainActivity";
    const string MortyHome="ru.mortytv.home/.Home";

    void UseMorty(object sender,RoutedEventArgs e) => ChangeHome(true);
    void UseGoogle(object sender,RoutedEventArgs e) => ChangeHome(false);

    static async Task SelectHome(string serial,bool morty)
    {
        var component=morty ? MortyHome : GoogleHome;
        await Shell(serial,"pm",morty?"disable-user":"enable","--user","0","com.google.android.tvlauncher");
        await Shell(serial,"cmd","package","set-home-activity","--user","0",component);
        var resolved=await Shell(serial,"cmd","package","resolve-activity","--brief","-a","android.intent.action.MAIN","-c","android.intent.category.HOME");
        if(!resolved.EndsWith(component)) throw new Exception("Android не подтвердил смену домашнего экрана.");
        await Shell(serial,"input","keyevent","3");
    }

    async void ChangeHome(bool morty)
    {
        if(Devices.SelectedItem is not string avd){Status.Text="Сначала запустите Android TV.";return;}
        IsEnabled=false;
        try
        {
            Status.Text="Настройка домашнего экрана…";
            var serial=await FindDevice(avd);
            await SetHome(serial,morty);
            Status.Text=morty?"Домашний экран MortyTV включён.":"Домашний экран Google восстановлен.";
            if(morty)await EnsureVpn(serial);
        }
        catch(Exception ex){Status.Text=ex.Message;}
        finally{IsEnabled=true;}
    }

    static async Task SetHome(string serial,bool morty)
    {
            var original=await Shell(serial,"cmd","package","resolve-activity","--brief","-a","android.intent.action.MAIN","-c","android.intent.category.HOME");
            if(!original.EndsWith(GoogleHome) && !original.EndsWith(MortyHome))
                throw new Exception("Этот образ использует другую оболочку. Настройки оставлены без изменений.");
            if(morty)
            {
                var apk=Path.Combine(AppContext.BaseDirectory,"launcher","MortyTV-Launcher.apk");
                var result=await Execute(adb,"-s",serial,"install","-r",apk);
                if(!result.Contains("Success")) throw new Exception(result);
                var start=await Shell(serial,"am","start","-W","-n",MortyHome);
                if(!start.Contains("Status: ok")) throw new Exception("Не удалось открыть MortyTV.");
            }
            try {await SelectHome(serial,morty);}
            catch
            {
                await SelectHome(serial,original.EndsWith(MortyHome));
                throw;
            }
    }
}
