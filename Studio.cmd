@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "PYTHONUTF8=1"
if exist ".venv\Scripts\python.exe" (
  ".venv\Scripts\python.exe" studio.py
) else (
  where py.exe >nul 2>&1
  if errorlevel 1 (python studio.py) else (py -3 studio.py)
)
if errorlevel 1 (
  echo Use the Windows portable edition or install Python 3.11+ with Tk and requirements.txt.
  pause
)
popd
