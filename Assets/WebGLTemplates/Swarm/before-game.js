// Runs before the game loads: what the game must find, or must not see.
// Unity 6000.7 crashes on touch in browsers with JSPI (pausable WebAssembly): it runs a frame
// inside the touch event, where pausing is not allowed. Only WebGPU needs JSPI and this game
// uses WebGL, so hide it, and Unity uses its own fallback. This must run before the loader.
if (typeof WebAssembly === 'object') {
  WebAssembly.promising = undefined;
  WebAssembly.Suspending = undefined;
}

// Unity cancels every key it sees, so Tab, Enter and Space would never reach the bar.
// This runs before Unity's own listeners and keeps those keys for the page. While a panel is
// open it keeps every press, but lets releases through, so the player never gets stuck moving.
// Enter and Space on any control of the page (a link, button or field) are kept too, so they
// do not restart the game after a round ends. Only a press with nothing focused reaches the game.
const pageControl = 'a, button, input, select, textarea, summary, [contenteditable], [role=button], [role=link]';
const keepForPage = (event) => {
  const isOpen = document.querySelector('dialog[open]') || ('popover' in HTMLElement.prototype && document.querySelector('header :popover-open'));
  const target = event.target;
  const onControl = Boolean(target && typeof target.closest === 'function' && target.closest(pageControl));
  const onButton = ['Enter', ' '].includes(event.key) && (onControl || document.querySelector('header').contains(event.target));
  if (event.key === 'Tab' || onButton || (isOpen && event.type !== 'keyup')) event.stopImmediatePropagation();
};
for (const type of ['keydown', 'keypress', 'keyup']) window.addEventListener(type, keepForPage, true);

// The panel with the footer, which the More button opens. It is inside the bar.
const header = document.querySelector('header');
const more = document.getElementById('more');
document.getElementById('more-open').addEventListener('click', () => more.showModal());

// Leaving ends the round, so ask first. A new tab, or a link that opens another program, leaves nothing.
header.addEventListener('click', (event) => {
  const link = event.target.closest('a');
  const leaves = link && link.target !== '_blank' && ['http:', 'https:'].includes(link.protocol) && !(event.metaKey || event.ctrlKey || event.shiftKey);
  const inRound = event.currentTarget.hasAttribute('data-in-round');
  if (leaves && inRound && !confirm('Leave this game? Your round will be lost.')) event.preventDefault();
});

// The game hides the bar when play goes on. The panel closes with it, and focus goes back to the game.
// The hosted bar.js changes nothing while data-bar-hold is set. start-game.js sets it for the first round.
new MutationObserver(() => {
  document.documentElement.toggleAttribute('data-bar-hold', header.hidden);
  if (!header.hidden) return;
  more.close();
  document.getElementById('game').focus({ preventScroll: true });
}).observe(header, { attributeFilter: ['hidden'] });
