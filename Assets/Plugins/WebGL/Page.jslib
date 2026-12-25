mergeInto(LibraryManager.library, {
  $swarmPage: {
    settings: ['theme', 'color', 'text-size', 'contrast', 'motion'],
    device: ['(prefers-color-scheme: dark)', '(prefers-contrast: more)', '(prefers-reduced-motion: reduce)'],
    watched: null
  },

  // Packs the choices in the Settings panel and the device's own into one number, because the game
  // asks every frame. Look.cs unpacks it. 7 means that the panel is missing.
  SwarmLook__deps: ['$swarmPage'],
  SwarmLook: function () {
    swarmPage.watched = swarmPage.watched || swarmPage.device.map(function (query) { return window.matchMedia(query); });
    var code = 0;
    swarmPage.settings.forEach(function (name, at) {
      var radios = Array.from(document.querySelectorAll('.settings [name="' + name + '"]'));
      var chosen = radios.findIndex(function (radio) { return radio.checked; });
      code |= (chosen < 0 ? 7 : chosen) << (3 * at);
    });
    swarmPage.watched.forEach(function (query, at) { if (query.matches) code |= 1 << (15 + at); });
    // The list of projects and the question about the leaderboard stop the game in the same way.
    var isOpen = document.querySelector('dialog[open]') || ('popover' in HTMLElement.prototype && document.querySelector('header :popover-open'));
    if (isOpen) code |= 1 << 18;
    return code;
  },

  // Shows the bar only while the game is stopped, so a thumb never hits it by accident. The page
  // asks before leaving a round that can go on.
  SwarmShowBar: function (shown, inRound) {
    var header = document.querySelector('header');
    header.hidden = !shown;
    header.toggleAttribute('data-in-round', !!inRound);
    if (window.swarmAccount) window.swarmAccount.barChanged();
  },

  // Read out by a screen reader. Always as text, never as HTML.
  SwarmAnnounce: function (text) {
    document.getElementById('announce').textContent = UTF8ToString(text);
  },

  // account.js saves it if someone is signed in.
  SwarmRoundOver: function (seconds, kills) {
    if (window.swarmAccount) window.swarmAccount.roundOver(seconds, kills);
  },

  // The game counts in pixels of its canvas, which are smaller than those of the page on a phone.
  SwarmPixelRatio: function () {
    var canvas = document.getElementById('game');
    return canvas.clientWidth ? canvas.width / canvas.clientWidth : 1;
  },

  // Zero while the bar is hidden.
  SwarmBarHeight: function () {
    return document.querySelector('header').offsetHeight;
  }
});
