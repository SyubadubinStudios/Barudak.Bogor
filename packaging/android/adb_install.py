"""Installs an APK on the connected Android device and confirms the install dialog by itself.

    python packaging/android/adb_install.py path/to/app.apk [--launch com.syubadubin.barudakbogor]

Some vendor ROMs (Huawei EMUI / HarmonyOS, Xiaomi MIUI, Oppo ColorOS, Vivo) stop every `adb install`
with an on-screen "Install via USB?" prompt that must be tapped on the device. While `adb install`
waits, this script reads the screen with `uiautomator dump` and taps the button that continues the
install.

It is deliberately narrow, because those installers are also app stores: after the prompt, EMUI shows
"You may also like" with an INSTALL button under every recommended app, and a script that taps any
"install" button installs strangers' apps (an earlier version of this script did exactly that). So a
button is only pressed when
  * everything on screen belongs to a known package installer (INSTALLERS),
  * on installers that are also stores (STORES), the screen names the app being installed (its label,
    read from the APK, or its package name),
  * the button's view id is its own (the INSTALL buttons of a list of apps share one id) and it is the
    only such confirm button on screen, and
  * `adb install` has not finished yet.
The labels it looks for are in English and Indonesian; add more to CONFIRM if a device shows
something else.

Needs only Python 3 and adb (ANDROID_HOME, ANDROID_SDK_ROOT, %LOCALAPPDATA%/Android/Sdk or PATH).
"""
import os
import re
import shutil
import subprocess
import sys
import threading
import time
import zipfile

# Buttons that let the install go on, most specific first. Matched against a button's whole label.
CONFIRM = [
    "continue installation", "install anyway", "lanjutkan penginstalan", "tetap instal", "tetap pasang",
    "install", "instal", "pasang", "allow", "izinkan", "ok", "continue", "lanjutkan",
]
# Never press these.
REFUSE = ["cancel", "batal", "do not", "jangan", "deny", "tolak", "uninstall", "copot"]
# Packages whose windows show the install prompt (system installer and vendor ones).
INSTALLERS = [
    "com.android.packageinstaller", "com.google.android.packageinstaller",
    "com.huawei.appmarket",           # EMUI / HarmonyOS: InstallDistActivity
    "com.miui.packageinstaller", "com.miui.securitycenter",
    "com.coloros.safecenter", "com.oplus.appdetail", "com.heytap.market",
    "com.vivo.secime.service", "com.bbk.account",
    "com.samsung.android.packageinstaller",
]
# Installers that are app stores too: their screens also list other apps to install, so a prompt there
# must name the app being installed before anything is pressed.
STORES = ["com.huawei.appmarket", "com.heytap.market", "com.oplus.appdetail", "com.miui.securitycenter"]


def adb_path():
    for root in (os.environ.get("ANDROID_HOME"), os.environ.get("ANDROID_SDK_ROOT"),
                 os.path.join(os.environ.get("LOCALAPPDATA", ""), "Android", "Sdk")):
        if root:
            exe = os.path.join(root, "platform-tools", "adb.exe" if os.name == "nt" else "adb")
            if os.path.exists(exe):
                return exe
    found = shutil.which("adb")
    if not found:
        sys.exit("adb not found: install the Android SDK platform-tools")
    return found


ADB = adb_path()


def adb(*args, timeout=30):
    return subprocess.run([ADB, *args], capture_output=True, text=True, encoding="utf-8",
                          errors="replace", timeout=timeout)


def apk_identity(apk):
    """(package name, label) of the APK, read with aapt2 from the SDK when it is there."""
    sdk = os.path.dirname(os.path.dirname(ADB))
    tools = os.path.join(sdk, "build-tools")
    aapt = None
    if os.path.isdir(tools):
        for version in sorted(os.listdir(tools), reverse=True):
            candidate = os.path.join(tools, version, "aapt2.exe" if os.name == "nt" else "aapt2")
            if os.path.exists(candidate):
                aapt = candidate
                break
    if aapt:
        out = subprocess.run([aapt, "dump", "badging", apk], capture_output=True, text=True,
                             encoding="utf-8", errors="replace").stdout
        package = re.search(r"package: name='([^']+)'", out)
        label = re.search(r"application-label:'([^']+)'", out)
        if package:
            return package.group(1), label.group(1) if label else package.group(1)
    with zipfile.ZipFile(apk):
        pass                                  # at least make sure it is a package
    name = os.path.basename(apk)
    package = name.split("-Signed")[0] if name.startswith("com.") else "com.syubadubin.barudakbogor"
    return package, package


def screen_nodes():
    """Every labelled node on screen: dicts with label, x, y (centre), package, id, clickable."""
    dump = adb("exec-out", "uiautomator", "dump", "/dev/tty", timeout=20).stdout
    nodes = []
    for node in re.finditer(r"<node [^>]*>", dump):
        attrs = dict(re.findall(r'(\w[\w-]*)="([^"]*)"', node.group(0)))
        label = (attrs.get("text") or attrs.get("content-desc") or "").strip()
        bounds = re.findall(r"\d+", attrs.get("bounds", ""))
        if label and len(bounds) == 4 and attrs.get("enabled") != "false":
            x0, y0, x1, y1 = map(int, bounds)
            nodes.append({"label": label, "x": (x0 + x1) // 2, "y": (y0 + y1) // 2,
                          "package": attrs.get("package", ""), "id": attrs.get("resource-id", ""),
                          "clickable": attrs.get("clickable") == "true"})
    return nodes


def press_confirm(package, label):
    """Taps the confirm button of an install prompt for this app. Returns the button's label, or None."""
    nodes = screen_nodes()
    owners = {n["package"] for n in nodes}
    if not owners or not owners <= set(INSTALLERS):
        return None                           # something other than an installer is in front
    text = " ".join(n["label"].lower() for n in nodes)
    if owners & set(STORES) and label.lower() not in text and package.lower() not in text:
        return None                           # a store page, or a prompt for some other app
    # A view id used by several clickable nodes is a list item: the INSTALL under each recommended app
    # shares one id, the prompt's own button has an id of its own.
    ids = {}
    for n in nodes:
        if n["clickable"] and n["id"]:
            ids[n["id"]] = ids.get(n["id"], 0) + 1
    buttons = [n for n in nodes
               if n["clickable"] and n["label"].lower() in CONFIRM
               and not any(word in n["label"].lower() for word in REFUSE)
               and ids.get(n["id"], 0) <= 1]
    if len(buttons) != 1:
        return None                           # none, or still more than one: do not guess
    button = buttons[0]
    adb("shell", "input", "tap", str(button["x"]), str(button["y"]))
    return button["label"]


def install(apk):
    package, label = apk_identity(apk)
    result = {}

    def run():
        result["out"] = adb("install", "-r", "-d", apk, timeout=900)

    worker = threading.Thread(target=run, daemon=True)
    worker.start()
    pressed = []
    started = time.time()
    while worker.is_alive():
        time.sleep(1.5)
        if time.time() - started < 2 or not worker.is_alive():
            continue
        try:
            name = press_confirm(package, label)
        except subprocess.TimeoutExpired:
            name = None
        if name:
            pressed.append(name)
            print(f"  tapped '{name}' on the device")
            time.sleep(3)
    worker.join()
    out = result["out"]
    text = (out.stdout + out.stderr).strip()
    print(text)
    if "INSTALL_FAILED_UPDATE_INCOMPATIBLE" in text:
        # Release builds are signed with the upload key, test builds with the SDK debug key, and Android
        # refuses to replace one with the other. Removing the app first deletes its save, so leave that
        # decision to a person.
        print("The installed copy is signed with a different key (debug vs. upload key). Either install a build\n"
              "signed like the installed one, or remove the app first (this deletes its save on the device):\n"
              "  adb uninstall " + package)
    if "Success" not in text:
        sys.exit(1)
    # Leave the installer's "installed / you may also like" page with Back, never with a tap.
    time.sleep(1.5)
    if {n["package"] for n in screen_nodes()} & set(INSTALLERS):
        adb("shell", "input", "keyevent", "KEYCODE_BACK")
    return package


def main():
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    apk = args[0]
    launch = args[args.index("--launch") + 1] if "--launch" in args else None
    devices = [line.split()[0] for line in adb("devices").stdout.splitlines()[1:] if line.strip().endswith("device")]
    if not devices:
        sys.exit("no Android device attached (adb devices is empty)")
    # The prompt only shows on an awake, unlocked screen.
    adb("shell", "input", "keyevent", "KEYCODE_WAKEUP")
    print(f"Installing {os.path.basename(apk)} on {devices[0]}...")
    install(apk)
    if launch:
        adb("shell", "monkey", "-p", launch, "-c", "android.intent.category.LAUNCHER", "1")
        print(f"Launched {launch}")


if __name__ == "__main__":
    main()
