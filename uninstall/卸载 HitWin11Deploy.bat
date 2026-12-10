@echo off
setlocal
title 卸载 HitWin11Deploy
color 0F

set "DIR=%~dp0"
set "EXE=%DIR%HitWin11Deploy.exe"
set "DLDIR=%DIR%HitWin11Deploy_下载"

echo ============================================
echo    卸载 HitWin11Deploy
echo ============================================
echo.
echo 要删除的内容：
echo    程序    %EXE%
echo    卸载器  %~f0
echo.
echo 提示：本程序是绿色版，平时直接放在桌面运行。
echo       如果 exe 不在桌面，请先把 exe 和本文件放到同一目录再执行。
echo.

if not exist "%EXE%" goto :no_exe

set /p OK=确认卸载？(Y/N):
if /i not "%OK%"=="Y" goto :cancel

echo.
echo 正在结束正在运行的 HitWin11Deploy...
taskkill /f /im HitWin11Deploy.exe >nul 2>&1
ping -n 2 127.0.0.1 >nul

echo 正在删除程序文件...
del /f /q "%EXE%" >nul 2>&1
if exist "%EXE%" goto :del_fail
echo    已删除：%EXE%

if not exist "%DLDIR%" goto :finish
echo.
set /p DL=是否一并删除下载目录「HitWin11Deploy_下载」？(Y/N):
if /i not "%DL%"=="Y" goto :keep_dl
rd /s /q "%DLDIR%" >nul 2>&1
echo    已删除下载目录。
goto :finish

:keep_dl
echo    保留下载目录。

:finish
echo.
echo 卸载完成。本卸载脚本会自行删除。
ping -n 2 127.0.0.1 >nul
echo 如果你还看到这个文件，手动删掉它即可。
(goto) 2>nul & del /f /q "%~f0"
exit /b

:no_exe
echo 没找到 HitWin11Deploy.exe。
echo 可能已经删过了，或者 exe 被放到了别的目录。
echo 把本文件和 HitWin11Deploy.exe 放在同一个文件夹里再运行。
echo.
pause
exit /b

:del_fail
echo    删除失败：文件正在被占用，或当前账户没有权限。
echo    请先关闭 HitWin11Deploy，或右键本文件选「以管理员身份运行」。
echo.
pause
exit /b

:cancel
echo 已取消，什么都没删。
ping -n 2 127.0.0.1 >nul
exit /b
