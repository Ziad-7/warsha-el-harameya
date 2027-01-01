@echo off
setlocal
cd /d "%~dp0.."
if not exist "Assets\FilmLink.cs" goto :badroot
if /i "%~1"=="friend" goto :friend
if /i "%~1"=="owner" goto :owner
echo Usage: Tools\Setup.cmd friend   or   Tools\Setup.cmd owner
exit /b 1
:friend
call :prepare 03-District team/district || exit /b 1
call :prepare 04-Action team/action || exit /b 1
goto :done
:owner
call :prepare 01-Director team/director || exit /b 1
call :prepare 02-Cast team/cast || exit /b 1
goto :done
:prepare
if not exist "..\%~1" goto :new
if not exist "..\%~1\.git" goto :collision
set "currentBranch="
set "parentRepo="
set "siblingRepo="
for /f "delims=" %%A in ('git -C "..\%~1" branch --show-current') do set "currentBranch=%%A"
for /f "delims=" %%A in ('git rev-parse --path-format^=absolute --git-common-dir') do set "parentRepo=%%A"
for /f "delims=" %%A in ('git -C "..\%~1" rev-parse --path-format^=absolute --git-common-dir') do set "siblingRepo=%%A"
if not "%currentBranch%"=="%~2" goto :collision
if not defined parentRepo goto :collision
if /i not "%parentRepo%"=="%siblingRepo%" goto :collision
echo Already set up: %~1. Existing work preserved.
exit /b 0
:new
git show-ref --verify --quiet refs/heads/%~2
if not errorlevel 1 (
 git worktree add "..\%~1" %~2 || exit /b 1
 exit /b 0
)
git show-ref --verify --quiet refs/remotes/origin/%~2
if not errorlevel 1 (
 git worktree add --track -b %~2 "..\%~1" origin/%~2 || exit /b 1
 exit /b 0
)
git worktree add -b %~2 "..\%~1" main || exit /b 1
exit /b 0
:collision
echo STOP: ..\%~1 exists but was not recognized as the expected worktree. Nothing overwritten.
exit /b 1
:badroot
echo Run this from the clean Warsha El Harameya repository.
exit /b 1
:done
git worktree list
echo Open one sibling folder per agent. Keep this main checkout for updates.
exit /b 0
