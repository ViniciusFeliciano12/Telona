(() => {
  if (window.top !== window || !window.chrome?.webview) return;
  const config = "__CONFIG__";
  let typed = false; // o texto da busca foi digitado, e nada foi selecionado depois
  const tr = (name) => config.texts[name]; // de PageTexts.cs, no idioma do app
  const webview = window.chrome.webview;
  const send = (type, extra) => {
    if (type === 'key') typed = false; // controle ou mouse: o Enter volta a ser o da tecla selecionada
    webview.postMessage({ type, ...extra });
  };

  // --- Controle -----------------------------------------------------------
  // Lemos o controle aqui (Xbox, DualShock, DualSense...) e escondemos da página,
  // para que um mesmo botão nunca seja tratado duas vezes.
  const readPads = navigator.getGamepads.bind(navigator);
  Navigator.prototype.getGamepads = () => [];
  for (const ev of ['gamepadconnected', 'gamepaddisconnected'])
    window.addEventListener(ev, (e) => {
      e.stopImmediatePropagation();
      toast(tr(ev === 'gamepadconnected' ? 'controllerConnected' : 'controllerDisconnected'));
    }, true);

  const TRIGGER = 0.5, REPEAT_DELAY = 420, REPEAT_EVERY = 110;
  const key = (k) => ({ key: k });
  // O que os botões podem fazer; os nomes vêm de ButtonAction, em ControllerMap.cs.
  const ACTIONS_BY_NAME = {
    none: {},
    playPause: key('MediaPlayPause'), rewind: key('MediaRewind'), forward: key('MediaFastForward'),
    previousVideo: { ...key('MediaTrackPrevious'), once: true }, nextVideo: { ...key('MediaTrackNext'), once: true },
    volumeDown: { action: 'volumeDown', repeat: true }, volumeUp: { action: 'volumeUp', repeat: true },
    mute: { action: 'mute' }, share: { action: 'share' }, fullscreen: { action: 'fullscreen' }, settings: { action: 'settings' },
  };
  // Índices do "standard gamepad" (nomes do Xbox). Os outros, de 2 a 8, são escolhidos nas configurações.
  const FIXED = {
    0: key('Enter'),             // A / X
    1: key('Escape'),            // B / Círculo
    9: { action: 'help' },       // Menu / Options
    12: key('ArrowUp'), 13: key('ArrowDown'), 14: key('ArrowLeft'), 15: key('ArrowRight'),
  };
  let BUTTONS = {};
  const applyButtons = () => {
    BUTTONS = { ...FIXED };
    for (const i in config.buttons) BUTTONS[i] = ACTIONS_BY_NAME[config.buttons[i]] || {};
  };
  applyButtons();

  // Com outro programa em uso, quem lê o controle é o app, se a pessoa quiser (BackgroundPad.cs).
  let appPad = null;
  const setAppPad = (pad) => {
    appPad = pad && { connected: true, axes: pad.axes, buttons: [] };
    for (const i of pad?.buttons || []) appPad.buttons[i] = { pressed: true };
  };

  const held = new Map(); // botão -> instante da próxima repetição
  const sent = new Set();  // botões cuja tecla a página recebeu e ainda não soltou

  function pressed() {
    const now = new Set();
    if (!appPad && !document.hasFocus()) return now;
    for (const pad of appPad ? [appPad] : readPads()) {
      if (!pad?.connected) continue;
      for (const i in BUTTONS) if (pad.buttons[i]?.pressed || pad.buttons[i]?.value > TRIGGER) now.add(+i);
      const [x = 0, y = 0] = pad.axes;
      // Só o eixo dominante conta, para diagonais não dispararem duas direções.
      if (Math.max(Math.abs(x), Math.abs(y)) > config.deadzone)
        now.add(Math.abs(x) > Math.abs(y) ? (x < 0 ? 14 : 15) : (y < 0 ? 12 : 13));
    }
    return now;
  }

  function fire(i, phase) {
    const b = BUTTONS[i];
    if (phase !== 'up' && (overlayOpen || panel)) {
      if (i === 8) { if (phase === 'down') send('fullscreen'); }
      else if (overlayOpen) { if (phase === 'down' || i >= 12) overlayKey(OVERLAY_BUTTONS[i] || 'Other'); }
      else if (phase === 'down' && (i === 1 || i === 9 || b.action === 'share')) closePanel();
      return;
    }
    if (b.key) {
      if (phase === 'up' ? !sent.delete(i) : phase === 'repeat' && (b.once || !sent.has(i))) return;
      if (phase !== 'up') sent.add(i);
      send('key', { key: b.key, phase });
    }
    else if (phase === 'up' || (phase === 'repeat' && !b.repeat)) return;
    else if (b.action === 'share') share();
    else if (b.action) send(b.action);
  }

  setInterval(() => {
    const now = performance.now(), down = pressed();
    for (const i of [...held.keys()]) if (!down.has(i)) { held.delete(i); fire(i, 'up'); }
    for (const i of down) {
      if (!held.has(i)) { held.set(i, now + REPEAT_DELAY); fire(i, 'down'); }
      else if (now >= held.get(i)) { held.set(i, now + REPEAT_EVERY); fire(i, 'repeat'); }
    }
  }, 16);

  // --- Telas do app -------------------------------------------------------
  // Ajuda, configurações e falta de conexão são do app, por cima da página. O foco continua aqui,
  // e as teclas são repassadas; os botões do controle vão como a tecla equivalente.
  let overlayOpen = false;
  const OVERLAY_BUTTONS = { 0: 'Enter', 1: 'Escape', 2: 'F4', 4: 'PageUp', 5: 'F7', 9: 'F1', 12: 'ArrowUp', 13: 'ArrowDown', 14: 'ArrowLeft', 15: 'ArrowRight' };
  const overlayKey = (k) => send('overlayKey', { key: k });

  // --- Painel de compartilhar e avisos -------------------------------------
  // Só createElement/textContent: a página exige Trusted Types para innerHTML.
  const el = (tag, style, ...children) => {
    const n = document.createElement(tag);
    n.style.cssText = style;
    n.append(...children);
    return n;
  };
  // Os botões do controle, escritos como [B] nos textos, viram ícones.
  const withIcons = (text) => text.split(/\[(\w+)\]/).map((part, i) => {
    if (i % 2 === 0) return part;
    if (!config.icons[part]) return `[${part}]`;
    const icon = el('img', 'height:1.3em;vertical-align:-.3em');
    icon.alt = part;
    icon.src = config.icons[part];
    return icon;
  });
  const FONT = 'font-family:"Segoe UI",sans-serif;color:var(--telona-text);';
  let panel = null, toastEl = null;

  function toast(text) {
    if (!document.body) return;
    toastEl?.remove();
    const t = toastEl = el('div', FONT + 'position:fixed;z-index:2147483647;' + (panel ? 'top:1.5vh' : 'bottom:5vh') + ';left:50%;transform:translateX(-50%);' +
      'background:var(--telona-toast);padding:1.6vh 3vh;border-radius:1.2vh;font-size:2.4vh', ...withIcons(text));
    document.body.append(t);
    setTimeout(() => t.remove(), 3500);
  }

  function closePanel() { panel?.remove(); panel = null; }
  const OVERLAY = FONT + 'position:fixed;inset:0;z-index:2147483646;background:rgba(0,0,0,.8);display:grid;place-content:center;font-size:1.8vh';

  // --- Compartilhar -------------------------------------------------------
  const TILE = 'ytlr-tile-renderer,yt-lockup-view-model'; // a antiga e a nova; o YouTube usa as duas
  // O vídeo selecionado (a miniatura traz o identificador) ou, sem seleção, o que está aberto.
  function shareTarget() {
    const selected = document.activeElement;
    // Nos Shorts o endereço da página não diz qual é o vídeo; o player diz.
    const short = selected?.closest?.('ytlr-shorts-page') && player()?.getVideoData?.()?.video_id;
    if (short) return { video: short };
    const tile = selected?.closest?.(TILE);
    const id = tile?.outerHTML.match(/\/vi(?:_webp)?\/([\w-]{11})\//)?.[1];
    if (id) return { video: id };
    const args = new URLSearchParams(location.hash.split('?')[1]);
    const video = args.get('v'), list = args.get('list');
    return video || list ? { video, list } : null;
  }

  function share() {
    const target = shareTarget();
    if (target) send('share', target);
    else toast(tr('selectToShare'));
  }

  webview.addEventListener('message', ({ data }) => {
    if (data?.type === 'media') { mediaCommand(data); return; }
    if (data?.type === 'open') { openLink(data.query); return; }
    if (data?.type === 'overlayOpen') { overlayOpen = data.open; if (overlayOpen) closePanel(); return; }
    if (data?.type === 'config') { Object.assign(config, data.config); applyButtons(); applyAppearance(); return; }
    if (data?.type === 'pad') { setAppPad(data.pad); return; }
    if (data?.type === 'stopAtEnd') { stopAtEnd = data.on; return; }
    if (data?.type === 'toast') { toast(data.text); return; }
    if (data?.type !== 'share' || !document.body) return;
    closePanel();
    const size = data.qr.length;
    const canvas = el('canvas', 'width:38vh;height:38vh;image-rendering:pixelated;border-radius:1.2vh');
    canvas.width = canvas.height = size;
    const ctx = canvas.getContext('2d');
    data.qr.forEach((row, y) => [...row].forEach((dark, x) => {
      ctx.fillStyle = dark === '1' ? '#000' : '#fff';
      ctx.fillRect(x, y, 1, 1);
    }));
    panel = el('div', OVERLAY,
      el('div', 'background:var(--telona-card);border-radius:2vh;padding:4vh 6vh;display:grid;justify-items:center;gap:2vh',
        el('div', 'font-size:3vh;font-weight:600', tr('shareVideo')),
        canvas,
        el('div', 'font-size:2.4vh;user-select:text', data.url),
        el('div', 'color:var(--telona-soft)', data.copied ? tr('linkCopied') : tr('linkNotCopied')),
        actButton('close', tr('closeKeys'))));
    document.body.append(panel);
  });

  // --- Links --------------------------------------------------------------
  // Usa o comando interno do YouTube, o mesmo de selecionar uma miniatura: mantém a conta em uso.
  // Com a tela "quem está assistindo" aberta, o link espera a escolha.
  let wanted = null;
  const youtube = () => Object.values(window._yttv || {}).find((x) => typeof x?.instance?.resolveCommand === 'function')?.instance;

  function openLink(query) {
    const args = new URLSearchParams(query), now = Date.now();
    closePanel();
    wanted = {
      video: args.get('v'), list: args.get('list'), time: +args.get('t') || 0,
      tries: 0, sentAt: 0, giveUp: now + 15000, expires: now + 5 * 60000,
    };
  }

  setInterval(() => {
    if (!wanted) return;
    const now = Date.now(), w = wanted;
    if (now > w.expires) { wanted = null; return; }
    if (document.querySelector('ytlr-account-selector')) { w.giveUp = now + 15000; return; }
    if (now - w.sentAt < 1500) return;
    const at = new URLSearchParams(location.hash.split('?')[1]);
    if (w.tries && location.hash.startsWith('#/watch') && (w.video ? at.get('v') === w.video : at.get('list') === w.list)) { wanted = null; return; }
    if (w.tries === 3 || now > w.giveUp) { wanted = null; send('openFailed'); return; }
    const app = youtube();
    if (!app || !document.activeElement || document.activeElement === document.body) return; // ainda carregando
    w.tries++; w.sentAt = now;
    app.resolveCommand(w.video
      ? { watchEndpoint: { videoId: w.video, ...(w.list && { playlistId: w.list }), ...(w.time && { startTimeSeconds: w.time }) } }
      : { watchPlaylistEndpoint: { playlistId: w.list } });
  }, 250);

  // --- Cartão de mídia do Windows -----------------------------------------
  const player = () => document.querySelector('.html5-video-player');
  function mediaState() {
    const v = document.querySelector('video'), m = navigator.mediaSession?.metadata;
    return {
      title: m?.title || '', artist: m?.artist || '', art: m?.artwork?.at(-1)?.src || '',
      // Do player, e não do <video>: vídeos seguidos são emendados no mesmo elemento e o tempo dele acumula.
      time: player()?.getCurrentTime?.() || 0, duration: player()?.getDuration?.() || 0,
      paused: !v?.src || v.paused,
    };
  }
  // A cada mudança e, tocando, a cada 5 s pela posição.
  let sentMedia = '', sentAt = 0;
  setInterval(() => {
    const s = mediaState(), id = JSON.stringify([s.title, s.artist, s.art, s.duration, s.paused]);
    if (id === sentMedia && (s.paused || Date.now() - sentAt < 5000)) return;
    sentMedia = id; sentAt = Date.now();
    send('media', { state: s });
  }, 1000);

  // Timer para dormir no fim do vídeo: pausa um instante antes, senão o YouTube emendaria o próximo.
  let stopAtEnd = false;
  setInterval(() => {
    if (!stopAtEnd) return;
    const p = player(), v = document.querySelector('video');
    if (!v?.src || v.paused || p?.classList.contains('ad-showing') || p?.getVideoData?.()?.isLive) return;
    const duration = p?.getDuration?.() || 0;
    if (!duration || duration - p.getCurrentTime() > 0.6) return;
    stopAtEnd = false;
    p.pauseVideo();
    send('videoEnded');
  }, 100);

  // Com o Telona em foco, uma tecla de mídia do teclado pode chegar pela página e também pelo cartão:
  // vale a primeira, senão o vídeo pausaria e voltaria a tocar.
  const SAME_PRESS = 400;
  let lastMediaKey = -SAME_PRESS, lastMediaCommand = -SAME_PRESS, ownMediaKey = '';
  window.addEventListener('keydown', (e) => {
    if (!/^Media(PlayPause|Play|Pause|Stop|TrackNext|TrackPrevious)$/.test(e.key)) return;
    if (e.key === ownMediaKey) { ownMediaKey = ''; return; }
    if (performance.now() - lastMediaCommand < SAME_PRESS) { e.preventDefault(); e.stopImmediatePropagation(); }
    else lastMediaKey = performance.now();
  }, true);

  function mediaCommand({ name, value }) {
    if (name === 'seek') { player()?.seekTo?.(value, true); sentAt = 0; return; }
    if (performance.now() - lastMediaKey < SAME_PRESS) return;
    lastMediaCommand = performance.now();
    if (name === 'play') player()?.playVideo?.();
    else if (name === 'pause') player()?.pauseVideo?.();
    else tapKey(ownMediaKey = name === 'next' ? 'MediaTrackNext' : 'MediaTrackPrevious');
  }

  // --- Teclado ------------------------------------------------------------
  // Setas, Enter, Esc, Espaço e K já são tratados pelo próprio YouTube.
  const typing = () => location.hash.startsWith('#/search') ||
    /^(INPUT|TEXTAREA)$/.test(document.activeElement?.tagName);
  const tapKey = (k) => { send('key', { key: k, phase: 'down' }); send('key', { key: k, phase: 'up' }); };
  const SHORTCUTS = {
    backspace: () => tapKey('Escape'),
    f: (e) => e.repeat || send('fullscreen'),
    m: (e) => e.repeat || send('mute'),
    c: (e) => e.repeat || share(),
    '+': () => send('volumeUp'), '=': () => send('volumeUp'), '-': () => send('volumeDown'),
  };

  // --- Texto da busca ---
  // O YouTube trata o teclado como um controle remoto: o Enter aperta a tecla selecionada na tela, e o Backspace,
  // com o campo vazio, volta. Digitando, o Enter pesquisa e o Backspace só apaga.
  // O texto vem do componente, porque o campo mostra também a sugestão. Se ele mudar, tudo fica como no YouTube.
  const searchText = () => document.activeElement?.closest?.('ytlr-search-container')
    ?.querySelector('ytlr-search-text-box')?.__instance?.props?.searchQuery?.userInput;
  let searching = false; // do apertar ao soltar do Enter

  /** Devolve true se a tecla não deve chegar ao YouTube. */
  function searchKey(e) {
    if (e.ctrlKey || e.altKey || e.metaKey) return false;
    const text = searchText();
    if (text === undefined) return typed = false;
    if (e.key === 'Backspace') { typed = true; return text === ''; }
    if (e.key === 'Enter') {
      if (typed && !e.repeat) searching = true;
      return searching;
    }
    if (e.key === ' ' ? !typed : e.key.length > 1) typed = typed && e.key === 'Shift';
    else typed = true;
    return false;
  }

  function search() {
    searching = false;
    const button = [...document.querySelectorAll('ytlr-search-keyboard yt-keyboard-key')].at(-1); // "Pesquisar"
    if (!button || !searchText()) return;
    button.focus();
    if (document.activeElement === button) tapKey('Enter');
  }

  // O YouTube age ao soltar o Enter: o soltar de uma tecla que barramos também não pode chegar a ele.
  const swallowed = new Set();
  const swallow = (e) => { swallowed.add(e.code); e.preventDefault(); e.stopImmediatePropagation(); };
  window.addEventListener('keyup', (e) => {
    if (!swallowed.delete(e.code)) return;
    e.preventDefault();
    e.stopImmediatePropagation();
    if (searching && e.key === 'Enter') search();
  }, true);

  window.addEventListener('keydown', (e) => {
    hideMouse();
    if (overlayOpen) {
      if (e.key === 'F11') { if (!e.repeat) send('fullscreen'); }
      else if (!e.repeat || e.key.startsWith('Arrow')) overlayKey({ Backspace: 'Escape', ' ': 'Enter' }[e.key] || e.key);
      swallow(e);
      return;
    }
    const shortcut = SHORTCUTS[e.key.toLowerCase()];
    if (e.key === 'F11') { if (!e.repeat) send('fullscreen'); }
    else if (e.key === 'F1') { if (!e.repeat) send('help'); }
    else if (e.key === 'F2') { if (!e.repeat) send('settings'); }
    else if (panel) { if (!e.repeat && /^(Escape|Backspace|c)$/i.test(e.key)) closePanel(); }
    // Na busca, letras e Backspace pertencem ao texto.
    else if (shortcut && !e.ctrlKey && !e.altKey && !e.metaKey && !typing()) shortcut(e);
    else if (searchKey(e)) { /* só barrar */ }
    else { swallowed.delete(e.code); return; }
    swallow(e);
  }, true);

  // --- Mouse ----------------------------------------------------------------
  // A interface de TV só ativa o que está selecionado. Aqui o clique seleciona o item sob o cursor
  // e envia Enter; segurar o botão equivale a segurar Enter (menu de opções).
  // Passar o mouse apenas destaca: selecionar faria as fileiras correrem sob o cursor.
  const ITEM = 'ytlr-tile-renderer,yt-button-container,ytlr-button,[role=button],[role=menuitem],[role=tab],[role=option]';
  const css = new CSSStyleSheet();
  css.replaceSync(`
    html.telona-idle, html.telona-idle * { cursor: none !important; }
    [data-telona-hover] { outline: 3px solid rgba(255,255,255,.75) !important; outline-offset: 4px; border-radius: 12px; cursor: pointer !important; }
    [data-telona-act] { cursor: pointer; }
    [data-telona-act]:hover { background: var(--telona-hover) !important; }
    #telona-bar { transition: opacity .2s; }
    html.telona-idle #telona-bar { opacity: 0; pointer-events: none; }`);
  const themeCss = new CSSStyleSheet();
  document.adoptedStyleSheets = [...document.adoptedStyleSheets, css, themeCss];

  // Só o que é do Telona: a interface de TV do YouTube é sempre escura. As cores acompanham o App.xaml.
  const THEMES = {
    dark: { text: '#f1f1f1', soft: '#ccc', card: '#212121', toast: '#282828', button: '#333', hover: '#4d4d4d' },
    light: { text: '#1b2830', soft: '#51606b', card: '#fff', toast: '#fff', button: '#e4e9ed', hover: '#cfd8de' },
  };
  function applyAppearance() {
    themeCss.replaceSync(`:root{${Object.entries(THEMES[config.light ? 'light' : 'dark']).map(([k, v]) => `--telona-${k}:${v}`).join(';')}}`);
    bar?.remove(); // refeita, com os textos no idioma atual, quando o mouse se mover
  }

  let hovered = null, press = null, bar = null, idleTimer, lastX = -1, lastY = -1, lastWheel = 0, lastReveal = -1000;
  applyAppearance();
  // Cancelar um pointerdown faria o navegador suprimir o mousedown seguinte; nele, só barramos a propagação.
  const stop = (e) => { if (!e.type.startsWith('pointer')) e.preventDefault(); e.stopImmediatePropagation(); };
  const itemAt = (e) => (panel ? null : e.target.closest?.(ITEM));

  function setHover(item) {
    if (hovered === item) return;
    hovered?.removeAttribute('data-telona-hover');
    (hovered = item)?.setAttribute('data-telona-hover', '');
  }
  function hideMouse() {
    clearTimeout(idleTimer);
    setHover(null);
    document.documentElement?.classList.add('telona-idle');
  }

  const actButton = (act, label) => {
    const b = el('div', FONT + 'background:var(--telona-button);padding:1.1vh 2.2vh;border-radius:5vh;font-size:2vh;user-select:none', ...withIcons(label));
    b.dataset.telonaAct = act;
    return b;
  };
  const ACTIONS = { help: () => send('help'), settings: () => send('settings'), close: closePanel, share, fullscreen: () => send('fullscreen'), back: () => tapKey('Escape'), exit: () => send('exit') };

  function showMouse() {
    if (!document.body) return;
    document.documentElement.classList.remove('telona-idle');
    if (!bar?.isConnected) {
      bar = el('div', 'position:fixed;top:2vh;right:2vh;z-index:2147483645;display:flex;gap:1vh',
        actButton('back', tr('back')), actButton('share', tr('share')), actButton('help', tr('help')), actButton('settings', tr('settings')), actButton('fullscreen', tr('fullScreen')), actButton('exit', tr('quit')));
      bar.id = 'telona-bar';
      document.body.append(bar);
    }
    clearTimeout(idleTimer);
    idleTimer = setTimeout(hideMouse, 2500);
  }

  window.addEventListener('mousemove', (e) => {
    // O navegador também dispara mousemove quando a página rola sob um cursor parado.
    if (e.screenX === lastX && e.screenY === lastY) return;
    lastX = e.screenX; lastY = e.screenY;
    showMouse();
    setHover(itemAt(e));
    // Com os controles do vídeo ocultos, uma seta os faz aparecer. Visíveis, ela mudaria a seleção.
    if (!panel && document.activeElement?.tagName === 'YTLR-WATCH-DEFAULT' && controlsHidden() && e.timeStamp - lastReveal > 1000) {
      lastReveal = e.timeStamp;
      tapKey('ArrowDown');
    }
  }, true);

  const controlsHidden = () =>
    !document.querySelector('ytlr-progress-bar')?.checkVisibility({ opacityProperty: true, visibilityProperty: true });

  const wait = (ms) => new Promise((r) => setTimeout(r, ms));
  const hasFocus = (item) => item.contains(document.activeElement);

  /** Seleciona o item; se a interface recusar (menu lateral aberto), fecha o menu e tenta de novo. */
  async function select(item) {
    item.focus();
    if (hasFocus(item)) return true;
    if (document.activeElement?.closest('ytlr-guide-response,ytlr-guide-entry-renderer')) tapKey('ArrowRight');
    for (let i = 0; i < 4; i++) {
      await wait(150);
      if (!item.isConnected) return false;
      item.focus();
      if (hasFocus(item)) return true;
    }
    return false;
  }

  function release() {
    if (!press) return;
    const p = press;
    press = null;
    clearInterval(p.timer);
    if (p.down) send('key', { key: 'Enter', phase: 'up' });
  }

  async function pressItem(item) {
    release();
    const p = press = { down: false, timer: 0 };
    const ok = await select(item);
    if (!ok) { if (press === p) press = null; return; } // nunca ativar um item diferente do clicado
    if (press !== p) { tapKey('Enter'); return; }       // o botão já foi solto durante a espera
    p.down = true;
    send('key', { key: 'Enter', phase: 'down' });
    const start = performance.now();
    p.timer = setInterval(() => {
      if (performance.now() - start > REPEAT_DELAY) send('key', { key: 'Enter', phase: 'repeat' });
    }, REPEAT_EVERY);
  }

  for (const type of ['pointerdown', 'pointerup', 'mousedown', 'mouseup', 'click', 'auxclick', 'contextmenu'])
    window.addEventListener(type, (e) => {
      if (!e.isTrusted) return;
      const act = e.target.closest?.('[data-telona-act]')?.dataset.telonaAct;
      if (act) { stop(e); if (type === 'click') ACTIONS[act](); return; }
      if (type === 'mouseup' && e.button === 0 && press) { stop(e); release(); return; }
      if (panel) { stop(e); if (type === 'click' && e.target === panel) closePanel(); return; }
      // Botão direito e botão "voltar" do mouse. Sem isso o navegador sairia da página.
      if (type === 'contextmenu') { stop(e); return; }
      if (e.button > 0) { stop(e); if (type === 'mousedown' && (e.button === 2 || e.button === 3)) tapKey('Escape'); return; }
      const item = itemAt(e);
      if (!item) return; // vídeo e barra de progresso: o YouTube já trata o clique
      stop(e);
      if (type === 'mousedown') pressItem(item);
    }, true);
  window.addEventListener('blur', (e) => { if (e.target === window) release(); }, true);

  // A roda vertical já move a seleção; Shift + roda (ou roda lateral) percorre a fileira.
  window.addEventListener('wheel', (e) => {
    if (panel) { stop(e); return; }
    setHover(null);
    const dx = e.shiftKey && !e.deltaX ? e.deltaY : e.deltaX;
    if (Math.abs(dx) <= Math.abs(e.shiftKey ? 0 : e.deltaY)) return;
    stop(e);
    if (e.timeStamp - lastWheel < 90) return;
    lastWheel = e.timeStamp;
    tapKey(dx > 0 ? 'ArrowRight' : 'ArrowLeft');
  }, { capture: true, passive: false });
})();
