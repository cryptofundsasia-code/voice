param([string]$Root)
$ErrorActionPreference='Stop'
Push-Location $Root
try{
 Copy-Item asr/test_wavs/0.wav test.wav
 & .\voice-core.exe stt test.wav result.txt
 if($LASTEXITCODE -or !(Get-Content result.txt -Raw)){throw 'STT failed'}
 $p=Start-Process .\Voice.exe -ArgumentList '--test' -Wait -PassThru
 if($p.ExitCode){throw 'Archive roundtrip/tampering failed'}
 if(Test-Path voices.json){
   $voice=(Get-Content voices.json -Raw -Encoding UTF8|ConvertFrom-Json)[0]
   .\py\Scripts\python.exe -X utf8 turbo.py speak result.txt output.wav "$voice"
 }else{
   & .\voice-core.exe tts result.txt output.wav
 }
 if($LASTEXITCODE -or (Get-Item output.wav).Length -le 44){throw 'TTS failed'}
 & .\voice-core.exe stt output.wav reread.txt
 if($LASTEXITCODE -or !(Get-Content reread.txt -Raw)){throw 'TTS to STT failed'}
 Remove-Item result.txt,test.wav,test.giong,output.wav,reread.txt
}finally{Pop-Location}
