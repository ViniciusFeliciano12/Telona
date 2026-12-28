(() => {
  if (window.top !== window || !window.chrome?.webview) return;
  const config = "__CONFIG__";
  const tr = (pt, en) => (config.portuguese ? pt : en);
  const webview = window.chrome.webview;
  const send = (type, extra) => webview.postMessage({ type, ...extra });

  // --- Controle -----------------------------------------------------------
  // Lemos o controle aqui (Xbox, DualShock, DualSense...) e escondemos da página,
  // para que um mesmo botão nunca seja tratado duas vezes.
  const readPads = navigator.getGamepads.bind(navigator);
  Navigator.prototype.getGamepads = () => [];
  for (const ev of ['gamepadconnected', 'gamepaddisconnected'])
    window.addEventListener(ev, (e) => {
      e.stopImmediatePropagation();
      toast(ev === 'gamepadconnected' ? tr('Controle conectado · Start mostra a ajuda', 'Controller connected · Start opens help') : tr('Controle desconectado', 'Controller disconnected'));
    }, true);

  const DEADZONE = 0.5, REPEAT_DELAY = 420, REPEAT_EVERY = 110;
  const key = (k) => ({ key: k });
  // Índices do "standard gamepad" (nomes do Xbox).
  const BUTTONS = {
    0: key('Enter'),             // A / X
    1: key('Escape'),            // B / Círculo
    2: key('MediaPlayPause'),    // X / Quadrado
    3: { action: 'share' },      // Y / Triângulo
    4: key('MediaRewind'),       // LB / L1
    5: key('MediaFastForward'),  // RB / R1
    6: { action: 'volumeDown', repeat: true }, // LT / L2
    7: { action: 'volumeUp', repeat: true },   // RT / R2
    8: { action: 'fullscreen' }, // View / Share
    9: { action: 'panel' },      // Menu / Options
    12: key('ArrowUp'), 13: key('ArrowDown'), 14: key('ArrowLeft'), 15: key('ArrowRight'),
  };

  const held = new Map(); // botão -> instante da próxima repetição
  const sent = new Set();  // botões cuja tecla a página recebeu e ainda não soltou

  function pressed() {
    const now = new Set();
    if (!document.hasFocus()) return now;
    for (const pad of readPads()) {
      if (!pad?.connected) continue;
      for (const i in BUTTONS) if (pad.buttons[i]?.pressed || pad.buttons[i]?.value > DEADZONE) now.add(+i);
      const [x = 0, y = 0] = pad.axes;
      // Só o eixo dominante conta, para diagonais não dispararem duas direções.
      if (Math.max(Math.abs(x), Math.abs(y)) > DEADZONE)
        now.add(Math.abs(x) > Math.abs(y) ? (x < 0 ? 14 : 15) : (y < 0 ? 12 : 13));
    }
    return now;
  }

  function fire(i, phase) {
    const b = BUTTONS[i];
    if (panel && phase !== 'up') {
      if (phase === 'down' && (i === 1 || i === 9 || (i === 3 && panel === sharePanel))) closePanel();
      else if (phase === 'down' && i === 2 && panel !== sharePanel) send('exit');
      else if (phase === 'down' && i === 3 && updatesReady()) send('checkUpdate');
      else if (phase === 'down' && i === 4 && updatesReady()) send('autoUpdate');
      else if (phase === 'down' && i === 5 && phoneBlocked()) send('allowPhone');
      return;
    }
    if (b.key) {
      if (phase === 'up' ? !sent.delete(i) : phase === 'repeat' && !sent.has(i)) return;
      if (phase !== 'up') sent.add(i);
      send('key', { key: b.key, phase });
    }
    else if (phase === 'up' || (phase === 'repeat' && !b.repeat)) return;
    else if (b.action === 'panel') togglePanel();
    else if (b.action === 'share') share();
    else send(b.action);
  }

  setInterval(() => {
    const now = performance.now(), down = pressed();
    for (const i of [...held.keys()]) if (!down.has(i)) { held.delete(i); fire(i, 'up'); }
    for (const i of down) {
      if (!held.has(i)) { held.set(i, now + REPEAT_DELAY); fire(i, 'down'); }
      else if (now >= held.get(i)) { held.set(i, now + REPEAT_EVERY); fire(i, 'repeat'); }
    }
  }, 16);

  // --- Painel de ajuda e avisos ------------------------------------------
  // Só createElement/textContent: a página exige Trusted Types para innerHTML.
  const el = (tag, style, ...children) => {
    const n = document.createElement(tag);
    n.style.cssText = style;
    n.append(...children);
    return n;
  };
  const FONT = 'font-family:"Segoe UI",sans-serif;color:#f1f1f1;';
  let panel = null, sharePanel = null, linksBox = null, updatesBox = null, phoneBox = null, toastEl = null;

  function toast(text) {
    if (!document.body) return;
    toastEl?.remove();
    const t = toastEl = el('div', FONT + 'position:fixed;z-index:2147483647;' + (panel ? 'top:1.5vh' : 'bottom:5vh') + ';left:50%;transform:translateX(-50%);' +
      'background:#282828;padding:1.6vh 3vh;border-radius:1.2vh;font-size:2.4vh', text);
    document.body.append(t);
    setTimeout(() => t.remove(), 3500);
  }

  function closePanel() { panel?.remove(); panel = sharePanel = linksBox = updatesBox = phoneBox = null; }
  const OVERLAY = FONT + 'position:fixed;inset:0;z-index:2147483646;background:rgba(0,0,0,.8);display:grid;place-content:center;font-size:1.8vh';

  function togglePanel() {
    if (panel) { closePanel(); return; }
    const row = (k, v) => el('div', 'display:flex;gap:1.5vh;padding:.7vh 0',
      el('span', 'width:18vh;flex:none;font-weight:600', k), el('span', 'color:#ccc', v));
    const title = (t) => el('div', 'font-size:3vh;font-weight:600;margin:0 0 1.5vh', t);
    linksBox = el('div', 'display:none');
    updatesBox = el('div', 'display:none');
    phoneBox = el('div', 'color:#ccc;margin:0 0 2vh;line-height:1.5');
    panel = el('div', OVERLAY,
      el('div', 'background:#212121;border-radius:2vh;padding:4vh;display:flex;gap:4vh;max-width:92vw;box-sizing:border-box',
        el('div', '', title(tr('Controle', 'Controller')),
          row(tr('Direcional / analógico', 'D-pad / left stick'), tr('Navegar', 'Navigate')), row('A', tr('Selecionar (segure: opções)', 'Select (hold: options)')), row('B', tr('Voltar', 'Back')),
          row('X', tr('Pausar / reproduzir', 'Play / pause')), row('LB · RB', tr('Retroceder · avançar', 'Rewind · fast-forward')), row('LT · RT', 'Volume'),
          row('Y', tr('Compartilhar o vídeo', 'Share the video')),
          row('View', tr('Tela cheia / janela', 'Full screen / window')), row('Start', tr('Esta ajuda', 'This help'))),
        el('div', '', title(tr('Teclado', 'Keyboard')),
          row(tr('Setas', 'Arrow keys'), tr('Navegar', 'Navigate')), row('Enter', tr('Selecionar (segure: opções)', 'Select (hold: options)')), row('Esc / Backspace', tr('Voltar', 'Back')),
          row(tr('Espaço / K', 'Space / K'), tr('Pausar / reproduzir', 'Play / pause')), row('+ · − · M', tr('Volume · mudo', 'Volume · mute')), row('C', tr('Compartilhar o vídeo', 'Share the video')),
          row('F / F11', tr('Tela cheia / janela', 'Full screen / window')), row('F1', tr('Esta ajuda', 'This help'))),
        el('div', '', title('Mouse'),
          row(tr('Clique', 'Click'), tr('Selecionar (segure: opções)', 'Select (hold: options)')), row(tr('Botão direito', 'Right-click'), tr('Voltar', 'Back')),
          row(tr('Roda', 'Wheel'), tr('Navegar na vertical', 'Move up and down')), row(tr('Shift + roda', 'Shift + wheel'), tr('Percorrer a fileira', 'Move along the row'))),
        el('div', 'width:34vh', title(tr('Celular', 'Phone')),
          phoneBox,
          el('p', 'color:#ccc;margin:0;line-height:1.5',
            tr('Sem depender da rede: aqui, abra Configurações › Vincular com o código da TV; no celular, Transmitir › Vincular com o código da TV.', 'On any network: here, open Settings › Link with TV code; on your phone, Cast › Link with TV code.')))),
      linksBox, updatesBox,
      el('div', 'display:flex;gap:2vh;justify-content:center;margin-top:3vh',
        actButton('panel', tr('Fechar (B / Esc)', 'Close (B / Esc)')), actButton('fullscreen', tr('Tela cheia (View / F11)', 'Full screen (View / F11)')),
        actButton('exit', tr('Sair do Telona (X / F4)', 'Quit Telona (X / F4)'))));
    document.body?.append(panel);
    send('status');
  }

  function fillBox(box, title, text, ...buttons) {
    // Sem mudança, não refazer: o clique que devolve o foco à janela perderia o botão no meio.
    if (box.dataset.state === title + text) return;
    box.dataset.state = title + text;
    box.style.cssText = 'background:#212121;border-radius:2vh;padding:2vh 4vh;margin-top:1.5vh;display:flex;gap:2vh;align-items:center;max-width:92vw;box-sizing:border-box';
    box.replaceChildren(
      el('div', 'flex:1;width:0',
        el('div', 'font-size:2.2vh;font-weight:600;margin-bottom:.6vh', title), el('div', 'color:#ccc;line-height:1.5', text)),
      ...buttons);
  }

  // Links do YouTube no Telona: recurso opcional, que depende do app padrão escolhido no Windows.
  function showLinks({ available, active, browser }) {
    if (!linksBox || !(available || active)) return;
    fillBox(linksBox, tr(`Links do YouTube no Telona (experimental): ${active ? 'ativado' : 'desativado'}`,
      `YouTube links in Telona (experimental): ${active ? 'on' : 'off'}`),
      active
        ? tr(`O Windows entrega ao Telona todos os links. Os que não são de vídeos do YouTube são repassados ao ${browser}.`,
          `Windows sends all links to Telona. Those that are not YouTube videos are passed on to ${browser}.`)
        : tr(`Opcional. O Telona vira o app padrão de todos os links do Windows e repassa ao ${browser} os que não são de vídeos do YouTube.`,
          `Optional. Telona becomes the default app for all Windows links and passes those that are not YouTube videos on to ${browser}.`),
      active ? actButton('restoreBrowser', tr('Restaurar navegador padrão', 'Restore default browser')) : actButton('defaultApp', tr('Ativar nas Configurações do Windows', 'Turn on in Windows Settings')));
  }

  function showPhone(state) {
    if (!phoneBox || phoneBox.dataset.state === state) return;
    phoneBox.dataset.state = state;
    phoneBox.replaceChildren(state === 'on' ? tr(`Na mesma rede, abra o app do YouTube, toque em Transmitir e escolha "${config.deviceName}".`,
        `On the same network, open the YouTube app, tap Cast and choose "${config.deviceName}".`)
      : state === 'failed' ? tr('A descoberta automática não pôde ser iniciada neste PC. Use o código da TV abaixo.', 'Automatic discovery could not start on this PC. Use the TV code below.')
      : tr('Para o celular encontrar este PC, libere o Telona no firewall, só para a rede local. O Windows pede permissão de administrador.', 'To let your phone find this PC, allow Telona through the firewall, for the local network only. Windows asks for administrator permission.'));
    if (state === 'blocked') phoneBox.append(el('div', 'display:flex;margin-top:1vh', actButton('allowPhone', tr('Liberar celular (RB / F7)', 'Allow phone (RB / F7)'))));
  }
  const phoneBlocked = () => phoneBox?.dataset.state === 'blocked';

  function showUpdates({ available, auto, version }) {
    if (!updatesBox || !available) return;
    fillBox(updatesBox, tr(`Atualizações automáticas: ${auto ? 'ativadas' : 'desativadas'}`, `Automatic updates: ${auto ? 'on' : 'off'}`),
      auto ? tr(`Versão ${version}. O Telona procura uma versão nova ao abrir.`, `Version ${version}. Telona checks for a new version when it opens.`)
        : tr(`Versão ${version}. O Telona abre direto, sem procurar versão nova.`, `Version ${version}. Telona opens right away, without checking for a new version.`),
      actButton('checkUpdate', tr('Buscar agora (Y / F5)', 'Check now (Y / F5)')), actButton('autoUpdate', (auto ? tr('Desativar', 'Turn off') : tr('Ativar', 'Turn on')) + ' (LB / F6)'));
  }
  const updatesReady = () => !!updatesBox?.dataset.state;

  // Ao voltar das Configurações do Windows com a ajuda aberta.
  window.addEventListener('focus', (e) => { if (e.target === window && linksBox) send('status'); }, true);

  // --- Compartilhar -------------------------------------------------------
  // O vídeo selecionado (a miniatura traz o identificador) ou, sem seleção, o que está aberto.
  function shareTarget() {
    const tile = document.activeElement?.closest?.('ytlr-tile-renderer');
    const id = tile?.outerHTML.match(/\/vi(?:_webp)?\/([\w-]{11})\//)?.[1];
    if (id) return { video: id };
    const args = new URLSearchParams(location.hash.split('?')[1]);
    const video = args.get('v'), list = args.get('list');
    return video || list ? { video, list } : null;
  }

  function share() {
    const target = shareTarget();
    if (target) send('share', target);
    else toast(tr('Selecione ou abra um vídeo para compartilhar', 'Select or open a video to share'));
  }

  webview.addEventListener('message', ({ data }) => {
    if (data?.type === 'media') { mediaCommand(data); return; }
    if (data?.type === 'status') { showPhone(data.phone); showLinks(data.links); showUpdates(data.updates); return; }
    if (data?.type === 'open') { openLink(data.query); return; }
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
    panel = sharePanel = el('div', OVERLAY,
      el('div', 'background:#212121;border-radius:2vh;padding:4vh 6vh;display:grid;justify-items:center;gap:2vh',
        el('div', 'font-size:3vh;font-weight:600', tr('Compartilhar vídeo', 'Share video')),
        canvas,
        el('div', 'font-size:2.4vh;user-select:text', data.url),
        el('div', 'color:#ccc', data.copied ? tr('Link copiado. Para enviar pelo celular, aponte a câmera para o código.', 'Link copied. To open it on your phone, point the camera at the code.')
          : tr('Não foi possível copiar o link. Aponte a câmera do celular para o código.', 'The link could not be copied. Point your phone camera at the code.')),
        actButton('close', tr('Fechar (B / Esc)', 'Close (B / Esc)'))));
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

  window.addEventListener('keydown', (e) => {
    hideMouse();
    const shortcut = SHORTCUTS[e.key.toLowerCase()];
    if (e.key === 'F11') { if (!e.repeat) send('fullscreen'); }
    else if (e.key === 'F1') togglePanel();
    else if (panel) {
      if (e.key === 'Escape' || e.key === 'Backspace' || (panel === sharePanel && e.key.toLowerCase() === 'c' && !e.repeat)) closePanel();
      else if (e.key === 'F4' && panel !== sharePanel) send('exit');
      else if (e.key === 'F5' && !e.repeat && updatesReady()) send('checkUpdate');
      else if (e.key === 'F6' && !e.repeat && updatesReady()) send('autoUpdate');
      else if (e.key === 'F7' && !e.repeat && phoneBlocked()) send('allowPhone');
    }
    // Na busca, letras e Backspace pertencem ao texto.
    else if (shortcut && !e.ctrlKey && !e.altKey && !e.metaKey && !typing()) shortcut(e);
    else return;
    e.preventDefault();
    e.stopImmediatePropagation();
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
    [data-telona-act]:hover { background: #4d4d4d !important; }
    #telona-bar { transition: opacity .2s; }
    html.telona-idle #telona-bar { opacity: 0; pointer-events: none; }`);
  document.adoptedStyleSheets = [...document.adoptedStyleSheets, css];

  let hovered = null, press = null, bar = null, idleTimer, lastX = -1, lastY = -1, lastWheel = 0, lastReveal = -1000;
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
    const b = el('div', FONT + 'background:#333;padding:1.1vh 2.2vh;border-radius:5vh;font-size:2vh;user-select:none', label);
    b.dataset.telonaAct = act;
    return b;
  };
  const ACTIONS = { panel: togglePanel, close: closePanel, share, defaultApp: () => send('defaultApp'), restoreBrowser: () => send('restoreBrowser'), allowPhone: () => send('allowPhone'), checkUpdate: () => send('checkUpdate'), autoUpdate: () => send('autoUpdate'), fullscreen: () => send('fullscreen'), back: () => tapKey('Escape'), exit: () => send('exit') };

  function showMouse() {
    if (!document.body) return;
    document.documentElement.classList.remove('telona-idle');
    if (!bar?.isConnected) {
      bar = el('div', 'position:fixed;top:2vh;right:2vh;z-index:2147483645;display:flex;gap:1vh',
        actButton('back', tr('Voltar', 'Back')), actButton('share', tr('Compartilhar', 'Share')), actButton('panel', tr('Ajuda', 'Help')), actButton('fullscreen', tr('Tela cheia', 'Full screen')), actButton('exit', tr('Sair', 'Quit')));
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
