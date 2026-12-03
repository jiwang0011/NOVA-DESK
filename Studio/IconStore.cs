using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;

namespace NovaDesk;
record Snapshot(string Target, bool Folder, bool Existed, FileAttributes Attributes, FileAttributes FolderAttributes, string Backup);
sealed class IconStore(string root)
{
    string Journal => Path.Combine(root,"pending.json");
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern bool WritePrivateProfileString(string section,string key,string value,string path);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern uint GetPrivateProfileString(string section,string key,string fallback,StringBuilder value,uint size,string path);
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int evt,uint flags,[MarshalAs(UnmanagedType.LPWStr)]string path,IntPtr unused);
    static string FileFor(Snapshot s) => s.Folder ? Path.Combine(s.Target,"desktop.ini") : s.Target;
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct ShellIconInfo
    {
        public IntPtr Handle;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=80)] public string Type;
    }
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path,uint attributes,out ShellIconInfo info,uint size,uint flags);
    [DllImport("shell32.dll",EntryPoint="SHChangeNotify")]
    static extern void NotifyImage(int change,uint flags,IntPtr first,IntPtr second);
    static void Refresh(Snapshot s){SHChangeNotify(0x2000,0x2005,s.Target,IntPtr.Zero);if(s.Folder){SHChangeNotify(0x0800,0x2005,s.Target,IntPtr.Zero);string parent=Path.GetDirectoryName(s.Target);if(parent!=null)SHChangeNotify(0x1000,0x2005,parent,IntPtr.Zero);}}
    internal void MigrateFolderAttributes()
    {
        if(!Pending) return;
        using var guard=File.Open(Path.Combine(root,"lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        if(!Pending) return;
        var snapshots=JsonSerializer.Deserialize<List<Snapshot>>(File.ReadAllText(Journal));
        foreach(var snapshot in snapshots.Where(entry=>entry.Folder && !entry.FolderAttributes.HasFlag(FileAttributes.ReadOnly)))
        {
            try
            {
                var attributes=File.GetAttributes(snapshot.Target);
                if(!attributes.HasFlag(FileAttributes.ReadOnly) || attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                var icon=new StringBuilder(32768);
                GetPrivateProfileString(".ShellClassInfo","IconFile","",icon,(uint)icon.Capacity,FileFor(snapshot));
                if(!string.Equals(Path.GetDirectoryName(icon.ToString()),root,StringComparison.OrdinalIgnoreCase)) continue;
                File.SetAttributes(snapshot.Target,(attributes & ~FileAttributes.ReadOnly)|FileAttributes.System);
                Refresh(snapshot);
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            {
                System.Diagnostics.Trace.WriteLine(ex);
            }
        }
    }

    public bool Pending => File.Exists(Journal);
    public void Apply(string[] paths,string icon)=>Apply(paths,p=>icon); public void Apply(string[] paths,Func<string,string> select)
    {
        Directory.CreateDirectory(root);
        using var guard=File.Open(Path.Combine(root,"lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var originals=Pending?JsonSerializer.Deserialize<List<Snapshot>>(File.ReadAllText(Journal)):new List<Snapshot>();
        var list=new List<Snapshot>();
        foreach(var path in paths.Distinct(StringComparer.OrdinalIgnoreCase)){
            bool folder=Directory.Exists(path);
            if(!folder && !AppIcons.IsShortcut(path))throw new IOException("请选择文件夹或 .lnk 快捷方式。");
            string target=folder?Path.Combine(path,"desktop.ini"):path;
            bool exists=File.Exists(target);
            if(!folder&&!exists)throw new FileNotFoundException(path);
            var backup=Path.Combine(root,Guid.NewGuid()+".bak");
            if(exists)File.Copy(target,backup);
            list.Add(new(path,folder,exists,exists?File.GetAttributes(target):0,folder?File.GetAttributes(path):0,backup));
        }
        File.WriteAllText(Journal+".tmp",JsonSerializer.Serialize(originals.Concat(list.Where(s=>!originals.Any(x=>x.Target.Equals(s.Target,StringComparison.OrdinalIgnoreCase))))));File.Move(Journal+".tmp",Journal,true);
        try{foreach(var s in list){
            string icon=select(s.Target);        var data=File.ReadAllBytes(icon);
        string stable=Path.Combine(root,Convert.ToHexString(SHA256.HashData(data))+".ico");
        File.WriteAllBytes(stable,data);
string target=FileFor(s);
            if(s.Folder){
                var imageList = SHGetFileInfo(s.Target,0,out var previousImage,(uint)Marshal.SizeOf<ShellIconInfo>(),0x4000);
                if(!s.Existed)File.WriteAllText(target,"",Encoding.Unicode);
                File.SetAttributes(target,File.GetAttributes(target)&~FileAttributes.ReadOnly);
                if(!WritePrivateProfileString(".ShellClassInfo","IconFile",stable,target)||!WritePrivateProfileString(".ShellClassInfo","IconIndex","0",target)||!WritePrivateProfileString(".ShellClassInfo","IconResource",stable+",0",target))throw new IOException("无法写入文件夹图标");
                File.SetAttributes(target,File.GetAttributes(target)|FileAttributes.Hidden|FileAttributes.System);
                File.SetAttributes(s.Target,s.FolderAttributes|FileAttributes.System);
                if (imageList != IntPtr.Zero)
                    NotifyImage(0x8000,0x1003,IntPtr.Zero,new IntPtr(previousImage.Index));
            }else if(Path.GetExtension(target).Equals(".url",StringComparison.OrdinalIgnoreCase)){if(!WritePrivateProfileString("InternetShortcut","IconFile",stable,target)||!WritePrivateProfileString("InternetShortcut","IconIndex","0",target))throw new IOException("无法写入网址快捷方式图标");}else{
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
                dynamic link=shell.CreateShortcut(target);
                try{link.IconLocation=stable+",0";link.Save();dynamic saved=shell.CreateShortcut(target);try{string actual=saved.IconLocation;if(!string.Equals(actual.Trim().TrimEnd('0').TrimEnd(' ', ',').Trim('"'),stable,StringComparison.OrdinalIgnoreCase))throw new IOException("快捷方式未保存图标："+Path.GetFileName(target));}finally{Marshal.FinalReleaseComObject(saved);}}finally{Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
            }
            Refresh(s);
        }}
        catch
        {
            foreach (var snapshot in list.AsEnumerable().Reverse()) RestoreSnapshot(snapshot);
            if (originals.Count == 0) File.Delete(Journal);
            else
            {
                File.WriteAllText(Journal + ".tmp", JsonSerializer.Serialize(originals));
                File.Move(Journal + ".tmp", Journal, true);
            }
            foreach (var snapshot in list) File.Delete(snapshot.Backup);
            throw;
        }
        foreach(var s in list.Where(s=>originals.Any(x=>x.Target.Equals(s.Target,StringComparison.OrdinalIgnoreCase))))if(s.Existed)File.Delete(s.Backup);
    }
    public string[] Targets=>Pending?JsonSerializer.Deserialize<List<Snapshot>>(File.ReadAllText(Journal)).Select(x=>x.Target).ToArray():Array.Empty<string>(); public void Restore(HashSet<string> targets=null){using var guard=File.Open(Path.Combine(root,"lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);RestoreCore(targets);}
    void RestoreCore(HashSet<string> targets=null){
        var list=JsonSerializer.Deserialize<List<Snapshot>>(File.ReadAllText(Journal));
        foreach(var s in list.Where(x=>targets==null||targets.Contains(x.Target))) RestoreSnapshot(s);
        var keep=list.Where(x=>targets!=null&&!targets.Contains(x.Target)).ToList();if(keep.Count==0)File.Delete(Journal);else{File.WriteAllText(Journal+".tmp",JsonSerializer.Serialize(keep));File.Move(Journal+".tmp",Journal,true);}foreach(var s in list.Except(keep))if(s.Existed)File.Delete(s.Backup);
    }
    static void RestoreSnapshot(Snapshot s)
    {
            var file=FileFor(s);
            if(File.Exists(file))File.SetAttributes(file,FileAttributes.Normal);
            if(s.Existed){File.Copy(s.Backup,file,true);File.SetAttributes(file,s.Attributes);}
            else File.Delete(file);
            if(s.Folder)File.SetAttributes(s.Target,s.FolderAttributes);
            Refresh(s);
    }
}







