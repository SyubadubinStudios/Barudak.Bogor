# Getting started

Made by Ariana Mischa Fadhila of Syubadubin Studios. · [Bahasa Indonesia](../id/memulai.md)

![Launch screen](../images/launch.png)

## Requirements

- 64-bit Windows 10 or 11 (the only platform tested so far)
- .NET SDK 10
- A GPU with DirectX 12. Integrated graphics work: on Intel UHD 620 about 55-60 fps at Hemat and 30 fps at Sedang or Tinggi.

Rust is **not** needed to build the game: the Three.Net native core comes prebuilt in the `ThreeNet.Native` NuGet package.

## Build, run, test

```bash
dotnet build BarudakBogor.slnx -c Release
dotnet run --project src/BarudakBogor.Game -c Release
dotnet test tests/BarudakBogor.Core.Tests
dotnet test tests/BarudakBogor.Core.Tests --filter "FullyQualifiedName~PrologueCanBePlayedThrough"
```

## Command line

| Option | What it does |
|---|---|
| `--capture <folder>` | Plays a scripted tour, saves a screenshot at each stop, then exits. The pictures in the docs come from this. |
| `--bench <file>` | Drives the same stretch at each quality level and writes the frame rates to a text file. |

## First minutes

1. Pick a character on the title screen and choose **Main baru** (New game).
2. Walk to the gold beacon next to Tugu Kujang and press **E** to start "Tas Misterius".
3. Press **M** for the map. Click any place and take an ojek there for a fare.
4. Press **Esc** for missions, careers, settings and the control list.

![Title](../images/title.png)

## Settings

- **Language**: Indonesian or English, switchable at any time.
- **Graphics quality**: Hemat (economy), Sedang (balanced), Tinggi (high). Hemat renders at lower resolution without shadows.
- **Sound** and **volume**.

Saves and settings live in `%AppData%\BarudakBogor`. The game saves when a mission is completed, when you leave, and on **F5**.

## Android

The Android app (`src/BarudakBogor.Android`) needs a 64-bit (arm64) device with Vulkan 1.1; Android 8.0 or later.

```bash
dotnet workload install android
bash packaging/android/build-android.sh     # dist/out/BarudakBogor-<version>.aab (Google Play) and -android-arm64.apk
python packaging/android/adb_install.py dist/out/BarudakBogor-<version>-android-arm64.apk --launch com.syubadubin.barudakbogor
```

- The build script signs with the upload key in `~/.barudakbogor-signing` when it is there, and with the SDK debug key otherwise.
- `adb_install.py` approves the "install over USB" prompt that EMUI, MIUI and ColorOS show. It only presses the confirm button of an installer that names this app, never an install button from a list of recommended apps.
- Touch controls: a virtual stick at the bottom left, swipe anywhere else to turn the camera, buttons for action, run, jump (on foot) and throttle, brake, horn (in a vehicle). The interface is scaled so the 1280 x 720 layout fits any screen.
- Android only offers Hemat graphics and has no sound yet. On the test tablet (Kirin 710, Mali-G51) the game runs at about 3–5 fps, and once in a while (after 8–10 minutes) the GPU device is lost and the app closes.
- The screenshot tour runs on the device too: `adb shell am start -S -n com.syubadubin.barudakbogor/.MainActivity --ez capture true [--es only a,b] [--es quality Hemat]`, then `adb pull /sdcard/Android/data/com.syubadubin.barudakbogor/files/capture`.
- `packaging/android/frame_times.py` reads the game's real frame times from SurfaceFlinger; `check_16k.py` checks the 16 KB page alignment Google Play requires.

Everything for the Play Store listing (texts, graphics, privacy policy, questionnaire answers) is in `store/play`.

## Regenerating assets

```bash
blender --background --python assets/blender/build_all.py        # the 46 low-poly models
blender --background --python assets/blender/optimize_rodin.py   # game-ready versions of the Rodin models
```

## Troubleshooting

| Symptom | What to do |
|---|---|
| Low frame rate | Set graphics quality to Hemat; make the window smaller. |
| No sound | The settings tab shows the reason if no audio device was found. The game runs silent. |
| `DllNotFoundException: threenet_core` | Restore NuGet packages (`dotnet restore`). |
