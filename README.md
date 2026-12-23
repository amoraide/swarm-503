# Swarm 503

Play it at https://amoraide.github.io/swarm-503/

A survivors-style arcade game for phone and desktop browsers. You are a server, and the bugs are coming. Made with Unity 6.7.

It needs Safari 16.4 or a recent version of another browser.

Drag anywhere to move, or use the arrow keys or WASD. Weapons fire on their own. Every 10 seconds, or sooner with enough kills, pick one of three random power-ups: fireball, sword, blast, lightning, drones, attack speed or move speed. Each pick also makes every weapon 5% stronger.

Tap the button in the top right corner, or press P, to pause and see your numbers and those of every bug met so far. Tap anywhere to continue.

While the game is paused or over, a bar at the top leads to my other pages, and asks first if you would lose a round. Its Settings button changes the theme, colour, text size, contrast and motion. The game follows your device until you choose, and shares your choices with my other sites.

The bugs get more numerous, faster, tougher and stronger until you die. Later ones teleport, launch drones, fire lasers or wear armour, and bosses come in rounds: one, then two, then three, each round a minute after the last boss died. The score is how long you last.

## Commands

You need the Unity version in `ProjectSettings/ProjectVersion.txt`, with Web Build Support. Close the Unity editor first.

| Command | What it does |
|---|---|
| `scripts/lint.sh` | Checks formatting and runs the .NET analyzers. `--fix` corrects formatting |
| `scripts/unity.sh test` | Runs the tests |
| `scripts/unity.sh preview` | Renders every theme and colour to `Build/preview-*.png` |
| `scripts/unity.sh fast` | Builds quickly to `Build/fast` |
| `scripts/unity.sh release` | Builds the smallest download to `Build/release` |
| `scripts/unity.sh scene` | Recreates the scene from code |
| `scripts/publish.sh v0.1.0` | Tests, builds and puts the pushed commit online as a release |
| `scripts/serve.sh release` | Serves a build to phones on the same network |

Add `?stress=500` to the address for 500 bugs at once, every weapon and no damage, to check the frame rate.

## Layout

| Folder | Contents |
|---|---|
| `Assets/Scripts/Simulation` | The rules, with no Unity code, so they are quick to test |
| `Assets/Scripts/Game` | Input, drawing and text |
| `Assets/Editor` | Build, scene and preview commands |
| `Assets/Tests/EditMode` | Tests of the rules |
| `Assets/WebGLTemplates/Swarm` | The web page around the game, with the bar and the Settings panel |
| `Assets/Plugins/WebGL` | How the game reads the settings and shows the bar |
| `Lint` | A project used only to run the analyzers |

## Design notes

- `DesignSystem.cs`, `design-system.css` and `theme.js` are copies from my design system project. Change them there.
- The bar is the same as on my other sites, so a change to its links belongs there too. It is hidden during play.
- Settings is part of the web page, not drawn by the game, so it works like on my websites and adds almost nothing to the download.
- Bug colours belong to the game. They must stay clear of every colour the player can choose, and `LookTests` checks that.
- Less motion removes flashes and the growing blast wave, and fades the moving grid. It never changes the rules.
- The swarm is held in arrays and drawn as one mesh, not as one object per bug, because a browser gives the game a single thread.
- It uses the built-in renderer and no UI or input packages, to keep the download small. The built-in renderer is deprecated but supported throughout Unity 6.7.
- Unity's own compression is off, because GitHub Pages cannot send the headers it needs.
- The best time is saved in the browser. Clearing site data removes it.
- Difficulty and balance numbers are constants at the top of `World.cs`, `Arsenal.cs`, `EnemyPowers.cs` and `Enemies.cs`. `BalanceTests` plays whole rounds with bots and prints how long they last.
