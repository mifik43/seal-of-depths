@echo off
setlocal
set "GAME=%~dp0SealOfDepths.exe"
if not exist "%GAME%" (
  echo Export or copy SealOfDepths.exe beside this script.
  exit /b 1
)
"%GAME%" --rendering-method forward_plus --rendering-driver vulkan
exit /b %errorlevel%
