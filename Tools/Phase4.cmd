@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "role="
for %%R in (director action district online cast) do if /i "%~1"=="%%R" set "role=%%R"
if not defined role (
  echo Usage: Tools\Phase4.cmd director ^| action ^| district ^| online ^| cast
  exit /b 2
)
cd /d "%~dp0.." || exit /b 1
set "branch=phase4/%role%"
set "folder=..\Phase4-%role%"
set "base="
for /f %%B in ('git log --diff-filter^=A -1 --format^=%%H HEAD -- Briefs/Phase4/00-Contract.md') do set "base=%%B"
if not defined base exit /b 1
if exist "%folder%" goto check
git show-ref --verify --quiet "refs/heads/%branch%"
if errorlevel 1 (
  git worktree add -b "%branch%" "%folder%" "%base%" || exit /b 1
) else (
  git worktree add "%folder%" "%branch%" || exit /b 1
)
:check
set "actual="
for /f "delims=" %%B in ('git -C "%folder%" branch --show-current') do set "actual=%%B"
if not "%actual%"=="%branch%" (
  echo Directory already exists on another branch. No files changed.
  exit /b 1
)
git -C "%folder%" merge-base --is-ancestor "%base%" HEAD || exit /b 1
for %%D in ("%folder%") do echo Work in %%~fD
git -C "%folder%" status -sb
