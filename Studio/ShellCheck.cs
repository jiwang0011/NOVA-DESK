using System.IO;
using System.Text;
namespace NovaDesk;
static class ShellCheck{
    public static void Run(string directory){
        var folder=Directory.CreateDirectory(Path.Combine(directory,"示例文件夹")).FullName;
        var ini=Path.Combine(folder,"desktop.ini");
        File.WriteAllText(ini,"[.ShellClassInfo]\r\nInfoTip=Sample\r\n",Encoding.Unicode);
        var original=File.ReadAllBytes(ini);
        var attr=File.GetAttributes(folder);
        var links=new[]{Path.Combine(directory,"First.lnk"),Path.Combine(directory,"Second.lnk")};
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        var folderShortcut = Path.Combine(directory, "桌面资料.lnk");
        dynamic folderLink = shell.CreateShortcut(folderShortcut);
        folderLink.TargetPath = folder;
        folderLink.Save();
        if (!string.Equals(AppIcons.FolderTarget(folderShortcut), folder, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Workbench could not resolve the folder shortcut.");
        foreach(var path in links){dynamic l=shell.CreateShortcut(path);l.TargetPath=Environment.ProcessPath;l.Save();}
        dynamic wrapper=shell.CreateShortcut(links[0]);wrapper.TargetPath=Environment.ProcessPath;wrapper.Arguments="--processStart DingTalkLauncher.exe";wrapper.Save();if(AppIcons.Resolve(links[0])!="DingTalk")throw new IOException("wrapped DingTalk launcher");var before=links.Select(File.ReadAllBytes).ToArray();
        var fixtureIcon=Path.Combine(directory,"fixture.ico");
        using(var source=System.Windows.Application.GetResourceStream(new Uri("/NOVA_DESK;component/NovaDesk.ico",UriKind.Relative)).Stream)
        using(var destination=File.Create(fixtureIcon)) source.CopyTo(destination);
        var store=new IconStore(Path.Combine(directory,"backup"));
        if (AppIcons.IsThemeTarget(folder) || AppIcons.IsThemeTarget(folderShortcut) || !AppIcons.IsThemeTarget(links[0])) throw new IOException("Unexpected automatic theme target.");
        store.Apply(links.Append(folder).ToArray(),fixtureIcon);
        var styledAttributes=File.GetAttributes(folder);
        if(styledAttributes.HasFlag(FileAttributes.ReadOnly) || !styledAttributes.HasFlag(FileAttributes.System))
            throw new IOException("Styled folder attributes are incompatible.");
        File.SetAttributes(folder,attr|FileAttributes.ReadOnly);
        store.MigrateFolderAttributes();
        if(File.GetAttributes(folder)!=styledAttributes)throw new IOException("Legacy folder migration failed.");
        var database=Directory.CreateDirectory(Path.Combine(folder,"db")).FullName;
        File.WriteAllText(Path.Combine(database,"project.dat"),"writable");
        var styledLink = File.ReadAllBytes(links[0]);
        var nextIcon = fixtureIcon;
        try
        {
            store.Apply(links, path => path == links[0] ? nextIcon : Path.Combine(directory, "missing.ico"));
            throw new InvalidOperationException("Missing icon was not reported.");
        }
        catch (FileNotFoundException)
        {
            if (!File.ReadAllBytes(links[0]).SequenceEqual(styledLink) || !store.Targets.Contains(folder))
                throw new IOException("Failed apply did not preserve the previous icon and backup.");
        }
        string config=File.ReadAllText(ini);
        if(!config.Contains("IconResource=")||!config.Contains("InfoTip=Sample"))throw new IOException("folder write");
        foreach(var path in links){dynamic l=shell.CreateShortcut(path);if(!((string)l.IconLocation).Contains(".ico"))throw new IOException("shortcut write");}
        var other=nextIcon;store.Apply(links.Append(folder).ToArray(),other);if(AppIcons.Resolve(Path.Combine(directory,"Google Chrome.lnk"))!="Chrome")throw new IOException("shortcut mapping");store.Restore(new HashSet<string>{links[0]});if(store.Targets.Contains(links[0])||!store.Targets.Contains(links[1])||!File.ReadAllBytes(links[0]).SequenceEqual(before[0])||File.ReadAllBytes(links[1]).SequenceEqual(before[1]))throw new IOException("partial restore");store.Restore();
        if(!File.ReadAllBytes(ini).SequenceEqual(original)||File.GetAttributes(folder)!=attr)throw new IOException("folder restore");
        for(int i=0;i<links.Length;i++)if(!File.ReadAllBytes(links[i]).SequenceEqual(before[i]))throw new IOException("shortcut restore");
        var url=Path.Combine(directory,"网易云音乐 - 网页版.url");var initial="[InternetShortcut]\r\nURL=https://example.com/\r\n";File.WriteAllText(url,initial,System.Text.Encoding.Unicode);if(AppIcons.Resolve(url)!="NetEaseMusic")throw new IOException("Chinese alias");store.Apply(new[]{url},other);if(!File.ReadAllText(url).Contains("IconFile="))throw new IOException("URL write");store.Restore();if(File.ReadAllText(url)!=initial)throw new IOException("URL restore");File.WriteAllText(Path.Combine(directory,"passed.txt"),"Folder configuration and two Shell Links applied, reopened and restored.");
    }
}




