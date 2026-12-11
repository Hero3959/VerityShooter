@echo off
chcp 65001 >nul
title Verity Shooter - installation
color 0E

echo.
echo  ============================================
echo    VERITY SHOOTER - Installation v1.0.0
echo  ============================================
echo.

:: Request administrator rights (restart with elevated token if needed)
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo  [!] Administrator rights required. Restarting...
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

set "SRC=%~dp0VerityShooter_InstallData"
set "DEST=%ProgramFiles%\Verity Shooter"

if not exist "%SRC%\VerityShooter.exe" (
    echo  [!] Game files not found: %SRC%
    pause
    exit /b 1
)

echo  [*] Installing to: %DEST%
if exist "%DEST%" rmdir /S /Q "%DEST%" 2>nul
mkdir "%DEST%" 2>nul

echo  [*] Copying game files...
xcopy /E /I /Y /Q "%SRC%\*" "%DEST%\" >nul

:: Copy icon into the game folder so shortcuts always find it
copy /Y "%~dp0VerityShooter.ico" "%DEST%\VerityShooter.ico" >nul

echo  [*] Creating desktop and Start Menu shortcuts...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference='Stop'; ^
   $ws = New-Object -ComObject WScript.Shell; ^
   $desktop = [Environment]::GetFolderPath('Desktop'); ^
   $startMenu = [Environment]::GetFolderPath('StartMenu'); ^
   $ico = '%DEST%\VerityShooter.ico'; ^
   $exe = '%DEST%\VerityShooter.exe'; ^
   $targets = @((Join-Path $desktop 'Verity Shooter.lnk'), ^
                (Join-Path $startMenu 'Programs\Verity Shooter.lnk'), ^
                'C:\Users\Public\Desktop\Verity Shooter.lnk'); ^
   foreach ($t in $targets) { ^
     try { ^
       $sc = $ws.CreateShortcut($t); ^
       $sc.TargetPath = $exe; ^
       $sc.WorkingDirectory = '%DEST%'; ^
       $sc.IconLocation = $ico + ',0'; ^
       $sc.Description = 'Verity Shooter - FPS game'; ^
       $sc.Save(); ^
       Write-Host ('  Shortcut: ' + $t); ^
     } catch { Write-Host ('  Skip: ' + $t + ' - ' + $_.Exception.Message) } ^
   }"

echo  [*] Registering in Programs and Features...
reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /v DisplayName /t REG_SZ /d "Verity Shooter 1.0.0" /f >nul
reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /v DisplayVersion /t REG_SZ /d "1.0.0" /f >nul
reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /v Publisher /t REG_SZ /d "Verity Fan Remake" /f >nul
reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /v InstallLocation /t REG_SZ /d "%DEST%" /f >nul
reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /v UninstallString /t REG_SZ /d "\"%DEST%\Uninstall.bat\"" /f >nul
reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /v DisplayIcon /t REG_SZ /d "%DEST%\VerityShooter.ico" /f >nul

echo  [*] Creating uninstaller...
(
echo @echo off
echo chcp 65001 ^>nul
echo title Verity Shooter - Uninstall
echo net session ^>nul 2^>^&1
echo if %%errorlevel%% neq 0 ^(
echo     powershell -NoProfile -Command "Start-Process -FilePath '%%~f0' -Verb RunAs"
echo     exit /b
echo ^)
echo echo Uninstalling Verity Shooter...
echo taskkill /F /IM VerityShooter.exe ^>nul 2^>^&1
echo rmdir /S /Q "%DEST%" 2^>nul
echo del /F /Q "%%USERPROFILE%%\Desktop\Verity Shooter.lnk" 2^>nul
echo del /F /Q "C:\Users\Public\Desktop\Verity Shooter.lnk" 2^>nul
echo del /F /Q "%%APPDATA%%\Microsoft\Windows\Start Menu\Programs\Verity Shooter.lnk" 2^>nul
echo reg delete "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VerityShooter" /f ^>nul
echo echo Done. Game removed.
echo pause
) > "%DEST%\Uninstall.bat"

echo.
echo  ============================================
echo    INSTALLATION COMPLETE!
echo    Shortcut created on Desktop and Start Menu
echo  ============================================
echo.
pause
exit /b 0
