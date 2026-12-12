using System.IO.Compression;
using System.Security.Cryptography;
using Velopack;
using Velopack.Locators;

internal static class UpdatePackage
{
    internal static async Task PrepareAsync(UpdateManager manager, UpdateInfo update)
    {
        var target=update.TargetFullRelease;
        if(!manager.IsInstalled || manager.IsPortable!=AppPaths.PortableBundle ||
            target.PackageId!="Rolmer666.WinAutoScaler" || target.Type!=VelopackAssetType.Full ||
            target.Version<=manager.CurrentVersion || target.FileName!=Path.GetFileName(target.FileName) ||
            !target.FileName.EndsWith(".nupkg",StringComparison.OrdinalIgnoreCase) ||
            target.SHA256?.Length!=64 || target.Size<=0)
            throw new InvalidDataException("Paquete de actualización incompatible.");

        await manager.DownloadUpdatesAsync(update);
        await VerifyAsync(target);
        if(AppPaths.PortableBundle)
            await Task.Run(()=>SaveRecovery(AppPaths.PackageRoot,AppPaths.Data));
    }

    internal static Task VerifyAsync(VelopackAsset target) =>
        VerifyFileAsync(Path.Combine(VelopackLocator.Current.PackagesDir ??
            throw new DirectoryNotFoundException("Carpeta de actualizaciones no disponible."),
            target.FileName),target.Size,target.SHA256);

    internal static async Task VerifyFileAsync(string path,long size,string sha256)
    {
        await using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,
            81920,FileOptions.Asynchronous|FileOptions.SequentialScan);
        if(file.Length!=size || !Convert.ToHexString(await SHA256.HashDataAsync(file))
            .Equals(sha256,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("La descarga no coincide con el manifiesto SHA-256.");
    }

    // Keep one recoverable portable version outside the directory replaced by Velopack.
    // Never archive profiles, user files, or downloaded packages.
    internal static void SaveRecovery(string root,string profile)
    {
        var directory=Directory.CreateDirectory(Path.Combine(profile,"Recovery")).FullName;
        var temp=Path.Combine(directory,Guid.NewGuid().ToString("N")+".partial");
        try {
            using(var zip=ZipFile.Open(temp,ZipArchiveMode.Create)) {
                string[] files={".portable","WinAutoScaler.exe","Update.exe","current/sq.version",
                    "current/AutoEscala.exe","current/AutoEscalaPro.exe","current/AutoEscala.ico"};
                foreach(var name in files)
                    zip.CreateEntryFromFile(Path.Combine(root,name),name,CompressionLevel.Fastest);
                foreach(var asset in new[]{"Logo","Monitor","Portatil"})
                    foreach(var suffix in new[]{"","-Dark","-Light"}) {
                        var name=$"current/{asset}{suffix}.png";
                        zip.CreateEntryFromFile(Path.Combine(root,name),name,CompressionLevel.NoCompression);
                    }
            }
            File.Move(temp,Path.Combine(directory,"WinAutoScaler-previous.zip"),true);
        }
        finally { File.Delete(temp); }
    }
}
