param(
 [ValidateSet('x64','x86')][string]$Arch='x64',
 [switch]$Lite,[switch]$NoShortcut,
 [ValidateSet("All","Compile","Models","Resume")][string]$Stage="All",
 [string]$Destination
)
$ErrorActionPreference='Stop'
if(!$IsWindows -and $env:OS -ne 'Windows_NT'){throw 'Windows only'}
if(!$Destination){$Destination=Join-Path $env:LOCALAPPDATA "LongNgo\GiongViet-$Arch"}
$Destination=[IO.Path]::GetFullPath($Destination)
if($Arch -eq 'x86'){$Lite=$true}
if($Stage -in @("All","Compile") -and (Test-Path "$Destination\Voice.exe")){throw 'Choose a new -Destination. Existing installation preserved.'}
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
$ProgressPreference='SilentlyContinue'
function Check([string]$task){if($LASTEXITCODE -ne 0){throw "$task failed ($LASTEXITCODE)"}}
function Download([string]$url,[string]$file){
 Write-Host "Downloading $file"
 if(Get-Command curl.exe -ErrorAction SilentlyContinue){
   curl.exe -fsSL --connect-timeout 20 --max-time 180 --retry 2 --retry-delay 3 -o "$file.part" $url
   Check $file
 }else{
   Invoke-WebRequest -UseBasicParsing -TimeoutSec 180 -Uri $url -OutFile "$file.part"
 }
 Move-Item -Force "$file.part" $file
}
function Model([string]$tag,[string]$name,[string]$folder){
 if(Test-Path "$folder/.ready"){return}
 Download "https://github.com/k2-fsa/sherpa-onnx/releases/download/$tag/$name.tar.bz2" "$name.tar.bz2"
 Write-Host "Extracting $name"
 if(Get-Command python.exe -ErrorAction SilentlyContinue | Where-Object { $_.Source -notmatch 'WindowsApps' }){
   python.exe -m tarfile -e "$name.tar.bz2" .
 }else{
   & "$env:SystemRoot\System32\tar.exe" -xf "$name.tar.bz2"
 }
 Check $name
 Remove-Item "$name.tar.bz2"
 if($name -ne $folder){Rename-Item $name $folder}
 New-Item -ItemType File -Path "$folder/.ready" -Force | Out-Null
}
Push-Location $PSScriptRoot
try{
 if($Stage -in @("All","Compile")){
 $locator="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
 if(!(Test-Path $locator)){throw 'Missing Visual Studio. Use the prebuilt Voice Windows ZIP from GitHub Actions and run CaiDat.cmd.'}
 $vs=& $locator -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
 if(!$vs){throw 'Use the prebuilt Voice Windows ZIP from GitHub Actions and run CaiDat.cmd, or install Desktop development with C++ from Visual Studio Installer to compile.'}
 & .\icon.ps1
 npx.cmd --yes --package=typescript@5.7.3 tsc ui/app.ts --target ES2020 --strict --outFile ui/app.js
 Check 'TypeScript'
 Download 'https://raw.githubusercontent.com/k2-fsa/sherpa-onnx/v1.13.5/sherpa-onnx/c-api/c-api.h' 'native/c-api.h'
 if((Get-FileHash native/c-api.h).Hash -ne 'bf9843c81b3d533bd7ca9f0f7db666b267bbade4ec41a8399c52156f2018327b'){throw 'Unexpected C API header'}
 $bat="@call `"$vs\Common7\Tools\VsDevCmd.bat`" -arch=$Arch -host_arch=x64 && cl.exe /std:c++17 /O2 /EHsc /utf-8 /MT /DNOMINMAX native\voice.cpp /Fe:voice-core.exe"
 Set-Content build.cmd $bat -Encoding Ascii
 & .\build.cmd
 Check 'MSVC'
 dotnet publish Voice.csproj -c Release -r "win-$Arch" --self-contained true -o $Destination
 Check '.NET'
 Copy-Item voice-core.exe $Destination
 }
 Set-Location $Destination
 if(!(Test-Path sherpa-onnx-c-api.dll)){throw 'Missing native sherpa runtime'}
 if($Stage -eq "Compile"){return}
 Model asr-models sherpa-onnx-zipformer-vi-30M-int8-2026-02-09 asr
 if($Lite){
   Model tts-models vits-piper-vi_VN-vais1000-medium piper
   Model tts-models vietnamese-tn vietnamese-tn
   Download 'https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/lexicon-vi.txt' lexicon-vi.txt
   Remove-Item piper/espeak-ng-data -Recurse -Force -ErrorAction SilentlyContinue
 }else{
   if($env:pythonLocation -and (Test-Path "$env:pythonLocation\python.exe")){
     & "$env:pythonLocation\python.exe" -m venv py
   }elseif(Get-Command py.exe -ErrorAction SilentlyContinue){
     py.exe -3.11-64 -m venv py
   }elseif(Test-Path "$env:LOCALAPPDATA\Programs\Python\Python311\python.exe"){
     & "$env:LOCALAPPDATA\Programs\Python\Python311\python.exe" -m venv py
   }else{throw 'Install Python 3.11 x64: winget install -e --id Python.Python.3.11'}
   Check 'Python 3.11 x64'
   .\py\Scripts\python.exe -m pip install "https://github.com/pnnbao97/VieNeu-TTS/archive/63aead5deb7b21c1301c6e4dcd6be1edf19a1bbb.zip"
   Check 'VieNeu SDK'
   .\py\Scripts\python.exe -X utf8 turbo.py prepare
   Check 'VieNeu ONNX'
 }
 if($Stage -eq "Models"){return}
 & "$PSScriptRoot\tests\smoke.ps1" -Root $Destination
 if(!$NoShortcut){
   $link=(New-Object -ComObject WScript.Shell).CreateShortcut("$([Environment]::GetFolderPath('Desktop'))\Giong Viet $Arch.lnk")
   $link.TargetPath="$Destination\Voice.exe"
   $link.WorkingDirectory=$Destination
   $link.Save()
 }
 Set-Content ".installed" "OK" -Encoding ASCII
 Write-Host "OK: $Destination\Voice.exe"
}finally{Pop-Location}
