@echo off
setlocal
cd /d "%~dp0..\.."

echo [ZORLU TEST] Test calistiriliyor...
call .\calistir.bat .\TestSenaryolari\ZorluTest\baslangic.json .\TestSenaryolari\ZorluTest\komutlar.jsonl > .\TestSenaryolari\ZorluTest\sonuclar_uretilen_raw.jsonl

powershell -NoProfile -Command "$c = Get-Content .\TestSenaryolari\ZorluTest\sonuclar_uretilen_raw.jsonl; [System.IO.File]::WriteAllLines('TestSenaryolari\ZorluTest\sonuclar_uretilen.jsonl', $c, [System.Text.UTF8Encoding]::new($false)); Remove-Item .\TestSenaryolari\ZorluTest\sonuclar_uretilen_raw.jsonl"

powershell -NoProfile -Command "$fark = Compare-Object (Get-Content .\TestSenaryolari\ZorluTest\sonuclar_uretilen.jsonl) (Get-Content .\TestSenaryolari\ZorluTest\sonuclar.jsonl); if ($null -eq $fark) { Write-Host '[BASARILI] 52 komutun tamami beklenen sonuclarla BIKESIK ve BIREBIR eslesti!' -ForegroundColor Green } else { Write-Host '[HATA] Farkliliklar bulundu:' -ForegroundColor Red; $fark | Format-Table -AutoSize; exit 1 }"

if exist .\TestSenaryolari\ZorluTest\sonuclar_uretilen.jsonl del .\TestSenaryolari\ZorluTest\sonuclar_uretilen.jsonl
endlocal
