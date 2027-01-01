using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MortyTV;

public partial class MainWindow
{
    sealed record Preferences(string? Device=null,bool Intro=true,bool Gamepad=true);
    readonly string preferencesFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MortyTV","launcher.json");
    Preferences prefs=new();
    bool initialized;

    void LoadPreferences()
    {
        try
        {
            if(File.Exists(preferencesFile))
                prefs=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(preferencesFile))??new();
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException)
        { Debug.WriteLine(ex.Message); }
        IntroEnabled.IsChecked=prefs.Intro;
        PadEnabled.IsChecked=prefs.Gamepad;
        PadEnabled.Click+=SavePreferences;
        IntroEnabled.Click+=SavePreferences;
        initialized=true;
    }

    void DeviceChanged(object sender,SelectionChangedEventArgs e)
    {
        if(Devices.SelectedItem!=null)SavePreferences(sender,e);
    }
    void SavePreferences(object sender,RoutedEventArgs e)
    {
        if(!initialized)return;
        prefs=new(Devices.SelectedItem as string??prefs.Device,IntroEnabled.IsChecked==true,PadEnabled.IsChecked==true);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(preferencesFile)!);
            File.WriteAllText(preferencesFile,JsonSerializer.Serialize(prefs));
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {Status.Text="Не удалось сохранить настройки. "+ex.Message;}
    }
    void Navigate(StackPanel page,Button link)
    {
        foreach(var pane in new[]{News,Apps,Options})
            pane.Visibility=pane==page?Visibility.Visible:Visibility.Collapsed;
        foreach(var button in new[]{NewsLink,AppsLink,SettingsLink})
        {
            button.Background=button==link?new SolidColorBrush(Color.FromRgb(32,55,49)):Brushes.Transparent;
            button.Foreground=button==link?(Brush)FindResource("Mint"):new SolidColorBrush(Color.FromRgb(206,212,227));
        }
        Pages.ScrollToTop();
        PageHeading.Text=link.Content.ToString();
        page.BeginAnimation(OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(165)));
    }
    void SettingsPage(object sender,RoutedEventArgs e)=>Navigate(Options,SettingsLink);
    void AppsPage(object sender,RoutedEventArgs e)=>Navigate(Apps,AppsLink);
    void NewsPage(object sender,RoutedEventArgs e)=>Navigate(News,NewsLink);
    void PreviewIntro(object sender,RoutedEventArgs e)=>ShowSplash();
    void ShellKeys(object sender,KeyEventArgs e)
    {
        if(e.Key!=Key.Escape)return;
        if(Splash.Visibility==Visibility.Visible)HideSplash();
        else Navigate(News,NewsLink);
        e.Handled=true;
    }
    void Support(object sender,RoutedEventArgs e)
    {
        try {Process.Start(new ProcessStartInfo("https://www.youtube.com/watch?v=dQw4w9WgXcQ"){UseShellExecute=true})?.Dispose();}
        catch(Exception ex){Status.Text="Не удалось открыть браузер. "+ex.Message;}
    }
}
