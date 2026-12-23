@echo off
cd ../../

REM Skips texture preloading for faster startup. Textures load lazily instead, so expect hitches and more draw batches.
call dotnet run --project Content.Client --no-build -- --cvar res.rsipreloadingenabled=false --cvar res.texturepreloadingenabled=false --cvar res.spritepreloadingenabled=false %*

pause
