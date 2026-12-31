using System.Windows.Threading;

namespace MortyTV;

public partial class MainWindow
{
    readonly DispatcherTimer poll=new(){Interval=TimeSpan.FromMilliseconds(20)};
    TvPad? controller;
    bool sending;
    readonly Queue<int> keys=new();

    void StartController()
    {
        poll.Tick+=PollPad;
        PadEnabled.Unchecked+=(_,_)=>{
            controller?.Dispose();
            controller=null;
            keys.Clear();
            PadEnabled.Content="Геймпад выключен";
        };
        Closed+=(_,_)=>{poll.Stop();controller?.Dispose();};
        poll.Start();
    }

    async void PollPad(object? sender,EventArgs args)
    {
        if(PadEnabled.IsChecked!=true)return;
        try
        {
            controller??=new TvPad();
            int key=controller.Poll();
            PadEnabled.Content=controller.Name.Length==0?"Геймпад • ожидание подключения":"Геймпад • "+controller.Name;
            if(key==0||Devices.SelectedItem is not string avd)return;
            if(keys.Count<4)keys.Enqueue(key);
            if(sending)return;
            sending=true;
            try
            {
                var serial=await FindDevice(avd);
                while(keys.Count>0 && PadEnabled.IsChecked==true && Devices.SelectedItem as string==avd)
                    await Shell(serial,"input","keyevent",keys.Dequeue().ToString());
            }
            catch(Exception ex){Status.Text=ex.Message;}
            finally{keys.Clear();sending=false;}
        }
        catch(Exception ex)
        {
            PadEnabled.IsChecked=false;
            PadEnabled.Content="Геймпад • "+ex.Message;
        }
    }

    async Task EnsureVpn(string serial)
    {
        const string stamp="/data/local/tmp/mortytv-vpn-setup";
        var vpn=apps[4];
        try
        {
            if(await Shell(serial,"sh","-c","'if [ -f "+stamp+" ]; then echo done; fi'")=="done")return;
            if(!(await Shell(serial,"getprop","ro.product.cpu.abilist")).Split(',').Contains(vpn.Abi))return;
            if(!(await Shell(serial,"pm","list","packages",vpn.Package)).Contains("package:"+vpn.Package))
            {
                Status.Text="Первая настройка • установка StealthSurf VPN…";
                await Download(serial,vpn);
                Status.Text="StealthSurf VPN установлен.";
            }
            await Shell(serial,"touch",stamp);
        }
        catch(Exception ex){Status.Text="StealthSurf VPN: "+ex.Message;}
    }
}
