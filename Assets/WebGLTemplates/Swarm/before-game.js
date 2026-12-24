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
const keepForPage = (event) => {
  const isOpen = document.querySelector('dialog[open]') || ('popover' in HTMLElement.prototype && document.querySelector('header :popover-open'));
  const onButton = ['Enter', ' '].includes(event.key) && document.querySelector('header').contains(event.target);
  if (event.key === 'Tab' || onButton || (isOpen && event.type !== 'keyup')) event.stopImmediatePropagation();
};
for (const type of ['keydown', 'keypress', 'keyup']) window.addEventListener(type, keepForPage, true);

// Leaving ends the round, so ask first. A click that opens a new tab leaves nothing.
document.querySelector('header').addEventListener('click', (event) => {
  const leaves = event.target.closest('a') && !(event.metaKey || event.ctrlKey || event.shiftKey);
  const inRound = event.currentTarget.hasAttribute('data-in-round');
  if (leaves && inRound && !confirm('Leave this game? Your round will be lost.')) event.preventDefault();
});
