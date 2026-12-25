#!/usr/bin/env bash
# Manual APK build for PC Deck (no Gradle required).
# Usage: ./build_apk.sh [output-apk-path]
set -euo pipefail
cd "$(dirname "$0")"

TC="${PCDECK_TOOLCHAIN:-${LOCALAPPDATA:-$HOME/AppData/Local}/pcdeck-toolchain}"
JDK="$TC/jdk/jdk-17.0.21.1+2"
BT="$TC/sdk/build-tools/35.0.0"
AJ="$TC/sdk/platforms/android-35/android.jar"
OUT="${1:-../dist/PCDeck.apk}"
KS="keystore/pcdeck.jks"
KS_PASS_FILE="keystore/pcdeck.pass"

# Keystore password comes from PCDECK_KS_PASS or keystore/pcdeck.pass (both local, never committed).
if [ -z "${PCDECK_KS_PASS:-}" ] && [ -f "$KS_PASS_FILE" ]; then
    PCDECK_KS_PASS="$(tr -d '\r\n' < "$KS_PASS_FILE")"
fi
if [ -z "${PCDECK_KS_PASS:-}" ]; then
    if [ -f "$KS" ]; then
        echo "ERROR: keystore password not set (put it into $KS_PASS_FILE or export PCDECK_KS_PASS)" >&2
        exit 1
    fi
    mkdir -p keystore
    PCDECK_KS_PASS="$(head -c 18 /dev/urandom | base64 | tr -d '/+=' | cut -c1-20)"
    (umask 077; printf '%s\n' "$PCDECK_KS_PASS" > "$KS_PASS_FILE")
    echo "New keystore: password saved to $KS_PASS_FILE"
fi

rm -rf build
mkdir -p build/classes build/dex build/gen

echo "[1/6] aapt2 compile"
"$BT/aapt2.exe" compile --dir res -o build/res.zip

echo "[2/6] aapt2 link"
"$BT/aapt2.exe" link -o build/base.apk -I "$AJ" --manifest AndroidManifest.xml \
    -R build/res.zip --java build/gen --min-sdk-version 26 --target-sdk-version 35 --auto-add-overlay

echo "[3/6] javac"
"$JDK/bin/javac.exe" -encoding UTF-8 -source 8 -target 8 -Xlint:-options \
    -bootclasspath "$AJ" -classpath "$AJ;$BT/core-lambda-stubs.jar" \
    -d build/classes build/gen/ru/pcdeck/app/R.java java/ru/pcdeck/app/*.java

echo "[4/6] d8"
"$JDK/bin/java.exe" -cp "$BT/lib/d8.jar" com.android.tools.r8.D8 --release \
    --lib "$AJ" --min-api 26 --output build/dex $(find build/classes -name '*.class')

"$JDK/bin/jar.exe" --update --file build/base.apk --no-manifest -C build/dex classes.dex

echo "[5/6] zipalign"
"$BT/zipalign.exe" -f 4 build/base.apk build/aligned.apk

echo "[6/6] sign"
mkdir -p keystore
if [ ! -f "$KS" ]; then
    "$JDK/bin/keytool.exe" -genkeypair -keystore "$KS" -alias pcdeck -keyalg RSA -keysize 2048 \
        -validity 10000 -storepass "$PCDECK_KS_PASS" -keypass "$PCDECK_KS_PASS" -dname "CN=PC Deck, O=PC Deck, C=RU"
fi
mkdir -p "$(dirname "$OUT")"
"$JDK/bin/java.exe" -jar "$BT/lib/apksigner.jar" sign --ks "$KS" --ks-pass "pass:$PCDECK_KS_PASS" \
    --key-pass "pass:$PCDECK_KS_PASS" --out "$OUT" build/aligned.apk
rm -f "$OUT.idsig"
"$JDK/bin/java.exe" -jar "$BT/lib/apksigner.jar" verify "$OUT"
echo "BUILT: $OUT"
