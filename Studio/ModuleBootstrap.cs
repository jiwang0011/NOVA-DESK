using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NovaDesk;

internal static class ModuleBootstrap
{
    internal static readonly string[] Names = ["Themes","Layout","Downloads","Gallery","Focus","Monitor","Workbench","Taskbar"];

    [STAThread]
    static int Main(string[] args)
    {
        var directory = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath!)!, "modules");
        bool probe = args.Length == 2 && args[0] == "--verify-module-set";
        var active = Path.Combine(directory, probe ? "candidate.json" : "active.json");
        var overrides = new Dictionary<string,byte[]>();
        try
        {
            if (File.Exists(active))
            {
                var map = JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllBytes(active))!;
                foreach (var (name,hash) in map)
                {
                    if (!Names.Contains(name) || !Regex.IsMatch(hash, @"\A[A-Fa-f0-9]{64}\z"))
                        throw new InvalidDataException("Invalid module manifest");
                    byte[] bytes = File.ReadAllBytes(Path.Combine(directory, hash + ".dll"));
                    if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(hash,StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Module checksum mismatch");
                    overrides.Add(name,bytes);
                }
            }
            else if(probe) return 2;
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
        {
            if(probe) return 2;
            overrides.Clear();
        }
        foreach(var name in Names)
        {
            string path=Path.Combine(AppContext.BaseDirectory,"module-defaults","NovaDesk."+name+".payload");
            if(!overrides.TryGetValue(name,out var bytes))
            {
                if(!File.Exists(path)) continue; // Normal SDK build uses project references.
                bytes=File.ReadAllBytes(path);
            }
            using var stream=new MemoryStream(bytes,false);
            var assembly=AssemblyLoadContext.Default.LoadFromStream(stream);
            using var pe=new PEReader(new MemoryStream(bytes,false));
            var metadata=pe.GetMetadataReader();
            if(assembly.GetName().Name!="NovaDesk."+name ||
                assembly.ManifestModule.ModuleVersionId!=metadata.GetGuid(metadata.GetModuleDefinition().Mvid)) return 3;
        }
        if(probe)
        {
            foreach(var name in Names) Assembly.Load("NovaDesk."+name).GetTypes();
            ProbeViews();
            File.WriteAllText(args[1],JsonSerializer.Serialize(overrides.Keys));
        }
        else Launch(args);
        return Environment.ExitCode;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Launch(string[] args) => StudioWindow.RunApplication(args);
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ProbeViews()
    {
        var app=new System.Windows.Application();
        var studio=new StudioWindow();
        for(int mode=0; mode<5; mode++) new Board(new DeskState(),mode).Close();
        studio.Close();
    }
}
