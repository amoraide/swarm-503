mergeInto(LibraryManager.library, {
  SwarmPrefersDark: function () {
    return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 1 : 0;
  }
});
