#!/usr/bin/env sh

# make sure to start from script dir
if [ "$(dirname $0)" != "." ]; then
    cd "$(dirname $0)"
fi

cd ../../

# Skips texture preloading for faster startup. Textures load lazily instead, so expect hitches and more draw batches.
dotnet run --project Content.Client --no-build -- --cvar res.rsipreloadingenabled=false --cvar res.texturepreloadingenabled=false --cvar res.spritepreloadingenabled=false "$@"
