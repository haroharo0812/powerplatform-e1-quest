@echo off
rem 工房クエスト Power Platform E1 編 を起動する。dist が無ければ発行してから起動する。
chcp 65001 >nul
pushd "%~dp0"
if not exist "dist\PpQuest.exe" (
  echo dist が無いので発行します...
  dotnet publish src\PpQuest.App -c Release -o dist -nologo -v:q || pause
)
start "" "dist\PpQuest.exe"
popd
