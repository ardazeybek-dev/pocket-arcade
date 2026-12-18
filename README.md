# Pocket Arcade

Three small casual games built with Unity 6, playable in the browser (WebGL) and on mobile.

**Play: https://ardazeybek-dev.github.io/pocket-arcade/**

![Menu, Tower Drop, Sky Hop, Ball Sort and the end-of-round board](media/screens.png)

| Game | Genre | What's inside |
|---|---|---|
| **Tower Drop** | Timing / stacking | 3D lit wooden crates, overhang slicing with real physics debris, perfect-drop combo that widens the block |
| **Sky Hop** | Endless jumper | Moving, crumbling and spring platforms, parallax hills, day → dusk → night sky, animated bunny |
| **Ball Sort** | Puzzle | Seeded level generator with a built-in solver (every level is solvable), undo, level progress |

The menu is a single scene: tap a game's diorama to play it.

## Art

Sprites by [Kenney](https://kenney.nl) (Jumper Pack, Background Elements, Physics Assets, UI Pack),
released under CC0, see `KENNEY-LICENSE.txt`. Font: Lilita One (SIL Open Font License).
Only particles and soft shadows are drawn in code.

## Run

Requirements: Unity **6000.3.x** with *Web Build Support*.

```bash
# build the WebGL player into Builds/WebGL
Unity -batchmode -quit -projectPath . -executeMethod Builder.BuildWebGL -logFile build.log

# serve it locally
cd Builds/WebGL && python -m http.server 8080
```

Open `http://localhost:8080`. URL options:

- `?game=tower` / `?game=hop` / `?game=sort` opens a game directly
- `&demo=1` lets a bot play (used for recording gameplay videos)

A Windows build is available through `Builder.BuildWindows`.

The live version is served by GitHub Pages from the `gh-pages` branch: clone that branch,
copy the contents of `Builds/WebGL` over it, keep the empty `.nojekyll` file, then commit and push.

## Project layout

```
Assets/
  Editor/Builder.cs          scene setup + command-line builds
  Editor/ArtImporter.cs      imports everything in Resources/Art as crisp, uncompressed sprites
  Resources/Art/             Kenney sprites (only the ones the games use)
  Scripts/GameHost.cs        entry point, camera, menu/game switching, URL options
  Scripts/MenuScreen.cs      menu scene
  Scripts/Menu/MenuProps.cs  animated mini dioramas of each game used by the menu
  Scripts/Common/            sprite loading (Art), effect sprites (Gfx), UI helpers (Ui), particles + tweens (Fx)
  Scripts/Games/             TowerGame, HopGame, SortGame
  WebGLTemplates/Arcade/     portrait 9:16 HTML template with loading bar
```

## Controls

- **Tower Drop**: tap / click / space to drop the block
- **Sky Hop**: hold and drag to steer, or arrow keys
- **Ball Sort**: tap a tube to pick up the top ball, tap another tube to drop it
