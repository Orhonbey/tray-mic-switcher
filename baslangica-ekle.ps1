# Mikrofon Seçici'yi Windows açılışında başlatır (Başlangıç klasörüne kısayol koyar).
$exe = Join-Path $PSScriptRoot 'MikrofonSecici.exe'
$lnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'Mikrofon Secici.lnk'
$s = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$s.TargetPath = $exe
$s.WorkingDirectory = $PSScriptRoot
$s.Description = 'Mikrofon Secici'
$s.Save()
if (Test-Path $lnk) { "TAMAM: $lnk" } else { "HATA: kisayol olusturulamadi" }
