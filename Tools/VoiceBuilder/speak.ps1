# ASCII only: Windows PowerShell 5.1 reads scripts without a BOM as ANSI. Text comes from alarms.json (UTF-8).
param([string]$Table, [string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$j = [IO.File]::ReadAllText($Table, [Text.Encoding]::UTF8) | ConvertFrom-Json
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$s.SelectVoice($j.Voice.Name); $s.Rate = $j.Voice.Rate; $s.Volume = 100
$f = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(44100, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
foreach ($p in $j.Calls.PSObject.Properties) {
  if (-not $p.Value.Say) { continue }
  $n = ($p.Value.Say.ToLowerInvariant() -replace '[^a-z]+', '_').Trim('_') + '.wav'; if (Test-Path (Join-Path $Out $n)) { continue }  # one file per word
  $s.SetOutputToWaveFile((Join-Path $Out $n), $f); $s.Speak($p.Value.Say); $s.SetOutputToNull()
}
$s.Dispose()
