// Loads the game, and says so when that fails. Unity fills in the names in braces.
// Unity cancels touches on the game, so the browser does not close Settings, the projects or the account on a tap outside them.
document.getElementById('game').addEventListener('pointerup', () => {
  for (const panel of document.querySelectorAll('.settings, .menu, .account-panel')) panel.hidePopover?.();
});

const status = document.getElementById('status');
const fail = (message) => { document.querySelector('header').hidden = false; status.hidden = false; status.style.display = 'grid'; status.textContent = 'Something went wrong:\n' + message; };
// The browser hides what went wrong in a script from another site. The only one is the hosted bar, which the game can do without.
const isHostedBar = (e) => e.message.startsWith('Script error') && !e.filename && !e.error;
window.addEventListener('error', (e) => isHostedBar(e) || fail(e.message));
if (typeof createUnityInstance === 'undefined') fail('the loader did not load');
else createUnityInstance(document.getElementById('game'), {
  dataUrl: 'Build/{{{ DATA_FILENAME }}}',
  frameworkUrl: 'Build/{{{ FRAMEWORK_FILENAME }}}',
  codeUrl: 'Build/{{{ CODE_FILENAME }}}',
  streamingAssetsUrl: 'StreamingAssets',
  companyName: 'Swarm503',
  productName: 'Swarm 503',
  productVersion: '{{{ PRODUCT_VERSION }}}',
  devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2),
  autoSyncPersistentDataPath: true,
}, (p) => { status.textContent = 'Loading ' + Math.round(p * 100) + '%'; })
  .then(() => {
    status.style.display = 'none';
    // The first round has begun. From here on before-game.js follows the bar.
    if (document.querySelector('header').hidden) document.documentElement.setAttribute('data-bar-hold', '');
  })
  .catch((e) => fail(String(e)));
