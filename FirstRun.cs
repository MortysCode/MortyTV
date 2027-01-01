using System.Diagnostics;
using System.IO;
using System.Windows;

namespace MortyTV;

public partial class MainWindow
{
    CancellationTokenSource? setupCancel;
    bool closeAfterSetup;

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if(setupCancel==null)return;
        e.Cancel=true;
        closeAfterSetup=true;
        setupCancel.Cancel();
    }

    void ShowInstaller()
    {
        HideSplash();
        SdkTerms.Text=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"installer","android-terms.txt"));
        Welcome.Visibility=Visibility.Visible;
    }

    void Postpone(object sender,RoutedEventArgs e)
    {
        if(setupCancel!=null)setupCancel.Cancel();
        else Welcome.Visibility=Visibility.Collapsed;
    }

    async void PrepareTv(object sender,RoutedEventArgs e)
    {
        if(setupCancel!=null||AcceptSdk.IsChecked!=true)return;
        setupCancel=new();
        AcceptSdk.IsEnabled=false;
        InstallRuntime.Visibility=Visibility.Collapsed;
        Later.Content="Отменить";
        try
        {
            await AndroidRuntime.Prepare(AndroidRuntime.Root,new Progress<string>(s=>SetupMessage.Text=s),setupCancel.Token);
            setupCancel.Token.ThrowIfCancellationRequested();
            sdk=AndroidRuntime.Root;
            await RefreshDevices();
            setupCancel.Token.ThrowIfCancellationRequested();
            if(!Devices.Items.Contains("MortyTV"))throw new IOException("Эмулятор не обнаружил MortyTV. "+Status.Text);
            Devices.SelectedItem="MortyTV";
            Welcome.Visibility=Visibility.Collapsed;
            RunTV(sender,e);
        }
        catch(OperationCanceledException){SetupMessage.Text="Настройка остановлена. Готовые компоненты сохранены.";}
        catch(Exception ex){SetupMessage.Text="Не удалось завершить настройку. "+ex.Message;}
        finally
        {
            setupCancel.Dispose();
            setupCancel=null;
            InstallRuntime.Visibility=Visibility.Visible;
            AcceptSdk.IsEnabled=true;
            Later.Content="Позже";
            if(closeAfterSetup)Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    async Task<bool> AccelerationReady()
    {
        try
        {
            var output=await Execute(emulator,"-accel-check");
            if(output.Split('\n').Any(s=>s.Trim()=="0"))return true;
        }
        catch(Exception ex){Debug.WriteLine(ex.Message);}
        Status.Text="Нужна виртуализация в UEFI и компонент Windows «Платформа низкоуровневой оболочки Windows» (Windows Hypervisor Platform).";
        if(MessageBox.Show(this,Status.Text+"\n\nВключить Windows Hypervisor Platform? Windows запросит права администратора. Затем перезагрузите компьютер и снова откройте MortyTV.",
            "Виртуализация",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
        {
            using var task=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"dism.exe"),
                "/Online /Enable-Feature /FeatureName:HypervisorPlatform /All /NoRestart"){UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden})!;
            await task.WaitForExitAsync();
            Status.Text=task.ExitCode is 0 or 3010?"Перезагрузите компьютер и снова откройте MortyTV.":"Windows не смогла включить компонент. Код "+task.ExitCode;
        }
        return false;
    }
}
