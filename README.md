
# AirshipsLadMod

AirshipsLadMod is a unity mod for [LandFall Archives](https://landfall.se/landfall-archives)(Airships 2) that adds:

- More things to land on
- Floor insted of endless pit
- Zoomer
- Speed indecator
- Position reseter.
- Disables Screen Shake

Screenshot:

![cool screenshot](ReadmeAssets/img.png)

## Controls

|Key|Action|
|-|-|
|F9|Log position and time|
|F10|Reset position|
|ctrl + numpad plus|zoom in|
|ctrl + numpad minus|zoom out|

## How To Download

### Compileing

If you dont have the [.net sdk](https://dotnet.microsoft.com/en-us/download), then go do it first.  
Change AirshipsLadMod.csproj's paths to your real paths.  
Go to the console(cmd) and compile it.

```sh
dotnet build
```

Now you have `AirshipsLadMod.dll`

### Installing

Download [BepInEx](https://github.com/BepInEx/BepInEx/releases) and unpack it in the Airships2 main folder.  
Folder structure should look like this:

```text
Airships 2_Data          Directory
BepInEx                  Directory
Mono                     Directory    
.doorstop_version        File
Airships 2.exe           File
changelog.txt            File
doorstop_config.ini      File
UnityCrashHandler64.exe  File
UnityPlayer.dll          File
winhttp.dll              File
WinPixEventRuntime.dll   File
```

Launch Airships 2.exe so BepInEx can create the folder structure.  
Inside BepInEx/plugins place `AirshipsLadMod.dll` and custom_islands.  
That should be all :).
