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
    var panel = document.querySelector('.settings');
    if (panel && 'popover' in panel && panel.matches(':popover-open')) code |= 1 << 18;
    return code;
  },

  // Shows the Settings button only while the game is stopped, so a thumb never hits it by accident.
  SwarmOfferSettings: function (offered) {
    var header = document.querySelector('header');
    if (header) header.hidden = !offered;
  }
});
