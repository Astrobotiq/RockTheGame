@echo off
title Gorev panosu
node "%~dp0tools\taskboard\server.js" --open
if errorlevel 1 pause
