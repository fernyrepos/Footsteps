@echo off
setlocal

where ffmpeg >nul 2>nul
if errorlevel 1 (
    echo FFmpeg not found. Install ffmpeg and make sure it's in PATH.
    pause
    exit /b 1
)

set "LIST=%TEMP%\ogg_44k_list.txt"

dir /s /b "*.ogg" > "%LIST%"

for /f "usebackq delims=" %%F in ("%LIST%") do (
    echo Converting: %%F

    ffmpeg -y -i "%%F" -ar 44100 -c:a libvorbis -q:a 5 "%%~dpnF.__tmp44k__.ogg"

    if exist "%%~dpnF.__tmp44k__.ogg" (
        move /y "%%~dpnF.__tmp44k__.ogg" "%%F" >nul
    )
)

del "%LIST%"

echo.
echo Done. Originals overwritten.
pause