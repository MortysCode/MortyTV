$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
if(!$env:JAVA_HOME){$env:JAVA_HOME="$pwd/bin/jdk"}
$env:Path="$env:JAVA_HOME/bin;$env:Path"
$tools="$pwd/bin/build"
$jar="$pwd/bin/platform/android.jar"
if(!(Test-Path $jar)){
    $tools="$env:ANDROID_HOME/build-tools/36.0.0"
    $jar="$env:ANDROID_HOME/platforms/android-36/android.jar"
}
function Invoke-BuildTool($exe) {
    & $exe @args
    if($LASTEXITCODE){throw "Failed: $exe"}
}
$out="bin/home-$([guid]::NewGuid())"
New-Item -ItemType Directory $out | Out-Null
Invoke-BuildTool javac -encoding UTF-8 -source 8 -target 8 '-Xlint:-options' -classpath $jar -d $out launcher/Home.java
Invoke-BuildTool jar cf "$out/home.jar" -C $out ru
Invoke-BuildTool "$tools/d8.bat" --min-api 28 --lib $jar --output $out "$out/home.jar"
New-Item -ItemType Directory "$out/assets" | Out-Null
Copy-Item morty.png "$out/assets/morty.png"
Invoke-BuildTool "$tools/aapt.exe" package -A "$out/assets" -f -M launcher/AndroidManifest.xml -I $jar -F "$out/raw.apk"
Push-Location $out
try {Invoke-BuildTool "$tools/aapt.exe" add raw.apk classes.dex} finally {Pop-Location}
Invoke-BuildTool "$tools/zipalign.exe" -f 4 "$out/raw.apk" "$out/aligned.apk"
$key="$env:USERPROFILE/.android/mortytv-debug.keystore"
if(!(Test-Path $key)){
    Invoke-BuildTool keytool -genkeypair -keystore $key -storepass android -alias mortytv -keyalg RSA -validity 10000 -dname CN=MortyTV
}
Invoke-BuildTool "$tools/apksigner.bat" sign --v4-signing-enabled false --ks $key --ks-pass pass:android --out launcher/MortyTV-Launcher.apk "$out/aligned.apk"
Invoke-BuildTool "$tools/apksigner.bat" verify launcher/MortyTV-Launcher.apk



