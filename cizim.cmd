@echo off
title Cizim tahtasi
node "%~dp0tools\cizim-tahtasi\server.js" --open
if errorlevel 1 pause
