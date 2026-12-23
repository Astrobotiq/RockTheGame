@echo off
title Kafa Studyosu
node "%~dp0tools\kafa-studyosu\server.js" --open
if errorlevel 1 pause
