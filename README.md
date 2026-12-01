# NOVA DESK

Windows desktop customization app built with C#, WPF, and .NET 8. The app project is in `Studio`. Theme artwork is in `Themes`. The bundled TranslucentTB dependency includes its license and source archive under `Studio/Vendor/TranslucentTB`.

## Build for Windows x64

With the .NET 8 SDK installed on Windows, run this from the repository root.

```powershell
dotnet publish Studio/Studio.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Release/Verified-Studio
```

The executable is generated at `Release/Verified-Studio/NOVA_DESK.exe`.

## Package an update

Run `updater/Build.ps1` with a new three-part version and the path to the published executable. Upload `NOVA_DESK_Setup.zip`, `NOVA_DESK.exe`, and `nova-update.json` from the generated version directory to the GitHub Release tagged `v<version>`. Mark that release as latest when it is ready for installed users.

## Publishing a downloadable theme

Add an entry to Studio/theme-catalog.json with a unique Id, Chinese Title, immutable HTTPS release asset Url and uppercase SHA-256 Hash. Store its artwork under Themes/<Id>. Exclude that directory from the full-content glob in Studio.csproj and include only Wallpaper.jpg and the RecycleEmpty, WPS, Chrome and Feishu preview PNGs. ZIP the complete theme with its files at the archive root. Publish the ZIP at the catalog URL together with the new client. The catalog drives both the download page and the local library. A changed ZIP needs a new URL and hash. Built-in entries omit Url and Hash.
