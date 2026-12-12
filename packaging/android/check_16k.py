"""Checks that every native library in an APK or AAB is ready for 16 KB memory pages.

    python packaging/android/check_16k.py dist/out/BarudakBogor-<version>.aab

Google Play requires apps that target Android 15+ to work on devices with 16 KB pages: every LOAD
segment of every arm64 .so must be aligned to at least 16 KB (0x4000). Reads the ELF program headers
directly, so no NDK is needed. Exits with 1 when a library is not aligned.
"""
import struct
import sys
import zipfile


def load_alignments(data):
    if data[:4] != b"\x7fELF" or data[4] != 2:          # 64-bit ELF only (arm64)
        return None
    endian = "<" if data[5] == 1 else ">"
    phoff = struct.unpack_from(endian + "Q", data, 0x20)[0]
    phentsize, phnum = struct.unpack_from(endian + "HH", data, 0x36)
    aligns = []
    for i in range(phnum):
        base = phoff + i * phentsize
        p_type = struct.unpack_from(endian + "I", data, base)[0]
        if p_type == 1:                                  # PT_LOAD
            aligns.append(struct.unpack_from(endian + "Q", data, base + 0x30)[0])
    return aligns


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    bad = 0
    count = 0
    with zipfile.ZipFile(sys.argv[1]) as package:
        for name in package.namelist():
            if not name.endswith(".so") or "arm64-v8a" not in name:
                continue
            aligns = load_alignments(package.read(name))
            if aligns is None:
                continue                                 # .NET packs some data files as .so; not ELF
            count += 1
            smallest = min(aligns) if aligns else 0
            if smallest < 0x4000:
                bad += 1
                print(f"NOT 16 KB  {name}: LOAD alignment {smallest:#x}")
    print(f"{count} ELF libraries checked, {bad} not aligned to 16 KB")
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
