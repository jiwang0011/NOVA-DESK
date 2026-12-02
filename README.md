# NOVA DESK

Windows desktop customization app built with C#, WPF, and .NET 8. The app project is in `Studio`. Theme artwork is in `Themes`. The bundled TranslucentTB dependency includes its license and source archive under `Studio/Vendor/TranslucentTB`.

## Build for Windows x64

With the .NET 8 SDK installed on Windows, run this from the repository root.

```powershell
dotnet publish Studio/Studio.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Release/Verified-Studio
```

The executable is generated at `Release/Verified-Studio/NOVA_DESK.exe`.

## Package an update

For a smaller release, run `updater/Prepare-ThemeAssets.ps1 -Destination Release/ThemeAssets` and add `-p:ThemeRoot=<absolute path to Release/ThemeAssets>` to the publish command. This reduces the size of bundled PNG icon previews while retaining the original Windows icons and full-size wallpapers.

Publish `NOVA_DESK.exe`, `NOVA_DESK_Setup.exe`, and `nova-update.json` to the GitHub Release tagged `v<version>`. The manifest contains the version, SHA-256 and executable size in bytes. Build the self-contained installer with `updater/Build-Setup.ps1` using the executable and this manifest. Mark the tested release as latest to enable updates.

## Publishing a downloadable theme

Add an entry to Studio/theme-catalog.json with a unique Id, Chinese Title, immutable HTTPS release asset Url and uppercase SHA-256 Hash. Store its artwork under Themes/<Id>. Exclude that directory from the full-content glob in Studio.csproj and include only Wallpaper.jpg and the RecycleEmpty, WPS, Chrome and Feishu preview PNGs. ZIP the complete theme with its files at the archive root. Publish the ZIP at the catalog URL together with the new client. The catalog drives both the download page and the local library. A changed ZIP needs a new URL and hash. Built-in entries omit Url and Hash.

