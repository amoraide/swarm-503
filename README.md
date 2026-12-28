# Swarm 503

Play it at https://game.amoraide.dev/

A survivors-style arcade game for phone and desktop browsers. You are a server, and the bugs are coming. Made with Unity 6.7.

It needs Safari 16.4 or a recent version of another browser.

Drag anywhere to move, or use the arrow keys or WASD. Weapons fire on their own. Tap a card, or press its number (1 to 3), to take a power-up. Every 10 seconds, or sooner with enough kills, pick one of three random power-ups: a weapon, attack speed, move speed, more health or armour. Rarely, when you are hurt, one of them heals you completely. Each pick also heals a little and makes every weapon 10% stronger.

Upgrades never run out. After level 5 a weapon evolves, and you choose its form for the rest of the round:

| Weapon | Forms |
|---|---|
| Sword | Greatsword (strong), polearm (long and slow) or dagger (short and fast). Starts again with one blade |
| Fireball | Meteor (explodes) or scatterfire (many small shots) |
| Blast | Nova (wide) or pulse (often) |
| Lightning | Chain lightning (many bugs) or thunderbolt (the toughest bugs). Strikes with several bolts at once |
| Drones | Swarmlings (many) or gunships (heavy) |

Evolved weapons glow at level 10 and burn at level 14. After that, only their damage keeps growing.

Tap the button in the top right corner, or press P, to pause and see your numbers and those of every bug met so far. Tap anywhere to continue. When a round is over, tap, or press Space or Enter, to play again.

The game is visual, and playing it needs sight. A screen reader is told its name, the power-ups on offer with their keys, and the result of a round.

You can play without an account and without a connection. If you sign in, finished rounds are saved, and you choose whether to be on the [leaderboard](https://amoraide.dev/swarm-503-leaderboards.html). You can change that under your name in the bar. A round you leave is not saved. The game always shows whether rounds are being saved.

While the game is paused or over, a bar at the top leads to my other pages, and asks first if you would lose a round. Its More button opens the footer of my other pages. Its Settings button changes the theme, colour, text size, contrast and motion. The game follows your device until you choose.

The bugs get more numerous, faster, tougher and stronger until you die. Later ones teleport, launch drones, fire lasers, wear armour, explode, drop mines, soak up hits as slow brutes or shoot from far away. Bosses come in rounds: one, then two, then three at most, each round 45 seconds after the last boss died. A hollow triangle at the edge of the screen points to where a boss will arrive, three seconds ahead, and never in front of the way you are moving when it appears. A filled one points to a boss out of view. The score is how long you last.

## Commands

You need the Unity version in `ProjectSettings/ProjectVersion.txt`, with Web Build Support. Close the Unity editor first.

| Command | What it does |
|---|---|
| `scripts/lint.sh` | Checks formatting and runs the .NET analyzers. `--fix` corrects formatting |
| `scripts/unity.sh test` | Runs the tests |
| `node --test tests/web/*.test.mjs` | Tests the web page around the game. Needs Node |
| `scripts/unity.sh preview` | Renders every theme and colour to `Build/preview-*.png` |
| `scripts/unity.sh forms` | Renders weapon forms, tiers and special bugs to `Build/forms-*.png` |
| `scripts/unity.sh fast` | Builds quickly to `Build/fast` |
| `scripts/unity.sh release` | Builds the smallest download to `Build/release` |
| `scripts/unity.sh scene` | Recreates the scene from code |
| `scripts/set-addresses.sh example.com` | Moves the page to another domain: sign-in, the game service and the menu |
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
| `tests/web` | Tests of the web page |
| `Assets/WebGLTemplates/Swarm` | The web page around the game, with the bar and the Settings panel |
| `Assets/Plugins/WebGL` | How the game reads the settings and shows the bar |
| `Lint` | A project used only to run the analyzers |

In the web page, `before-game.js` and `start-game.js` load the game, `shared-bar.js` updates the links in the bar and footer, and `account.js` does signing in, saving rounds and the leaderboard question.

## Design notes

- Rounds are saved by a separate service, and accounts belong to my sign-in service. The game never waits for either, so it plays the same when they are down.
- A round belongs to whoever was signed in when it started. If someone else is signed in when it ends, it is not saved. If nobody was signed in, it goes to whoever signs in before the end.
- Scores come from a browser, so they can be faked. The service refuses impossible ones, and nothing of value depends on them.
- `DesignSystem.cs`, `design-system.css` and `theme.js` are copies from my design system project. Change them there.
- `nav.html` and `footer.html` are the shared bar and footer, copied from my design system project. `index.html` repeats them, and a test compares them.
- The bar is hidden during play. Once the page has loaded, `shared-bar.js` asks for `https://amoraide.dev/shared/bar.js`, which brings the links in the bar and footer up to date without a new version of the game. It waits while someone plays, and without it the page keeps its own copies.
- Settings is part of the web page, not drawn by the game, so it works like on my websites and adds almost nothing to the download.
- Bug colours belong to the game. They must stay clear of every colour the player can choose, and `LookTests` checks that.
- Less motion removes flashes and the growing blast wave, and fades the moving grid. It never changes the rules.
- The swarm is held in arrays and drawn as one mesh, not as one object per bug, because a browser gives the game a single thread.
- It uses the built-in renderer and no UI or input packages, to keep the download small. The built-in renderer is deprecated but supported throughout Unity 6.7.
- Unity's own compression is off, because GitHub Pages cannot send the headers it needs.
- The best time is saved in the browser. Clearing site data removes it.
- Only damage and health grow without a limit. Reach, speed, push and the number of shots stop, or some builds could never lose. The size of explosions and mines never changes, so a safe distance stays safe.
- Difficulty and balance numbers are constants at the top of `World.cs`, `WeaponForms.cs`, `Upgrades.cs`, `EnemyPowers.cs`, `EnemyHazards.cs` and `Enemies.cs`. `BalanceTests` plays whole rounds with bots and prints how long they last.
