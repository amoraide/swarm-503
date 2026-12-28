// Brings the bar and footer up to date with my website, so that publishing the website changes them here too.
// The page has its own copies. The hosted file only replaces them, so nothing is missing if it never arrives.
// It is asked for after the page has loaded, because a slow answer would otherwise hold up the game.
{
  const { bar } = document.currentScript.dataset;
  addEventListener(
    'load',
    () => {
      const script = document.createElement('script');
      script.src = bar;
      document.head.append(script);
    },
    { once: true },
  );
}
