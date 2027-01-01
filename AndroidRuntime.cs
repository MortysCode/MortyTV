using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace MortyTV;

internal static class AndroidRuntime
{
    internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MortyTV","Android");
    internal static string Avds=>Path.Combine(Root,"avd");
    internal static string Pending=>Path.Combine(Root,"configure-home");
    internal static bool Configured=>File.Exists(Path.Combine(Avds,"MortyTV.ini"));
    const string Image=@"system-images\android-36\android-tv";
    const string Config=@"AvdId=MortyTV
avd.ini.displayname=MortyTV
abi.type=x86_64
hw.cpu.arch=x86_64
hw.cpu.ncore=4
hw.ramSize=4096
hw.lcd.width=1280
hw.lcd.height=720
hw.lcd.density=213
hw.initialOrientation=landscape
hw.dPad=yes
hw.keyboard=yes
hw.touchScreen=no
hw.mainKeys=yes
hw.gpu.enabled=yes
hw.gpu.mode=auto
hw.audioInput=no
hw.device.name=tv_720p
hw.device.manufacturer=Google
disk.dataPartition.size=8G
image.sysdir.1=system-images\android-36\android-tv\x86_64\
tag.id=android-tv
tag.display=Android TV
skin.name=1280x720
skin.path=1280x720";
    record Component(string Title,string Url,string Folder,string Check,string Hash,long Size);
    static readonly Component[] components=[
        new("Инструменты Android","platform-tools_r37.0.3-win.zip","platform-tools","adb.exe",
            "89D108360A3BF2924D3BEA837239EDACCC22FD6FF5BEFD3787C4348A9FE4F09D",8188601),
        new("Эмулятор","emulator-windows_x64-16970787.zip","emulator","emulator.exe",
            "D069EAB462EA1DA4A18E21B0887C4F95EA240FFBA26A1760DB056A6F1B0C0338",456613348),
        new("Android TV 16","sys-img/android-tv/x86_64-36_r04.zip",Image+@"\x86_64","system.img",
            "4572051A587A35CEB5C72F8BC6B008EF80141A7B4DFBBF4907C886F8B507E097",990109855)];
    static readonly HttpClient client=new(){Timeout=TimeSpan.FromMinutes(45)};
    public static bool Complete(string root)=>components.All(c=>File.Exists(Path.Combine(root,c.Folder,c.Check)));
    public static async Task Prepare(string root,IProgress<string> progress,CancellationToken cancel)
    {
        Directory.CreateDirectory(root);
        using var guard=new FileStream(Path.Combine(root,"setup.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
        if(!Complete(root)&&new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace<16L*1024*1024*1024)
            throw new IOException("Для первой установки требуется 16 ГБ свободного места.");
        foreach(var c in components)
        {
            cancel.ThrowIfCancellationRequested();
            var target=Path.Combine(root,c.Folder);
            if(File.Exists(Path.Combine(target,c.Check)))continue;
            var zip=Path.Combine(root,Path.GetFileName(c.Url));
            if(!File.Exists(zip)||new FileInfo(zip).Length!=c.Size)
            {
                progress.Report("Загрузка • "+c.Title);
                using var response=await client.GetAsync("https://dl.google.com/android/repository/"+c.Url,HttpCompletionOption.ResponseHeadersRead,cancel);
                response.EnsureSuccessStatusCode();
                using var source=await response.Content.ReadAsStreamAsync(cancel);
                using var dest=File.Create(zip);
                byte[] buffer=new byte[131072];
                int last=-1;
                while(true)
                {
                    int read=await source.ReadAsync(buffer,cancel).AsTask().WaitAsync(TimeSpan.FromMinutes(2),cancel);
                    if(read==0)break;
                    if(dest.Length+read>c.Size)throw new IOException("Размер загрузки отличается от ожидаемого.");
                    await dest.WriteAsync(buffer.AsMemory(0,read),cancel);
                    int percent=(int)(dest.Length*100/c.Size);
                    if(percent!=last)progress.Report($"{c.Title}  •  {percent}%");
                    last=percent;
                }
            }
            progress.Report("Проверка • "+c.Title);
            string hash;
            using(var file=File.OpenRead(zip))hash=Convert.ToHexString(await SHA256.HashDataAsync(file,cancel));
            if(hash!=c.Hash){File.Delete(zip);throw new IOException("Файл не прошёл проверку SHA-256. Повторите загрузку.");}
            progress.Report("Распаковка • "+c.Title);
            var staging=Path.Combine(root,"stage-"+Guid.NewGuid().ToString("N"));
            try
            {
                await Task.Run(()=>Extract(zip,staging,c.Title,progress,cancel),cancel);
                var folder=Path.Combine(staging,Path.GetFileName(target));
                if(!File.Exists(Path.Combine(folder,c.Check)))throw new IOException("Неверная структура архива Android.");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                Directory.Move(folder,target);
                File.Delete(zip);
            }
            finally{if(Directory.Exists(staging))Directory.Delete(staging,true);}
        }
        var avds=Path.Combine(root,"avd");
        var dir=Path.Combine(avds,"MortyTV.avd");
        var ini=Path.Combine(avds,"MortyTV.ini");
        if(File.Exists(ini))return;
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"config.ini"),Config);
        File.WriteAllText(Path.Combine(root,"configure-home"),"1");
        File.WriteAllText(ini+".tmp","avd.ini.encoding=UTF-8\npath="+dir+"\ntarget=android-36\n");
        File.Move(ini+".tmp",ini);
    }

    static void Extract(string zip,string staging,string title,IProgress<string> progress,CancellationToken cancel)
    {
        using var archive=ZipFile.OpenRead(zip);
        var root=Path.GetFullPath(staging)+Path.DirectorySeparatorChar;
        long total=archive.Entries.Sum(e=>e.Length),done=0;
        int last=-1;
        byte[] buffer=new byte[1024*1024];
        foreach(var entry in archive.Entries)
        {
            cancel.ThrowIfCancellationRequested();
            var file=Path.GetFullPath(Path.Combine(staging,entry.FullName));
            if(!file.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Путь вне каталога установки.");
            if(entry.Name.Length==0){Directory.CreateDirectory(file);continue;}
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var source=entry.Open();
            using var dest=new FileStream(file,FileMode.CreateNew,FileAccess.Write);
            int read;
            while((read=source.Read(buffer))>0)
            {
                cancel.ThrowIfCancellationRequested();
                dest.Write(buffer,0,read);
                done+=read;
                int percent=(int)(done*100/total);
                if(percent!=last)progress.Report($"Распаковка • {title} • {percent}%");
                last=percent;
            }
        }
    }
}
