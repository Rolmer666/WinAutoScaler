using System;
using System.Runtime.InteropServices;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading;
using System.Text.Json;
using System.Collections.Generic;

// AutoEscala 3.2: cambio manual con confirmacion; sin residente ni tareas.
internal static class Program
{
    const uint QDC_ONLY_ACTIVE_PATHS = 2;
    const int DPI_SET = -4;
    const int DPI_GET = -3; // Windows no documenta esta peticion; puede no estar soportada.
    static readonly int[] DpiValues = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };

    [StructLayout(LayoutKind.Sequential)] struct Luid { public uint Low; public int High; }
    [StructLayout(LayoutKind.Sequential)] struct Rational { public uint Numerator, Denominator; }
    [StructLayout(LayoutKind.Sequential)] struct SourceInfo { public Luid Adapter; public uint Id, ModeInfoIdx, StatusFlags; }
    [StructLayout(LayoutKind.Sequential)] struct TargetInfo
    {
        public Luid Adapter; public uint Id, ModeInfoIdx, OutputTechnology, Rotation, Scaling;
        public Rational RefreshRate;
        public uint ScanLineOrdering;
        [MarshalAs(UnmanagedType.Bool)] public bool TargetAvailable;
        public uint StatusFlags;
    }
    [StructLayout(LayoutKind.Sequential)] struct PathInfo { public SourceInfo Source; public TargetInfo Target; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)] struct DeviceInfoHeader { public int Type; public uint Size; public Luid Adapter; public uint Id; }
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct SourceDeviceName {
        public DeviceInfoHeader Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string ViewGdiDeviceName;
    }
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct DevMode {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string DeviceName;
        public short SpecVersion, DriverVersion, Size, DriverExtra;
        public uint Fields;
        public int PositionX, PositionY;
        public uint DisplayOrientation, DisplayFixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string FormName;
        public short LogPixels;
        public uint BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
        public uint ICMMethod, ICMIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }
    [DllImport("user32.dll", EntryPoint="EnumDisplaySettingsW", CharSet=CharSet.Unicode)]
    [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DevMode mode);
    [DllImport("user32.dll", EntryPoint="DisplayConfigGetDeviceInfo", CharSet=CharSet.Unicode)]
    static extern int GetSourceName(ref SourceDeviceName request);
    [StructLayout(LayoutKind.Sequential)] struct DpiGet { public DeviceInfoHeader Header; public int MinRelative, CurrentRelative, MaxRelative; }
    [StructLayout(LayoutKind.Sequential)] struct DpiSet { public DeviceInfoHeader Header; public int RelativeScale; }
    [DllImport("user32.dll", EntryPoint="DisplayConfigSetDeviceInfo")] static extern int SetDpiInfo(ref DpiSet request);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint paths, [Out] PathInfo[] pathArray, ref uint modes, IntPtr modesArray, IntPtr topology);
    [DllImport("user32.dll", EntryPoint="DisplayConfigGetDeviceInfo")] static extern int GetDpiInfo(ref DpiGet request);

    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct TargetName {
        public DeviceInfoHeader Header;
        public uint Flags, Technology;
        public ushort Manufacturer, Product;
        public uint Connector;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Path;
    }
    [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")]
    static extern int GetTargetName(ref TargetName request);
    static string Legacy(PathInfo p)=>$"{p.Target.Adapter.High:X8}-{p.Target.Adapter.Low:X8}-{p.Target.Id}";
    static string Identity(PathInfo p)
    {
        var name=new TargetName{Header=new(){Type=2,Size=(uint)Marshal.SizeOf<TargetName>(),Adapter=p.Target.Adapter,Id=p.Target.Id},Name="",Path=""};
        if(GetTargetName(ref name)!=0 || string.IsNullOrWhiteSpace(name.Path))return Legacy(p);
        return "id-"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(name.Path.ToUpperInvariant())))[..24];
    }
    public sealed class Profile { public bool Enabled {get;set;} public int Solo {get;set;} = 125; public int Multiple {get;set;} = 100; }
    static void Main(string[] args)
    {
        var sb = new StringBuilder();
        void Line(string s) { Console.WriteLine(s); sb.AppendLine(s); }
        Line("AutoEscala Native 3.3 | Automatico, una sola comprobacion");
        bool list = args.Length == 1 && args[0] == "--list";
        bool restore=args.Length==1 && args[0]=="--restore";
        bool configured = restore || (args.Length == 1 && args[0] == "--configured");
        bool automatic = (args.Length == 1 && args[0] == "--auto") || configured;
        bool wantsChange = automatic || (args.Length == 2 && args[0] == "--set" && (args[1] == "100" || args[1] == "125"));
        if (args.Length != 0 && !wantsChange && !list) { Line("Uso: AutoEscala.exe [--auto | --set 100|125]"); return; }
        int requested = automatic ? 0 : wantsChange ? int.Parse(args[1]) : 0;

        int rc = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint nPaths, out uint nModes);
        if (rc != 0 || nPaths == 0 || nPaths > 32) { Line($"Error de enumeracion: {rc}; paths={nPaths}"); Save(); return; }
        var paths = new PathInfo[nPaths];
        // DISPLAYCONFIG_MODE_INFO has a 64-byte native layout on x64. Use a generous buffer.
        IntPtr modeBuffer = Marshal.AllocHGlobal(128 * checked((int)Math.Max(nModes, 1)));
        try { rc = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref nPaths, paths, ref nModes, modeBuffer, IntPtr.Zero); }
        finally { Marshal.FreeHGlobal(modeBuffer); }
        if (rc != 0) { Line($"QueryDisplayConfig fallo: {rc}"); Save(); return; }
        Line($"Rutas activas: {nPaths}");
        if (automatic && !configured) requested = nPaths == 1 ? 125 : 100;
        var configFile = Path.Combine(AppPaths.Data,restore?"previous-scales.json":"perfiles.json");
        Dictionary<string, Profile> profiles = new();
        if (configured && File.Exists(configFile)) {
            try { profiles = JsonSerializer.Deserialize<Dictionary<string, Profile>>(File.ReadAllText(configFile)) ?? new(); }
            catch (Exception ex) { Line("Configuracion invalida: " + ex.Message); Save(); return; }
        }
        bool useSets=false;
        try{
            using var options=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppPaths.Data,"options6.json")));
            useSets=!restore && options.RootElement.GetProperty("BySet").GetBoolean();
        }catch{}
        var identities=paths.Take((int)nPaths).Select(Identity).ToArray();
        if(identities.Distinct().Count()!=nPaths)identities=paths.Take((int)nPaths).Select(Legacy).ToArray();
        string combination = "set:"+string.Join(",",identities.Order(StringComparer.Ordinal))+":";
        int internalCount = paths.Take((int)nPaths).Count(p => p.Target.OutputTechnology == 0x80000000);
        if (wantsChange && !configured && internalCount != 1) { Line($"ABORTADO: paneles internos detectados={internalCount}; se requiere exactamente uno."); Save(); return; }
        for (int i = 0; i < nPaths; i++)
        {
            var p = paths[i];
            bool internalPanel = p.Target.OutputTechnology == 0x80000000;
            string key=identities[i];
            Line($"Ruta {i+1}: source={p.Source.Id}, target={p.Target.Id}, internal={internalPanel}");
            if (list) {
                Console.WriteLine($"ALIAS|{key}|{Legacy(p)}");
                string gdi = ""; string resolution = "No disponible";
                var source = new SourceDeviceName { Header=new DeviceInfoHeader { Type=1, Size=(uint)Marshal.SizeOf<SourceDeviceName>(), Adapter=p.Source.Adapter, Id=p.Source.Id }, ViewGdiDeviceName="" };
                if (GetSourceName(ref source)==0) {
                    gdi=source.ViewGdiDeviceName ?? "";
                    var mode = new DevMode {DeviceName="",FormName="",Size=(short)Marshal.SizeOf<DevMode>()};
                    if (EnumDisplaySettings(gdi,-1,ref mode)) resolution=$"{mode.PelsWidth} x {mode.PelsHeight}";
                }
                // Optional seventh field: current actual DPI percentage (or ? when unavailable).
                string currentScale="?";
                var dpiNow=new DpiGet {Header=new DeviceInfoHeader {Type=DPI_GET,Size=(uint)Marshal.SizeOf<DpiGet>(),Adapter=p.Source.Adapter,Id=p.Source.Id}};
                if(GetDpiInfo(ref dpiNow)==0) {
                    int idx=-dpiNow.MinRelative+dpiNow.CurrentRelative;
                    if(idx>=0 && idx<DpiValues.Length)currentScale=DpiValues[idx].ToString();
                }
                Console.WriteLine($"MONITOR|{key}|{(internalPanel ? "Portátil / integrada" : "Monitor externo")}|{p.Target.Id}|{resolution}|{gdi}|{currentScale}");
                continue;
            }
            // Importante: el paquete DPI utiliza el ID de SOURCE, no el TARGET.
            var dpi = new DpiGet { Header = new DeviceInfoHeader {
                Type = DPI_GET, Size = (uint)Marshal.SizeOf<DpiGet>(), Adapter = p.Source.Adapter, Id = p.Source.Id } };
            int err = GetDpiInfo(ref dpi);
            if (err != 0) { Line($"  Lectura DPI no disponible: Win32 {err}"); continue; }
            Line($"  DPI relativo: min={dpi.MinRelative}, actual={dpi.CurrentRelative}, max={dpi.MaxRelative}");
            // 0 representa la escala recomendada. Los indices se desplazan segun el minimo relativo.
            int recommendedIndex = -dpi.MinRelative;
            int currentIndex = recommendedIndex + dpi.CurrentRelative;
            if (recommendedIndex >= 0 && recommendedIndex < DpiValues.Length && currentIndex >= 0 && currentIndex < DpiValues.Length)
                Line($"  Escala calculada: {DpiValues[currentIndex]}%; recomendada: {DpiValues[recommendedIndex]}%");
            else Line("  Escala fuera del rango conocido: no se infiere porcentaje.");
            if (configured) {
                Profile? profile=null;
                if(useSets)profiles.TryGetValue(combination+key,out profile);
                if(profile==null && !profiles.TryGetValue(key,out profile) && !profiles.TryGetValue(Legacy(p),out profile))continue;
                if(!profile.Enabled) continue;
                requested = nPaths == 1 ? profile.Solo : profile.Multiple;
                if (!DpiValues.Contains(requested)) { Line("  Perfil no valido, omitido."); continue; }
            }
            if (!wantsChange || (!configured && !internalPanel)) continue;
            if (recommendedIndex < 0 || recommendedIndex >= DpiValues.Length || currentIndex < 0 || currentIndex >= DpiValues.Length) {
                Line("  ABORTADO: no se puede validar el porcentaje actual."); continue;
            }
            int requestedIndex = Array.IndexOf(DpiValues, requested);
            int requestedRelative = requestedIndex - recommendedIndex;
            if (requestedIndex < 0 || requestedRelative < dpi.MinRelative || requestedRelative > dpi.MaxRelative) {
                Line("  ABORTADO: porcentaje fuera del rango soportado."); continue;
            }
            if (requestedRelative == dpi.CurrentRelative) { Line("  Ya tiene la escala solicitada; no se cambia."); continue; }
            Line($"  SOLO PANEL INTERNO: {DpiValues[currentIndex]}% -> {requested}% (relativo {dpi.CurrentRelative} -> {requestedRelative}).");
            if (!automatic) {
                Console.Write("  Para confirmar, escribe CAMBIAR: ");
                if (Console.ReadLine() != "CAMBIAR") { Line("  Cancelado por el usuario."); continue; }
            }
            var set = new DpiSet { Header = new DeviceInfoHeader { Type = DPI_SET,
                Size = (uint)Marshal.SizeOf<DpiSet>(), Adapter = p.Source.Adapter, Id = p.Source.Id },
                RelativeScale = requestedRelative };
            int setResult = SetDpiInfo(ref set);
            Line($"  Resultado de Windows al cambiar DPI: {setResult}");
            if (setResult == 0) {
                System.Threading.Thread.Sleep(1500);
                var verify = new DpiGet { Header = new DeviceInfoHeader { Type = DPI_GET,
                    Size = (uint)Marshal.SizeOf<DpiGet>(), Adapter = p.Source.Adapter, Id = p.Source.Id } };
                int verifyResult = GetDpiInfo(ref verify);
                Line(verifyResult == 0 ? $"  Verificacion: relativo={verify.CurrentRelative}, esperado={requestedRelative}" : $"  Verificacion no disponible: {verifyResult}");
            }
        }
        Save();
        void Save() {
            if(list || configured)return;
            var dir = AppPaths.Data;
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "diagnostico40.txt"), sb.ToString());
        }
    }
}
