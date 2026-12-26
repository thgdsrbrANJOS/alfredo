@echo off
chcp 65001 >nul
title Alfredo
cd /d "%~dp0"

echo.
echo   ALFREDO
echo   -------
echo.

where node >nul 2>&1
if errorlevel 1 (
  echo   Node.js nao encontrado.
  echo   Instale com:  winget install OpenJS.NodeJS.LTS
  echo   Depois feche e abra esta janela de novo.
  echo.
  pause
  exit /b 1
)

if not exist "node_modules" (
  echo   Primeira vez: instalando as dependencias...
  echo.
  call npm install
  if errorlevel 1 (
    echo.
    echo   A instalacao falhou. Veja o erro acima.
    pause
    exit /b 1
  )
)

findstr /b /c:"TOKEN=." .env >nul 2>&1
if errorlevel 1 (
  rem  "auto" = iniciado junto com o Windows, minimizado. Sem token nao ha o que
  rem  fazer, e um setup invisivel so confundiria. Sai quieto.
  if /i "%~1"=="auto" exit /b 0

  echo   Ainda nao tenho o token. Vamos configurar.
  echo.
  call npm run --silent setup
  if errorlevel 1 (
    pause
    exit /b 1
  )
  echo.
  echo   Convide o Alfredo pelo link acima e volte aqui.
  echo.
  pause
)

echo   Ligando o Alfredo. Feche esta janela para desliga-lo.
echo.
call npm start

echo.
echo   O Alfredo parou.
pause
