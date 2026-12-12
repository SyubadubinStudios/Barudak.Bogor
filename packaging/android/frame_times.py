"""Frame times of the game on a connected Android device, read from SurfaceFlinger.

    python packaging/android/frame_times.py            # the last ~128 frames the game presented

SurfaceFlinger keeps the present times of the last 128 frames of each layer; the game draws into the
SurfaceView layer of its activity. Prints the median and the 90th percentile frame time and the fps.
"""
import os
import shutil
import subprocess
import sys

PACKAGE = "com.syubadubin.barudakbogor"
LAYER = f"SurfaceView - {PACKAGE}/{PACKAGE}.MainActivity#0"


def adb_path():
    for root in (os.environ.get("ANDROID_HOME"), os.environ.get("ANDROID_SDK_ROOT"),
                 os.path.join(os.environ.get("LOCALAPPDATA", ""), "Android", "Sdk")):
        if root:
            candidate = os.path.join(root, "platform-tools", "adb.exe" if os.name == "nt" else "adb")
            if os.path.exists(candidate):
                return candidate
    return shutil.which("adb") or "adb"


def main():
    out = subprocess.run([adb_path(), "shell", f"dumpsys SurfaceFlinger --latency '{LAYER}'"],
                         capture_output=True, text=True, check=True).stdout.splitlines()
    presented = []
    for line in out[1:]:
        parts = line.split()
        if len(parts) == 3 and 0 < int(parts[1]) < 2**62:
            presented.append(int(parts[1]))
    if len(presented) < 3:
        sys.exit("No frames: is the game in front and drawing?")
    gaps = sorted((b - a) / 1e6 for a, b in zip(presented, presented[1:]))
    median = gaps[len(gaps) // 2]
    p90 = gaps[int(len(gaps) * 0.9)]
    print(f"{len(gaps)} frames over {(presented[-1] - presented[0]) / 1e9:.1f} s: "
          f"median {median:.1f} ms ({1000 / median:.1f} fps), 90th percentile {p90:.1f} ms")


if __name__ == "__main__":
    main()
