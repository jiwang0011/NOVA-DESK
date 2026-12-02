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

For clients with the incremental updater, generate optional patches before building the installer:

```powershell
./updater/Build-Delta.ps1 -FromVersion 2.0.11 -BaseExe Release/v2.0.11/NOVA_DESK.exe -ReleaseDirectory Release/v2.0.12
```

Use the exact executable served by the older release as the base. Repeat for other supported bases. Upload each generated delta with the manifest and full executable. Clients without a matching base use the full executable. Keep the full executable at the existing release URL for older launchers. Build the installer after all patches have been added to the manifest.

## Publishing a downloadable theme

Give the theme a unique folder under Themes and add Wallpaper.jpg and the RecycleEmpty, WPS, Chrome and Feishu preview PNGs. Commit the previews so clients can fetch them from the repository. ZIP the complete theme with the files at the archive root, then upload it as a GitHub Release asset. Add the Id, Title, immutable release asset Url and uppercase SHA-256 Hash to Studio/theme-catalog.json on main after the ZIP is reachable. Installed clients with catalog refresh can discover the theme without a client release.

For subsequent app builds, exclude the complete downloadable theme from bundled content in Studio.csproj. Add preview files to the bundle only when offline previews are wanted. A changed ZIP needs a new URL and hash. Built-in entries omit Url and Hash.
