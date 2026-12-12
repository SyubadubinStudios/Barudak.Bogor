#!/usr/bin/env bash
# Barudak Bogor - builds the signed Android packages (Windows Git Bash, Linux or macOS):
#   dist/out/BarudakBogor-<version>.aab                 upload this one to Google Play
#   dist/out/BarudakBogor-<version>-android-arm64.apk   sideloading and testing
#
#   packaging/android/build-android.sh [version]        version defaults to <Version> in Directory.Build.props
#
# Needs the .NET 10 Android workload (dotnet workload install android), the Android SDK and the upload key.
# The key lives outside the repository; by default in ~/.barudakbogor-signing:
#   BB_KEYSTORE            path to upload.jks           (default ~/.barudakbogor-signing/upload.jks)
#   BB_KEYSTORE_PASSWORD   keystore password            (default: read from upload-password.txt next to it)
#   BB_KEY_PASSWORD        key password                 (default: the keystore password; keytool PKCS12 uses one)
# Without a key the packages are signed with the SDK debug key: fine for testing, refused by Google Play.
#
# Raise <ApplicationVersion> (the versionCode) in src/BarudakBogor.Android/BarudakBogor.Android.csproj
# before every Play upload: Play refuses a versionCode it has already seen.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
PROPS_VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$ROOT/Directory.Build.props" | head -1)"
VERSION="${1:-$PROPS_VERSION}"
OUT="$ROOT/dist/android"
DIST="$ROOT/dist/out"

SIGNING="$HOME/.barudakbogor-signing"
BB_KEYSTORE="${BB_KEYSTORE:-$SIGNING/upload.jks}"
KEY_ARGS=()
if [ -f "$BB_KEYSTORE" ]; then
  if [ -z "${BB_KEYSTORE_PASSWORD:-}" ] && [ -f "$(dirname "$BB_KEYSTORE")/upload-password.txt" ]; then
    BB_KEYSTORE_PASSWORD="$(cat "$(dirname "$BB_KEYSTORE")/upload-password.txt")"
  fi
  : "${BB_KEYSTORE_PASSWORD:?set BB_KEYSTORE_PASSWORD for $BB_KEYSTORE}"
  BB_KEY_PASSWORD="${BB_KEY_PASSWORD:-$BB_KEYSTORE_PASSWORD}"
  export BB_KEYSTORE_PASSWORD BB_KEY_PASSWORD
  KEY_ARGS=(-p:AndroidKeyStorePath="$BB_KEYSTORE" -p:AndroidKeyAliasName=upload)
  echo "Signing with the upload key $BB_KEYSTORE"
else
  echo "No upload key at $BB_KEYSTORE: signing with the debug key (not accepted by Google Play)."
fi

echo "Building Barudak Bogor $VERSION for Android..."
rm -rf "$OUT"
dotnet publish "$ROOT/src/BarudakBogor.Android/BarudakBogor.Android.csproj" -c Release \
  -f net10.0-android -r android-arm64 -p:Version="$VERSION" ${KEY_ARGS[@]+"${KEY_ARGS[@]}"} -o "$OUT"

mkdir -p "$DIST"
cp "$OUT/com.syubadubin.barudakbogor-Signed.aab" "$DIST/BarudakBogor-$VERSION.aab"
cp "$OUT/com.syubadubin.barudakbogor-Signed.apk" "$DIST/BarudakBogor-$VERSION-android-arm64.apk"
ls -l "$DIST/BarudakBogor-$VERSION.aab" "$DIST/BarudakBogor-$VERSION-android-arm64.apk"
echo "Install on a connected device: python packaging/android/adb_install.py \"$DIST/BarudakBogor-$VERSION-android-arm64.apk\" --launch com.syubadubin.barudakbogor"
