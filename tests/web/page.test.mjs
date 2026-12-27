// Tests the web page around the game without a browser: node --test tests/web/*.test.mjs
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { describe, test } from 'node:test';
import vm from 'node:vm';

const read = (name) => readFileSync(new URL(`../../Assets/WebGLTemplates/Swarm/${name}`, import.meta.url), 'utf8');
const page = read('index.html');
const script = read('before-game.js');

const lines = (html) => html.split('\n').map((line) => line.trim()).filter((line) => line && !line.startsWith('<!--'));
const bar = page.slice(page.indexOf('<header'), page.indexOf('</header>'));
const panel = page.slice(page.indexOf('<dialog id="more"'), page.indexOf('</dialog>', page.indexOf('<dialog id="more"')));

/** before-game.js running on a stand-in for the page. Containment follows where index.html puts the panel. */
function load({ inRound = true, answer = false } = {}) {
  const listeners = {};
  const on = (owner) => (type, listener) => (listeners[`${owner} ${type}`] ??= []).push(listener);
  const state = { asked: 0, open: false, focused: false, isHeld: false, changed: null };
  const isPanelInBar = bar.includes('<dialog id="more"');
  const header = {
    hidden: false,
    addEventListener: on('header'),
    contains: (target) => target.place === 'bar' || (target.place === 'panel' && isPanelInBar),
    hasAttribute: () => inRound,
  };
  const elements = {
    more: { showModal: () => (state.open = true), close: () => (state.open = false) },
    'more-open': { addEventListener: on('more-open') },
    game: { focus: () => (state.focused = true) },
  };
  vm.runInNewContext(script, {
    window: { addEventListener: on('window') },
    document: {
      documentElement: { toggleAttribute: (name, isOn) => name === 'data-bar-hold' && (state.isHeld = isOn) },
      querySelector: (selector) => (selector === 'header' ? header : selector === 'dialog[open]' && state.open ? elements.more : null),
      getElementById: (id) => elements[id],
    },
    HTMLElement: class {},
    MutationObserver: class {
      constructor(changed) {
        state.changed = changed;
      }
      observe() {}
    },
    confirm: () => {
      state.asked++;
      return answer;
    },
  });
  const emit = (name, event) => listeners[name].forEach((listener) => listener(event));

  return {
    state,
    open: () => emit('more-open click', {}),
    setHidden(hidden) {
      header.hidden = hidden;
      state.changed();
    },
    /** Whether the game would get to see this key. */
    gameSees(type, name, place) {
      let isKept = false;
      emit(`window ${type}`, { type, key: name, target: { place, closest: () => (place === 'control' ? {} : null) }, stopImmediatePropagation: () => (isKept = true) });
      return !isKept;
    },
    /** Follows a link in the bar or the panel, and returns whether the browser may go there. */
    follow({ protocol = 'https:', target = '', ...held } = {}) {
      let isAllowed = true;
      const link = { protocol, target };
      // The panel's clicks reach the bar's listener only when the panel is inside the bar.
      if (isPanelInBar) {
        emit('header click', {
          target: { closest: () => link },
          currentTarget: header,
          preventDefault: () => (isAllowed = false),
          ...held,
        });
      }
      return isAllowed;
    },
  };
}

describe('account', () => {
  const start = bar.indexOf('id="account-panel"');
  const account = bar.slice(start, bar.indexOf('</div>', start));

  test('everything about the account is in the panel under the name', () => {
    for (const id of ['account-page', 'account-privacy', 'account-listed', 'account-sign-out']) {
      assert.ok(account.includes(`id="${id}"`), `${id} is not in the panel`);
      assert.equal(page.split(`id="${id}"`).length, 2, `${id} is there more than once`);
    }
  });

  test('the name opens the panel, and is hidden until someone is signed in', () => {
    assert.match(bar, /<button class="account" id="account-open" type="button" popovertarget="account-panel" hidden>/);
    assert.match(bar, /id="account-panel" role="dialog" aria-label="Account" popover>/);
  });
});

describe('bar', () => {
  test('has the links of the shared copy, with this game marked', () => {
    const shared = lines(read('nav.html')).join('\n');
    const own = lines(bar.slice(bar.indexOf('<nav aria-label="Main">'), bar.indexOf('</nav>') + '</nav>'.length)).join('\n');
    assert.equal(own.replace(/ aria-current="[^"]*"/g, ''), shared);
    assert.match(own, /<button [^>]*aria-current="true">Projects</);
    assert.match(own, /<a href="https:\/\/game\.amoraide\.dev\/" aria-current="page">Play</);
  });
});

describe('footer', () => {
  test('matches the shared copy word for word', () => {
    const shared = lines(read('footer.html'));
    const own = lines(panel);
    const start = own.indexOf(shared[0]);
    assert.ok(start >= 0, 'the shared footer is missing');
    assert.deepEqual(own.slice(start, start + shared.length), shared);
  });

  test('ends with the line about AI and this repository, in a new tab', () => {
    assert.match(panel, /Made with AI\. <a href="https:\/\/github\.com\/amoraide\/swarm-503" target="_blank" rel="noopener">See the source<\/a>\./);
  });

  test('opens from a button in the bar, and closes with its own button or Escape', () => {
    assert.match(bar, /<button id="more-open" type="button" aria-haspopup="dialog">More<\/button>/);
    assert.match(panel, /<form method="dialog"><button class="button">Close<\/button><\/form>/);
    const { state, open } = load();
    assert.equal(state.open, false);
    open();
    // A modal dialog is what gives Escape and keeps focus inside.
    assert.equal(state.open, true);
  });

  test('its button shows even if sign-in is not set up', () => {
    assert.doesNotMatch(bar, /<div id="account" hidden>/);
  });
});

describe('keys', () => {
  test('Tab, Enter and Space in the footer stay with the page', () => {
    const { gameSees, open } = load();
    open();
    for (const type of ['keydown', 'keyup']) {
      for (const name of ['Tab', 'Enter', ' ']) assert.equal(gameSees(type, name, 'panel'), false, `${type} ${name}`);
    }
  });

  test('typing while the footer is open does not steer, but a release gets through', () => {
    const { gameSees, open } = load();
    open();
    assert.equal(gameSees('keydown', 'w', 'panel'), false);
    assert.equal(gameSees('keyup', 'w', 'panel'), true);
  });

  test('Enter and Space on a control stay with the page, so they do not restart the game', () => {
    const { gameSees } = load();
    for (const name of ['Enter', ' ']) assert.equal(gameSees('keydown', name, 'control'), false, name);
  });

  test('with the footer shut, the game gets its keys', () => {
    const { gameSees } = load();
    assert.equal(gameSees('keydown', 'w', 'game'), true);
    assert.equal(gameSees('keydown', 'Enter', 'game'), true);
  });
});

describe('leaving a round', () => {
  test('a link asks first, and saying no stays', () => {
    const { state, follow } = load();
    assert.equal(follow(), false);
    assert.equal(state.asked, 1);
  });

  test('saying yes goes', () => {
    assert.equal(load({ answer: true }).follow(), true);
  });

  test('nothing is asked between rounds', () => {
    const { state, follow } = load({ inRound: false });
    assert.equal(follow(), true);
    assert.equal(state.asked, 0);
  });

  test('a new tab or a mail program leaves nothing, so nothing is asked', () => {
    const { state, follow } = load();
    assert.equal(follow({ target: '_blank' }), true);
    assert.equal(follow({ protocol: 'mailto:' }), true);
    assert.equal(follow({ ctrlKey: true }), true);
    assert.equal(state.asked, 0);
  });
});

describe('when play resumes', () => {
  test('the footer closes and the game gets focus', () => {
    const { state, open, setHidden } = load();
    open();
    setHidden(true);
    assert.equal(state.open, false);
    assert.equal(state.focused, true);
  });

  test('showing the bar leaves focus alone', () => {
    const { state, setHidden } = load();
    setHidden(false);
    assert.equal(state.focused, false);
  });
});

describe('the hosted bar', () => {
  const HOSTED = 'https://amoraide.dev/shared/bar.js';

  test('may not change the bar during play, and may when the game stops', () => {
    const { state, setHidden } = load();
    setHidden(true);
    assert.equal(state.isHeld, true);
    setHidden(false);
    assert.equal(state.isHeld, false);
  });

  test('is the only script from elsewhere that the policy allows', () => {
    const scripts = page.match(/script-src ([^;]*);/)[1].split(' ');
    assert.deepEqual(scripts, ["'self'", "'wasm-unsafe-eval'", HOSTED]);
  });

  test('is asked for only once the page has loaded', () => {
    const [, bar] = page.match(/<script src="shared-bar\.js" data-bar="([^"]*)"><\/script>/);
    const added = [];
    let loaded;
    vm.runInNewContext(read('shared-bar.js'), {
      addEventListener: (type, listener) => type === 'load' && (loaded = listener),
      document: { currentScript: { dataset: { bar } }, createElement: () => ({}), head: { append: (one) => added.push(one.src) } },
    });
    assert.deepEqual(added, []);
    loaded();
    assert.deepEqual(added, [HOSTED]);
  });

  test('every script of the page is in the published archive', () => {
    const publish = readFileSync(new URL('../../scripts/publish.sh', import.meta.url), 'utf8');
    const packed = publish.match(/-C Build\/release (.*)/)[1].split(' ');
    for (const [, name] of page.matchAll(/<script src="([\w-]+\.js)"/g)) assert.ok(packed.includes(name), `${name} is missing`);
  });

  /** start-game.js with Unity already running. Returns what the page looks like after an error. */
  async function start(error) {
    const status = { style: {}, textContent: '' };
    const header = { hidden: true };
    const held = [];
    let report;
    vm.runInNewContext(read('start-game.js'), {
      window: { addEventListener: (_, listener) => (report = listener) },
      document: {
        documentElement: { setAttribute: (name) => held.push(name) },
        getElementById: (id) => (id === 'status' ? status : { addEventListener() {} }),
        querySelector: () => header,
      },
      createUnityInstance: () => Promise.resolve({}),
    });
    await new Promise(setImmediate);
    if (error) report(error);
    return { status, header, held };
  }

  test('is held from the first round on', async () => {
    assert.deepEqual((await start()).held, ['data-bar-hold']);
  });

  test('cannot cover the game with an error, but the game itself still can', async () => {
    const hosted = await start({ message: 'Script error.', filename: '', error: null });
    assert.equal(hosted.status.textContent, '');
    assert.equal(hosted.header.hidden, true);
    const own = await start({ message: 'Uncaught Error: broken', filename: 'https://game.amoraide.dev/Build/release.framework.js', error: {} });
    assert.match(own.status.textContent, /broken/);
    assert.equal(own.header.hidden, false);
  });
});

describe('without sight, or without JavaScript', () => {
  const canvas = page.match(/<canvas[^>]*>/)[0];

  test('the game has a name, and keeps the keys of a screen reader user', () => {
    // An application, not an image: a screen reader then passes the keys on to the game.
    assert.match(canvas, /role="application"/);
    assert.match(canvas, /aria-label="Swarm 503, a visual action game[^"]*"/);
    assert.match(canvas, /tabindex="-1"/);
  });

  test('without JavaScript the page says why there is no game, in place of the loading line', () => {
    const head = page.slice(0, page.indexOf('</head>'));
    assert.match(head, /<noscript><style>#game, #status \{ display: none; \}<\/style><\/noscript>/);
    // After the page's own rules, which would otherwise win.
    assert.ok(head.indexOf('<noscript>') > head.indexOf('#status {'), 'the rule comes too early');
    assert.match(page, /<noscript><p id="no-script">Swarm 503 is a game that needs JavaScript\./);
  });

  test('what the game says goes to a polite live region that is hidden only from sight', () => {
    // Outside the bar, which is hidden during play.
    assert.ok(!bar.includes('id="announce"'));
    assert.match(page, /<div id="announce" role="status"><\/div>/);
    const rule = page.match(/#announce \{([^}]*)\}/)[1];
    assert.match(rule, /clip-path: inset\(50%\)/);
    assert.doesNotMatch(rule, /display: none|visibility: hidden/);
  });

  test('the game writes into it as text, never as HTML', () => {
    const region = {};
    let library;
    vm.runInNewContext(readFileSync(new URL('../../Assets/Plugins/WebGL/Page.jslib', import.meta.url), 'utf8'), {
      LibraryManager: {},
      mergeInto: (_, added) => (library = added),
      UTF8ToString: (pointer) => `<b>${pointer}</b>`,
      document: { getElementById: (id) => (id === 'announce' ? region : null) },
    });
    library.SwarmAnnounce(7);
    assert.deepEqual(region, { textContent: '<b>7</b>' });
  });
});
