// Shows who is playing, and sends finished rounds of signed-in players to the game service.
// Playing never waits for any of this. Without the two addresses in index.html it does nothing.
// The page decides only what it shows: the service asks sign-in who the player is.
(() => {
  const { signIn, service } = document.currentScript.dataset;
  if (!signIn || !service) return;

  const PATIENCE = 8000;
  const RETRY_AFTER = [5, 15, 30, 60].map((seconds) => seconds * 1000);
  const header = document.querySelector('header');
  const find = (name) => document.getElementById(name);

  // Undefined until sign-in has answered, null when signed out.
  let player;
  let isReachable = true;
  let ticket = null;
  // Whether the player is on the leaderboard. Null when they have never been asked, undefined when we do not know.
  let listed;
  // Whose round it is: the first person seen signed in during it.
  let playedBy = null;
  // Whose answer the open question waits for.
  let asked = null;
  let note = '';
  // What still has to reach the service, oldest first. In memory only, and each item knows whose it is.
  let waiting = [];
  let isSending = false;
  let failures = 0;
  let timer;

  /** The response, or null when there is no answer worth reading: offline, too slow, too busy or broken. */
  async function ask(url, options) {
    try {
      const response = await fetch(url, { cache: 'no-store', signal: AbortSignal.timeout(PATIENCE), ...options });
      if (response.status === 429 || response.status >= 500) return null;
      return { status: response.status, body: await response.json().catch(() => ({})) };
    } catch {
      return null;
    }
  }

  const askSignIn = (path, method = 'GET') => ask(signIn + path, { method, credentials: 'include' });

  const isBetweenRounds = () => !header.hidden && !header.hasAttribute('data-in-round');

  function setPlayer(next) {
    if (isBetweenRounds()) playedBy = null;
    playedBy ??= next?.id ?? null;
    if (next?.id !== player?.id) {
      ticket = null;
      listed = undefined;
      note = '';
      // Nobody may answer for someone else, so the question goes away with the person.
      asked = null;
      find('listing').close();
      waiting = waiting.filter(({ owner }) => owner === next?.id);
    }
    player = next;
  }

  /** Whether sign-in answered. */
  async function checkPlayer() {
    const answer = await askSignIn('/me');
    isReachable = answer?.status === 200;
    if (isReachable) {
      const { signedIn, id, username } = answer.body;
      setPlayer(signedIn && id ? { id, username } : null);
    }
    draw();
    return isReachable;
  }

  /** Whether sign-in answered. Afterwards the ticket belongs to the player, or there is neither. */
  async function renewTicket() {
    ticket = null;
    const answer = await askSignIn('/ticket', 'POST');
    // Asking who is playing after the ticket was made catches someone else signing in in another tab.
    if (!answer || !(await checkPlayer())) return false;
    if (answer.status === 200 && player) {
      ticket = { text: answer.body.ticket, ends: Date.now() + (answer.body.seconds - 30) * 1000 };
    }
    return true;
  }

  /** The service's answer about this player, or null to try again later. */
  async function askService(owner, method, path, body) {
    for (let tries = 0; tries < 2; tries++) {
      if ((!ticket || ticket.ends < Date.now()) && !(await renewTicket())) return null;
      if (!ticket || player?.id !== owner) return { status: 401, body: {} };
      const answer = await ask(service + path, {
        method,
        credentials: 'omit',
        headers: { Authorization: `Bearer ${ticket.text}`, ...(body && { 'Content-Type': 'application/json' }) },
        body: body && JSON.stringify(body),
      });
      if (answer?.status !== 401) return answer;
      ticket = null;
    }
    return { status: 401, body: {} };
  }

  async function sendWaiting() {
    if (isSending) return;
    isSending = true;
    clearTimeout(timer);
    while (waiting.length > 0) {
      const item = waiting[0];
      const answer = await askService(item.owner, item.method, item.path, item.body);
      // Someone else may have signed in meanwhile, which empties the list.
      if (waiting[0] !== item) continue;
      if (!answer) {
        note = 'Not saved yet. Keep this page open and I will try again.';
        timer = setTimeout(sendWaiting, RETRY_AFTER[Math.min(failures++, RETRY_AFTER.length - 1)]);
        break;
      }
      failures = 0;
      waiting.shift();
      const isSaved = answer.status === 200;
      if (item.path === '/rounds') note = isSaved ? 'Round saved.' : 'This round could not be saved.';
      else if (!isSaved) note = 'Your leaderboard choice could not be saved.';
      else note = item.body.listed ? 'You are on the leaderboard.' : 'You are not on the leaderboard.';
      // A choice that is still on its way is newer than what the service knows.
      if (isSaved && !waiting.some(({ path }) => path === '/me/listing')) listed = answer.body.listed;
      else if (!isSaved && item.path === '/me/listing') listed = undefined;
    }
    isSending = false;
    draw();
  }

  function add(method, path, body) {
    waiting.push({ owner: player.id, method, path, body });
    sendWaiting();
  }

  /** What happened shows in the bar, which the panel would cover. Older browsers have no panel to close. */
  const closePanel = () => find('account-panel').hidePopover?.();

  const choose = (value) => add('PUT', '/me/listing', { listed: value });

  function sentence() {
    if (player) return `Playing as ${player.username ?? 'a player without a username'}. ${note || 'Finished rounds are saved.'}`;
    if (!isReachable) return 'Playing anonymously, because sign-in cannot be reached. Rounds are not saved.';
    return player === null ? 'Playing anonymously. Sign in to save your rounds.' : 'Checking whether you are signed in…';
  }

  /** The bar ends with a link to sign in, or with the player's name, which opens the account panel. */
  function drawPlayer() {
    const [link, button] = [find('account-sign-in'), find('account-open')];
    const hadFocus = [link, button].includes(document.activeElement);
    if (!player && !button.hidden) closePanel();
    link.hidden = Boolean(player);
    button.hidden = !player;
    if (hadFocus) (player ? button : link).focus();
    if (!player) return;
    find('account-name').textContent = player.username ?? 'Account';
    button.setAttribute('aria-label', player.username ? `Account: ${player.username}` : 'Account');
    find('account-who').textContent = player.username ? `Signed in as ${player.username}` : 'Signed in';
    find('account-page').textContent = player.username ? 'Your account' : 'Choose a username';
  }

  function draw() {
    const text = sentence();
    // Unchanged text must stay as it is, or a screen reader says it again.
    if (find('account-text').textContent !== text) find('account-text').textContent = text;
    drawPlayer();
    find('account-listed').hidden = !player || typeof listed !== 'boolean';
    find('account-listed').textContent = listed ? 'Leave the leaderboard' : 'Join the leaderboard';

    // Only between rounds, and only after the first saved round of someone with a username.
    if (listed === null && player?.username && isBetweenRounds() && !find('listing').open) {
      asked = player.id;
      find('listing').showModal();
    }
  }

  async function roundOver(seconds, kills) {
    const round = { round_id: crypto.randomUUID(), seconds, kills };
    const owner = playedBy;
    note = player ? 'Saving…' : '';
    draw();
    // Without an answer, it belongs to whoever was signed in a moment ago, if anyone.
    await checkPlayer();
    playedBy = player?.id ?? null;
    if (!player) return;
    if (!owner || owner === player.id) return add('POST', '/rounds', round);
    note = 'This round was not saved, because someone else started it.';
    draw();
  }

  async function start() {
    if (!(await checkPlayer()) || !player) return;
    const answer = await askService(player.id, 'GET', '/me/listing');
    // Someone who was never asked is asked after a round, not when the page opens.
    if (answer?.status === 200 && listed === undefined) listed = answer.body.listed ?? undefined;
    draw();
  }

  const here = location.origin + location.pathname;
  find('account-sign-in').href = `${signIn}/?return=${encodeURIComponent(here)}`;
  find('account-page').href = `${signIn}/?return=${encodeURIComponent(here)}`;
  find('account-privacy').href = `${signIn}/privacy`;
  find('account-listed').addEventListener('click', () => {
    closePanel();
    choose(!listed);
  });
  find('account-sign-out').addEventListener('click', async () => {
    closePanel();
    if (waiting.length > 0 && !confirm('Something is not saved yet, and will be lost. Sign out anyway?')) return;
    const answer = await askSignIn('/sign-out', 'POST');
    if (answer) await checkPlayer();
    else note = 'You are still signed in: sign-in cannot be reached.';
    draw();
  });
  // Escape closes it too, and counts as no.
  find('listing').addEventListener('close', (event) => {
    if (asked) {
      listed = event.target.returnValue === 'yes';
      choose(listed);
      draw();
    }
    asked = null;
    event.target.returnValue = '';
  });
  addEventListener('online', () => {
    checkPlayer();
    sendWaiting();
  });
  // Someone may have signed in or out in another tab.
  document.addEventListener('visibilitychange', () => document.hidden || checkPlayer());
  addEventListener('pageshow', (event) => event.persisted && checkPlayer());

  // The game calls these: see Page.jslib.
  window.swarmAccount = { roundOver, barChanged: draw };
  find('account').hidden = false;
  draw();
  start();
})();
