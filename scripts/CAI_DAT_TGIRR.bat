@echo off
setlocal EnableExtensions
cd /d "%~dp0.."

set "PS=powershell.exe -NoProfile -ExecutionPolicy Bypass -File"
set "SCRIPTS=%~dp0"
set "LAST_CODE=0"

:: Go tat: CAI_DAT_TGIRR.bat acad ^| zwcad ^| gscad ^| doctor  (bo qua menu, van quay lai menu sau khi xong)
if /i "%~1"=="acad"   ( set "PLAT=AutoCAD"  & set "SCOPE=User" & goto do_install )
if /i "%~1"=="zwcad"  ( set "PLAT=ZWCAD"    & set "SCOPE=User" & goto do_install )
if /i "%~1"=="gscad"  ( set "PLAT=GstarCAD" & set "SCOPE=User" & goto do_install )
if /i "%~1"=="all"    ( set "PLAT=All"      & set "SCOPE=User" & goto do_install )
if /i "%~1"=="doctor" goto do_doctor

:: ---------------------------------------------------------------------------
:: Menu chinh: chay xong moi thao tac thi quay lai menu, khong phai mo lai file.
:: ---------------------------------------------------------------------------
:menu
cls
echo =============================================================
echo   TGIRR CAD - TRUNG TAM CAI DAT
echo =============================================================
call :status
echo.
echo   [1] Cai / cap nhat AutoCAD  (nguoi dung hien tai, khong can Admin)
echo   [2] Cai / cap nhat AutoCAD  (moi nguoi - can quyen Admin)
echo   [3] Cai / cap nhat ZWCAD
echo   [4] Cai / cap nhat GstarCAD
echo   [5] Cai / cap nhat ca 3 CAD
echo   -----------------------------------------------------------
echo   [6] Chi dong goi lai (khong cai)
echo   [7] Dong bo bundle sang ban da cai (khong build)
echo   [8] Go cai dat
echo   [9] Kiem tra moi truong (doctor)
echo   [0] Thoat
echo.
set "CHOICE="
set /p CHOICE="Chon (0-9): "
if not defined CHOICE goto menu
if /i "%CHOICE%"=="0" goto quit
if /i "%CHOICE%"=="Q" goto quit
if "%CHOICE%"=="1" ( set "PLAT=AutoCAD"  & set "SCOPE=User"    & goto do_install )
if "%CHOICE%"=="2" ( set "PLAT=AutoCAD"  & set "SCOPE=Machine" & goto do_install )
if "%CHOICE%"=="3" ( set "PLAT=ZWCAD"    & set "SCOPE=User"    & goto do_install )
if "%CHOICE%"=="4" ( set "PLAT=GstarCAD" & set "SCOPE=User"    & goto do_install )
if "%CHOICE%"=="5" ( set "PLAT=All"      & set "SCOPE=User"    & goto do_install )
if "%CHOICE%"=="6" goto do_package
if "%CHOICE%"=="7" goto do_sync
if "%CHOICE%"=="8" goto uninstall_menu
if "%CHOICE%"=="9" goto do_doctor
echo.
echo [!] Lua chon khong hop le.
goto menu

:: ---------------------------------------------------------------------------
:: Trang thai cai dat (chi de nhin, khong anh huong thao tac)
:: ---------------------------------------------------------------------------
:status
set "ACAD_USER=%APPDATA%\Autodesk\ApplicationPlugins\TGIRR_CAD_LISP.bundle"
set "ACAD_MACHINE=%ProgramData%\Autodesk\ApplicationPlugins\TGIRR_CAD_LISP.bundle"
echo Trang thai:
call :state "%ACAD_USER%"    "AutoCAD (nguoi dung)"
call :state "%ACAD_MACHINE%" "AutoCAD (moi nguoi) "
call :vendor_state "ZWSOFT"    "TGIRRLoaderZ.lsp" "ZWCAD               "
call :vendor_state "Gstarsoft" "TGIRRLoaderG.lsp" "GstarCAD            "
if exist "%ACAD_USER%" if exist "%ACAD_MACHINE%" echo   [!] Dang cai o CA HAI noi - co the bi nap 2 lan. Dung [8] de go bot 1 noi.
exit /b 0

:state
set "ST=chua cai"
if exist "%~1" set "ST=DA CAI"
echo   %~2 : %ST%
exit /b 0

:: ---------------------------------------------------------------------------
:: Sau moi thao tac: bao ket qua roi quay lai menu
:: ---------------------------------------------------------------------------
:after
set "LAST_CODE=%ERRORLEVEL%"
echo.
if "%LAST_CODE%"=="2" (
    echo [!] CAD dang mo: hay dong CAD roi chon lai thao tac vua roi.
) else if "%LAST_CODE%"=="3" (
    echo [!] Khong tim thay thu muc Support cua ZWCAD / GstarCAD.
    echo     Chi can cai lai, khong can build lai:
    echo       scripts\install-bundle.ps1 -Platform ZWCAD -SkipBuild -SupportDir "C:\...\Support"
    echo     ^(hoac -Platform GstarCAD; thu muc Support thuong nam trong
    echo      %%APPDATA%%\ZWSOFT\ZWCAD...\Support va %%APPDATA%%\Gstarsoft\GstarCAD...\Support^)
) else if "%LAST_CODE%"=="4" (
    echo [!] Build that bai ^(xem thong bao loi mau do ben tren^).
) else if not "%LAST_CODE%"=="0" (
    echo [!] That bai. Ma loi: %LAST_CODE%
) else (
    echo [OK] Xong.
)
echo.
echo.
set "WAIT="
set /p WAIT=Nhan Enter de quay lai menu...
goto menu

:: ---------------------------------------------------------------------------
:: 1-5) Cai / cap nhat
:: ---------------------------------------------------------------------------
:do_install
cls
echo =============================================================
echo   CAI DAT: %PLAT%  (Scope: %SCOPE%)
echo =============================================================
echo.
echo (Dong %PLAT% truoc khi cai de DLL khong bi khoa.)
echo.
if /i "%SCOPE%"=="Machine" (
    %PS% "%SCRIPTS%install-bundle.ps1" -Platform %PLAT% -Scope Machine
) else (
    %PS% "%SCRIPTS%install-bundle.ps1" -Platform %PLAT% -Scope User
)
goto after

:: ---------------------------------------------------------------------------
:: 6) Dong goi lai toan bo, khong cai
:: ---------------------------------------------------------------------------
:do_package
cls
echo =============================================================
echo   DONG GOI LAI (AutoCAD + ZWCAD + GstarCAD)
echo =============================================================
echo.
%PS% "%SCRIPTS%package.ps1" -Target All -AllowRunningCad
goto after

:: ---------------------------------------------------------------------------
:: 7) Dong bo bundle da build sang ban dang cai (khong build lai)
:: ---------------------------------------------------------------------------
:do_sync
cls
echo =============================================================
echo   DONG BO BUNDLE SANG BAN DA CAI
echo =============================================================
echo.
%PS% "%SCRIPTS%sync-bundle.ps1" -Scope Auto
goto after

:: ---------------------------------------------------------------------------
:: 8) Go cai dat (chon nen tang)
:: ---------------------------------------------------------------------------
:uninstall_menu
cls
echo =============================================================
echo   GO CAI DAT
echo =============================================================
echo.
echo   [1] Go AutoCAD
echo   [2] Go ZWCAD
echo   [3] Go GstarCAD
echo   [4] Go ca 3
echo   [0] Quay lai menu
echo.
set "UNINST="
set /p UNINST="Chon (0-4): "
if not defined UNINST goto uninstall_menu
if /i "%UNINST%"=="0" goto menu
if /i "%UNINST%"=="Q" goto menu
if "%UNINST%"=="1" ( set "PLAT=AutoCAD"  & goto do_uninstall )
if "%UNINST%"=="2" ( set "PLAT=ZWCAD"    & goto do_uninstall )
if "%UNINST%"=="3" ( set "PLAT=GstarCAD" & goto do_uninstall )
if "%UNINST%"=="4" ( set "PLAT=All"      & goto do_uninstall )
echo.
echo [!] Lua chon khong hop le.
goto uninstall_menu

:do_uninstall
cls
echo =============================================================
echo   GO CAI DAT: %PLAT%
echo =============================================================
echo.
%PS% "%SCRIPTS%install-bundle.ps1" -Platform %PLAT% -Uninstall
goto after

:: ---------------------------------------------------------------------------
:: 9) Kiem tra moi truong
:: ---------------------------------------------------------------------------
:do_doctor
cls
echo =============================================================
echo   KIEM TRA MOI TRUONG
echo =============================================================
echo.
%PS% "%SCRIPTS%doctor.ps1"
goto after

:: ---------------------------------------------------------------------------
:quit
echo.
echo Thoat TGIRR CAD - Trung tam cai dat.
exit /b 0

:: ---------------------------------------------------------------------------
:: Trang thai ZWCAD / GstarCAD: tim file nhan dang trong cac thu muc Support
:: %1 = thu muc hang trong APPDATA, %2 = file nhan dang, %3 = ten hien thi
:: ---------------------------------------------------------------------------
:vendor_state
set "FOUND="
for /d %%D in ("%APPDATA%\%~1\*") do if exist "%%D\Support\%~2" set "FOUND=%%D\Support"
set "ST=chua cai"
if defined FOUND set "ST=DA CAI"
echo   %~3 : %ST%
exit /b 0
