(function () {
  'use strict';

  // ---------- constants (mirror of the Android app) ----------
  const DEFAULT_ICON = '⚡';
  const KIND_NONE = 0, KIND_RUN = 1, KIND_HOTKEY = 2, KIND_APP_HOTKEY = 3;
  const MOD_NAMES = ['ctrl', 'alt', 'shift', 'win'];
  const PALETTE = [
    0xFF5865F2, 0xFF6366F1, 0xFF7C3AED, 0xFF8B5CF6,
    0xFFEC4899, 0xFFEF4444, 0xFFF97316, 0xFFF59E0B,
    0xFF10B981, 0xFF14B8A6, 0xFF06B6D4, 0xFF0EA5E9,
    0xFF3B82F6, 0xFF64748B
  ];
  const ICONS = [
    '🎙️', '🎧', '💬', '🔇', '🔊', '🔉', '⏯️', '⏭️', '⏮️', '⏹️',
    '🖥️', '➖', '🔲', '❌', '🔄', '🔒', '🌙', '📁', '📝', '🧮',
    '🌐', '📸', '⌨️', '🚀', '⚡', '🎮', '🎵', '📋', '🔍', '⚙️',
    '💡', '🖱️', '⏻'
  ];

  // 7x7 pixel glyphs keyed by emoji without the variation selector
  const PIXEL_ICONS = {
    '🎙': ['..###..', '..#.#..', '..#.#..', '..###..', '.#####.', '...#...', '..###..'],
    '🎧': ['..###..', '.#...#.', '#.....#', '#.....#', '##...##', '##...##', '##...##'],
    '💬': ['.#####.', '#.....#', '#.#.#.#', '#.....#', '#.###.#', '#######', '.#.....'],
    '🔇': ['..#....', '.##....', '###.#.#', '###..#.', '###.#.#', '.##....', '..#....'],
    '🔊': ['..#....', '.##..#.', '###...#', '###...#', '###...#', '.##..#.', '..#....'],
    '🔉': ['..#....', '.##....', '###..#.', '###..#.', '###..#.', '.##....', '..#....'],
    '⏯': ['#....##', '##...##', '###..##', '####.##', '###..##', '##...##', '#....##'],
    '⏭': ['.#....#', '.##...#', '.###..#', '.####.#', '.###..#', '.##...#', '.#....#'],
    '⏮': ['#....#.', '#...##.', '#..###.', '#.####.', '#..###.', '#...##.', '#....#.'],
    '⏹': ['.......', '.#####.', '.#####.', '.#####.', '.#####.', '.#####.', '.......'],
    '🖥': ['#######', '#.....#', '#.....#', '#.....#', '#######', '..###..', '.#####.'],
    '➖': ['.......', '.......', '.......', '.#####.', '.......', '.......', '.......'],
    '🔲': ['.#####.', '#.....#', '#.###.#', '#.#.#.#', '#.###.#', '#.....#', '.#####.'],
    '❌': ['##...##', '###.###', '.##.##.', '...#...', '.##.##.', '###.###', '##...##'],
    '🔄': ['..###.#', '.#...#.', '#......', '#.....#', '......#', '.#...#.', '#.###..'],
    '🔒': ['..###..', '.#...#.', '.#...#.', '#######', '#..#..#', '#..#..#', '#######'],
    '🌙': ['..###..', '.##....', '##.....', '##.....', '##.....', '.##....', '..###..'],
    '📁': ['.###...', '#######', '#.....#', '#.....#', '#.....#', '#.....#', '#######'],
    '📝': ['#.#.#.#', '#######', '#.....#', '#.#.#.#', '#.....#', '#.#.#.#', '#######'],
    '🧮': ['#######', '#.....#', '#######', '#.#.#.#', '#.#.#.#', '#.#.#.#', '#######'],
    '🌐': ['..###..', '.#.#.#.', '#..#..#', '#######', '#..#..#', '.#.#.#.', '..###..'],
    '📸': ['..###..', '#######', '#.....#', '#.###.#', '#.#.#.#', '#.###.#', '#######'],
    '⌨': ['#######', '#.#.#.#', '#.#.#.#', '#.....#', '#.#.#.#', '#.###.#', '#######'],
    '🚀': ['...#...', '..###..', '..#.#..', '..###..', '.##.##.', '##...##', '#..#..#'],
    '⚡': ['....###', '...###.', '..###..', '.######', '...###.', '..##...', '.##....'],
    '🎮': ['.......', '.##.##.', '#######', '#.#.#.#', '#######', '.##.##.', '.......'],
    '🎵': ['...####', '...#...', '...#...', '...#...', '.###...', '####...', '####...'],
    '📋': ['..###..', '.#...#.', '#######', '#.....#', '#.###.#', '#.....#', '#######'],
    '🔍': ['.###...', '#...#..', '#...#..', '#...#..', '.###...', '....##.', '.....##'],
    '⚙': ['.#.#.#.', '.#####.', '###.###', '##...##', '###.###', '.#####.', '.#.#.#.'],
    '💡': ['..###..', '.#...#.', '#.....#', '#.....#', '.#...#.', '..###..', '..#.#..'],
    '🖱': ['..###..', '.#...#.', '.#.#.#.', '.#...#.', '.#...#.', '.#...#.', '..###..'],
    '🎯': ['..###..', '.#...#.', '#..#..#', '#.###.#', '#..#..#', '.#...#.', '..###..'],
    '✎': ['.....##', '....###', '...###.', '..###..', '.###...', '###....', '##.....'],
    '✓': ['.......', '......#', '.....##', '##...##', '.##.##.', '..###..', '...#...'],
    '×': ['##...##', '###.###', '.##.##.', '...#...', '.##.##.', '###.###', '##...##'],
    '!': ['..###..', '..###..', '..###..', '..###..', '..###..', '.......', '..###..'],
    '+': ['...#...', '...#...', '...#...', '#######', '...#...', '...#...', '...#...'],
    '✈': ['...#...', '...#...', '..###..', '#######', '..###..', '...#...', '..#.#..'],
    '🎨': ['..###..', '.#.#.#.', '#..#..#', '#.....#', '#.#.#.#', '.#...#.', '..###..'],
    '⏻': ['...#...', '...#...', '..#.#..', '.#...#.', '.#...#.', '.#...#.', '..###..'],
    '🗑': ['..###..', '#######', '.#####.', '.#.#.#.', '.#.#.#.', '.#.#.#.', '..###..']
  };

  const LED_DIGITS = [
    ['01110', '10001', '10001', '10001', '10001', '10001', '01110'],
    ['00100', '01100', '00100', '00100', '00100', '00100', '01110'],
    ['01110', '10001', '00001', '00010', '00100', '01000', '11111'],
    ['01110', '10001', '00001', '00110', '00001', '10001', '01110'],
    ['00010', '00110', '01010', '10010', '11111', '00010', '00010'],
    ['11111', '10000', '11110', '00001', '00001', '10001', '01110'],
    ['01110', '10000', '11110', '10001', '10001', '10001', '01110'],
    ['11111', '00001', '00010', '00100', '01000', '01000', '01000'],
    ['01110', '10001', '10001', '01110', '10001', '10001', '01110'],
    ['01110', '10001', '10001', '01111', '00001', '00001', '01110']
  ];

  const KEY_NAMES = [];
  const KEY_LABELS = [];
  (function buildKeys() {
    for (let c = 65; c <= 90; c++) { KEY_NAMES.push(String.fromCharCode(c)); KEY_LABELS.push(String.fromCharCode(c)); }
    for (let c = 48; c <= 57; c++) { KEY_NAMES.push(String.fromCharCode(c)); KEY_LABELS.push(String.fromCharCode(c)); }
    for (let i = 1; i <= 12; i++) { KEY_NAMES.push('F' + i); KEY_LABELS.push('F' + i); }
    const rest = [
      ['TAB', 'Tab'], ['ENTER', 'Enter'], ['ESC', 'Esc'], ['SPACE', 'Пробел'],
      ['BACKSPACE', 'Backspace'], ['DELETE', 'Delete'], ['HOME', 'Home'], ['END', 'End'],
      ['PGUP', 'Page Up'], ['PGDN', 'Page Down'], ['UP', '↑'], ['DOWN', '↓'],
      ['LEFT', '←'], ['RIGHT', '→'], ['PRINTSCREEN', 'Print Screen'], ['PAUSE', 'Pause']
    ];
    rest.forEach(function (pair) { KEY_NAMES.push(pair[0]); KEY_LABELS.push(pair[1]); });
  })();

  const SPECS = [
    { id: 'discord_mute', title: 'Микрофон Discord (вкл/выкл)', action: 'discord_mute', params: {}, defaultLabel: 'Микрофон', defaultIcon: '🎙️', defaultColor: 0xFF5865F2, paramKind: KIND_NONE,
      hint: 'Отправляет в Discord сочетание Ctrl+Shift+M. Если в Discord горячие клавиши изменены или отключены, создайте свою комбинацию.' },
    { id: 'discord_deafen', title: 'Звук Discord (вкл/выкл)', action: 'discord_deafen', params: {}, defaultLabel: 'Звук Discord', defaultIcon: '🎧', defaultColor: 0xFF6366F1, paramKind: KIND_NONE,
      hint: 'Отправляет Ctrl+Shift+D — Discord переключает режим «Не слышу».' },
    { id: 'discord_focus', title: 'Окно Discord', action: 'discord_focus', params: {}, defaultLabel: 'Discord', defaultIcon: '💬', defaultColor: 0xFF7C3AED, paramKind: KIND_NONE,
      hint: 'Переключается на окно Discord. Если Discord не запущен — запускает его.' },
    { id: 'window_minimize', title: 'Свернуть активное окно', action: 'window_minimize', params: {}, defaultLabel: 'Свернуть окно', defaultIcon: '➖', defaultColor: 0xFF64748B, paramKind: KIND_NONE,
      hint: 'Сворачивает окно, которое сейчас активно на компьютере.' },
    { id: 'window_maximize', title: 'Развернуть / восстановить окно', action: 'window_maximize', params: {}, defaultLabel: 'Размер окна', defaultIcon: '🔲', defaultColor: 0xFF06B6D4, paramKind: KIND_NONE,
      hint: 'Разворачивает активное окно на весь экран или возвращает прежний размер.' },
    { id: 'window_close', title: 'Закрыть активное окно', action: 'window_close', params: {}, defaultLabel: 'Закрыть окно', defaultIcon: '❌', defaultColor: 0xFFEF4444, paramKind: KIND_NONE,
      hint: 'Аккуратно закрывает активное окно — как нажатие на крестик.' },
    { id: 'show_desktop', title: 'Показать рабочий стол', action: 'show_desktop', params: {}, defaultLabel: 'Рабочий стол', defaultIcon: '🖥️', defaultColor: 0xFF3B82F6, paramKind: KIND_NONE,
      hint: 'Сворачивает все окна и показывает рабочий стол. Повторное нажатие возвращает окна.' },
    { id: 'task_switch', title: 'Переключить окно (Alt+Tab)', action: 'task_switch', params: {}, defaultLabel: 'Alt+Tab', defaultIcon: '🔄', defaultColor: 0xFF8B5CF6, paramKind: KIND_NONE,
      hint: 'Переключает фокус на следующее окно на компьютере.' },
    { id: 'run', title: 'Запустить программу или файл', action: 'run', params: {}, defaultLabel: 'Программа', defaultIcon: '🚀', defaultColor: 0xFF3B82F6, paramKind: KIND_RUN,
      hint: 'Например: notepad.exe, C:\\Games\\game.exe или https://ya.ru. Поле «Окно для фокуса» помогает переключаться на уже открытое приложение.' },
    { id: 'explorer', title: 'Открыть проводник', action: 'explorer', params: {}, defaultLabel: 'Проводник', defaultIcon: '📁', defaultColor: 0xFFF97316, paramKind: KIND_NONE,
      hint: 'Открывает Проводник Windows.' },
    { id: 'media_play_pause', title: 'Медиа: Play / Пауза', action: 'media', params: { command: 'play_pause' }, defaultLabel: 'Play / Пауза', defaultIcon: '⏯️', defaultColor: 0xFF10B981, paramKind: KIND_NONE,
      hint: 'Работает с активным медиаплеером или браузером.' },
    { id: 'media_next', title: 'Медиа: следующий трек', action: 'media', params: { command: 'next' }, defaultLabel: 'Следующий трек', defaultIcon: '⏭️', defaultColor: 0xFF10B981, paramKind: KIND_NONE,
      hint: 'Переключает на следующий трек.' },
    { id: 'media_prev', title: 'Медиа: предыдущий трек', action: 'media', params: { command: 'prev' }, defaultLabel: 'Предыдущий трек', defaultIcon: '⏮️', defaultColor: 0xFF10B981, paramKind: KIND_NONE,
      hint: 'Переключает на предыдущий трек.' },
    { id: 'volume', title: 'Громкость (свайп влево / вправо)', action: 'volume', params: {}, defaultLabel: 'Громкость', defaultIcon: '🔊', defaultColor: 0xFF14B8A6, paramKind: KIND_NONE,
      hint: 'Свайп вправо — громче, влево — тише. Короткое нажатие — выключить или включить звук.' },
    { id: 'media_mute', title: 'Выключить звук системы', action: 'media', params: { command: 'mute' }, defaultLabel: 'Без звука', defaultIcon: '🔇', defaultColor: 0xFF64748B, paramKind: KIND_NONE,
      hint: 'Включает и выключает звук системы.' },
    { id: 'lock', title: 'Заблокировать компьютер', action: 'lock', params: {}, defaultLabel: 'Блокировка', defaultIcon: '🔒', defaultColor: 0xFFF59E0B, paramKind: KIND_NONE,
      hint: 'Блокирует сеанс Windows — как Win+L.' },
    { id: 'screenshot', title: 'Скриншот (Win+Shift+S)', action: 'hotkey', params: { mods: 'win,shift', key: 'S' }, defaultLabel: 'Скриншот', defaultIcon: '📸', defaultColor: 0xFFEC4899, paramKind: KIND_NONE,
      hint: 'Открывает «Ножницы» Windows для выделения области экрана.' },
    { id: 'hotkey', title: 'Своя комбинация клавиш', action: 'hotkey', params: {}, defaultLabel: 'Комбинация', defaultIcon: '⌨️', defaultColor: 0xFF64748B, paramKind: KIND_HOTKEY,
      hint: 'Клавиши отправляются активному окну на компьютере. Например, Ctrl+Shift+M или Win+D.' },
    { id: 'app_hotkey', title: 'Клавиша для программы', action: 'app_hotkey', params: {}, defaultLabel: 'Клавиша для программы', defaultIcon: '🎯', defaultColor: 0xFF0EA5E9, paramKind: KIND_APP_HOTKEY,
      hint: 'Сервер переключится на окно выбранной программы, отправит ей сочетание клавиш и вернёт фокус обратно. Например, Photoshop.exe + Ctrl+S.' }
  ];

  const STORE_TOKEN = 'pcdeck.web.token';
  const STORE_PC = 'pcdeck.web.pcName';
  const STORE_BUTTONS = 'pcdeck.web.buttons';
  const STORE_CLIENT = 'pcdeck.web.clientId';
  const STORE_ORDER = 'pcdeck.web.order';
  const STORE_THEME = 'pcdeck.web.theme';
  const STORE_TILE_SIZE = 'pcdeck.web.tileSize';
  const STORE_VOL_MIGRATED = 'pcdeck.web.volMigrated';
  const STORE_VOLUME = 'pcdeck.web.volume';
  const STORE_PROFILES = 'pcdeck.web.profiles';
  const MAX_PROFILE_NAME = 24;
  const DEFAULT_PROFILE_NAME = 'Основной';
  const SPEAKER_ICONS = ['🔇', '🔉', '🔊'];

  // ---------- tiny helpers ----------
  const $ = function (id) { return document.getElementById(id); };
  const LS = {
    get: function (k, d) { try { const v = localStorage.getItem(k); return v == null ? d : v; } catch (e) { return d; } },
    set: function (k, v) { try { localStorage.setItem(k, v); } catch (e) {} }
  };
  function normalizeTileSize(v) {
    const n = Number(v);
    if (!isFinite(n)) return 1;
    return Math.max(0, Math.min(2, Math.round(n)));
  }
  let tileSize = normalizeTileSize(LS.get(STORE_TILE_SIZE, '1'));
  function uid() {
    try { if (window.crypto && crypto.randomUUID) return crypto.randomUUID(); } catch (e) {}
    return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) {
      const r = (Math.random() * 16) | 0;
      const v = c === 'x' ? r : ((r & 3) | 8);
      return v.toString(16);
    });
  }
  function rgbParts(n) { n = n >>> 0; return [(n >>> 16) & 255, (n >>> 8) & 255, n & 255]; }
  function hexColor(n) { n = n >>> 0; return '#' + ('000000' + (n & 0xFFFFFF).toString(16)).slice(-6); }
  const SVG_NS = 'http://www.w3.org/2000/svg';
  function tileAccentStyle(el, color) {
    if (!el) return;
    const p = rgbParts(color);
    el.style.setProperty('--tint', 'rgba(' + p[0] + ',' + p[1] + ',' + p[2] + ',0.22)');
    el.style.setProperty('--tint-dot', hexColor(color));
  }
  function pixelRows(icon) { return PIXEL_ICONS[String(icon || '').replace(/\uFE0F/g, '')] || null; }
  function makePixelIcon(icon) {
    const rows = pixelRows(icon);
    if (!rows) {
      const s = document.createElement('span');
      s.className = 'px-fallback';
      s.textContent = icon || DEFAULT_ICON;
      return s;
    }
    const svg = document.createElementNS(SVG_NS, 'svg');
    svg.setAttribute('viewBox', '0 0 7 7');
    svg.setAttribute('class', 'px-icon');
    svg.setAttribute('aria-hidden', 'true');
    svg.setAttribute('shape-rendering', 'crispEdges');
    let d = '';
    for (let r = 0; r < 7; r++) {
      for (let c = 0; c < 7; c++) {
        if (rows[r].charAt(c) === '#') d += 'M' + c + ',' + r + 'h1v1h-1z';
      }
    }
    const path = document.createElementNS(SVG_NS, 'path');
    path.setAttribute('fill', 'currentColor');
    path.setAttribute('d', d);
    svg.appendChild(path);
    return svg;
  }
  function renderPixelInto(el, icon) {
    if (!el) return;
    el.textContent = '';
    el.appendChild(makePixelIcon(icon));
  }
  function renderLedCode(box, text) {
    if (!box) return;
    const digits = String(text || '').replace(/\D/g, '').slice(0, 6);
    box.textContent = '';
    for (let i = 0; i < 6; i++) {
      const svg = document.createElementNS(SVG_NS, 'svg');
      svg.setAttribute('viewBox', '0 0 5 7');
      svg.setAttribute('class', 'led-digit' + (i < digits.length ? ' on' : ''));
      svg.setAttribute('aria-hidden', 'true');
      const pat = i < digits.length ? LED_DIGITS[Number(digits.charAt(i))] : null;
      for (let r = 0; r < 7; r++) {
        for (let c = 0; c < 5; c++) {
          const live = !!pat && pat[r].charAt(c) === '1';
          const dot = document.createElementNS(SVG_NS, 'circle');
          dot.setAttribute('cx', String(c + 0.5));
          dot.setAttribute('cy', String(r + 0.5));
          dot.setAttribute('r', live ? '0.37' : (pat ? '0.12' : '0.17'));
          dot.style.fill = live ? 'var(--bright)' : (pat ? 'rgba(255,255,255,0.11)' : 'rgba(255,255,255,0.14)');
          svg.appendChild(dot);
        }
      }
      box.appendChild(svg);
    }
  }
  function vibrate(ms) { try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) {} }
  function deviceName() {
    const ua = navigator.userAgent || '';
    let dev = 'Браузер';
    if (/iPhone/i.test(ua) || /iPod/i.test(ua)) dev = 'iPhone';
    else if (/iPad/i.test(ua)) dev = 'iPad';
    else if (/Android/i.test(ua)) dev = 'Android';
    else if (/Macintosh/i.test(ua)) dev = 'Mac';
    else if (/Windows/i.test(ua)) dev = 'Windows';
    let br = '';
    if (/EdgiOS|Edg\//i.test(ua)) br = 'Edge';
    else if (/CriOS|Chrome\//i.test(ua)) br = 'Chrome';
    else if (/FxiOS|Firefox\//i.test(ua)) br = 'Firefox';
    else if (/Safari\//i.test(ua)) br = 'Safari';
    return br ? dev + ' · ' + br : dev;
  }

  // ---------- DOM refs ----------
  const app = $('app');
  const statusDot = $('statusDot');
  const statusText = $('statusText');
  const btnEdit = $('btnEdit');
  const icoEdit = $('icoEdit');
  const icoCheck = $('icoCheck');
  const btnSettings = $('btnSettings');
  const offlineBanner = $('offlineBanner');
  const offlineBannerText = $('offlineBannerText');
  const modeBanner = $('modeBanner');
  const scrollEl = $('scroll');
  const grid = $('grid');

  const connectOverlay = $('connectOverlay');
  const btnConnectClose = $('btnConnectClose');
  const etCode = $('etCode');
  const codeLed = $('codeLed');
  const connectError = $('connectError');
  const btnConnectCancel = $('btnConnectCancel');
  const btnConnectSubmit = $('btnConnectSubmit');

  const powerOverlay = $('powerOverlay');
  const powerTitle = $('powerTitle');
  const powerDesc = $('powerDesc');
  const powerNote = $('powerNote');
  const btnPowerClose = $('btnPowerClose');
  const btnPowerCancel = $('btnPowerCancel');
  const btnPowerConfirm = $('btnPowerConfirm');

  const settingsOverlay = $('settingsOverlay');
  const btnSettingsClose = $('btnSettingsClose');
  const themeList = $('themeList');
  const sizeRow = $('sizeRow');
  const btnOpenConnect = $('btnOpenConnect');
  const connectHint = $('connectHint');
  const btnOpenProfiles = $('btnOpenProfiles');
  const profilesHint = $('profilesHint');
  const profileChips = $('profileChips');
  const btnProfileAdd = $('btnProfileAdd');
  const profilesOverlay = $('profilesOverlay');
  const profilesList = $('profilesList');
  const btnProfilesClose = $('btnProfilesClose');
  const btnProfilesDone = $('btnProfilesDone');
  const btnProfileNew = $('btnProfileNew');
  const profileEditOverlay = $('profileEditOverlay');
  const profileEditTitle = $('profileEditTitle');
  const etProfileName = $('etProfileName');
  const profileEditError = $('profileEditError');
  const profileSourceSection = $('profileSourceSection');
  const btnSourceEmpty = $('btnSourceEmpty');
  const btnSourceCopy = $('btnSourceCopy');
  const btnProfileCancel = $('btnProfileCancel');
  const btnProfileSave = $('btnProfileSave');

  const editorOverlay = $('editorOverlay');
  const editorTitle = $('editorTitle');
  const editorBody = $('editorBody');
  const preview = $('preview');
  const previewIcon = $('previewIcon');
  const previewLabel = $('previewLabel');
  const etLabel = $('etLabel');
  const iconRow = $('iconRow');
  const colorRow = $('colorRow');
  const editorAction = $('editorAction');
  const selAction = $('selAction');
  const paramsRun = $('paramsRun');
  const etTarget = $('etTarget');
  const etWindow = $('etWindow');
  const paramsAppHotkey = $('paramsAppHotkey');
  const etAppWindow = $('etAppWindow');
  const paramsHotkey = $('paramsHotkey');
  const modRow = $('modRow');
  const selKey = $('selKey');
  const actionHint = $('actionHint');
  const btnDelete = $('btnDelete');
  const btnCancel = $('btnCancel');
  const btnSave = $('btnSave');
  const toastEl = $('toast');

  // ---------- connection state ----------
  let token = LS.get(STORE_TOKEN, '');
  let pcName = LS.get(STORE_PC, '');
  let clientId = LS.get(STORE_CLIENT, '');
  if (!clientId) { clientId = uid(); LS.set(STORE_CLIENT, clientId); }
  const device = deviceName();
  let connState = 'offline';
  let authDialogShown = false;
  let pingInFlight = false;
  let qrConnecting = false;

  async function api(path, payload, timeoutMs) {
    const ctrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
    let timer = null;
    if (ctrl) timer = setTimeout(function () { ctrl.abort(); }, timeoutMs || 8000);
    try {
      const res = await fetch(path, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
        cache: 'no-store',
        signal: ctrl ? ctrl.signal : undefined
      });
      if (!res.ok) throw new Error('HTTP ' + res.status);
      return await res.json();
    } finally {
      if (timer) clearTimeout(timer);
    }
  }

  function setState(st, detail) {
    const wasOnline = connState === 'online';
    connState = st;
    app.className = 'app state-' + st;
    statusDot.className = 'dot dot-' + st;
    if (st === 'online') {
      const pc = detail != null ? detail : pcName;
      statusText.textContent = pc ? 'Онлайн · ' + pc : 'Онлайн';
      offlineBanner.hidden = true;
      if (pc) { pcName = pc; LS.set(STORE_PC, pcName); }
      authDialogShown = false;
      if (!wasOnline) setTimeout(requestVolumeGet, 0);
    } else if (st === 'connecting') {
      statusText.textContent = 'Подключение…';
      offlineBanner.hidden = true;
    } else if (st === 'error') {
      statusText.textContent = 'Неверный код подключения';
      offlineBannerText.textContent = 'Неверный код — нажмите, чтобы исправить';
      offlineBanner.hidden = false;
      if (!authDialogShown) {
        authDialogShown = true;
        openConnectSheet(detail && detail.length ? detail : 'Неверный код подключения');
      }
    } else {
      if (!token) {
        statusText.textContent = 'Не подключено';
        offlineBannerText.textContent = 'Подключите ПК — нажмите, чтобы настроить';
      } else {
        statusText.textContent = 'Не в сети';
        offlineBannerText.textContent = 'ПК не в сети — нажмите, чтобы подключиться';
      }
      offlineBanner.hidden = false;
      authDialogShown = false;
    }
    updateConnectHint();
    layoutDeckGrid();
  }

  function updateConnectHint() {
    if (!connectHint) return;
    const st = statusText ? statusText.textContent : '';
    connectHint.textContent = st ? st + ' · изменить код и адрес' : 'Код, адрес сервера и поиск в сети';
  }

  async function checkConnection(showConnecting) {
    if (qrConnecting) return;
    if (!token) { setState('offline'); return; }
    if (pingInFlight) return;
    pingInFlight = true;
    if (showConnecting) setState('connecting');
    try {
      const r = await api('/api/ping', { token: token, clientId: clientId, device: device }, 5000);
      if (r && r.ok) {
        if (r.pc) pcName = r.pc;
        if (r.theme) applyTheme(r.theme);
        applyServerButtons(r.programs);
        setState('online', pcName);
        requestVolumeGet();
      } else if (r && r.error && r.error.indexOf('много попыток') >= 0) {
        if (connState !== 'online') setState('offline');
      } else {
        setState('error', (r && r.error) || 'Неверный код подключения');
      }
    } catch (e) {
      if (connState !== 'error') setState('offline');
    } finally {
      pingInFlight = false;
    }
  }

  function pingTick() {
    if (!document.hidden) checkConnection(false);
    setTimeout(pingTick, 5000);
  }

  // ---------- sheets ----------
  function openSheet(overlay) {
    if (overlay._hideTimer) { clearTimeout(overlay._hideTimer); overlay._hideTimer = null; }
    overlay.hidden = false;
    void overlay.offsetWidth;
    overlay.classList.add('show');
  }

  function closeSheet(overlay) {
    overlay.classList.remove('show');
    if (overlay._hideTimer) clearTimeout(overlay._hideTimer);
    overlay._hideTimer = setTimeout(function () {
      overlay.hidden = true;
      overlay._hideTimer = null;
    }, 260);
  }

  function bindSheetHandle(overlay, onClose) {
    const sheet = overlay.querySelector('.sheet');
    const handle = overlay.querySelector('.sheet-handle');
    if (!sheet || !handle) return;
    let st = null;

    function clearInline() {
      sheet.style.transition = '';
      sheet.style.transform = '';
    }

    function snapBack() {
      sheet.style.transition = 'transform 0.18s cubic-bezier(0.22, 0.9, 0.3, 1)';
      sheet.style.transform = 'translateY(0px)';
      if (sheet._snapTimer) clearTimeout(sheet._snapTimer);
      sheet._snapTimer = setTimeout(function () {
        sheet._snapTimer = null;
        if (!st) clearInline();
      }, 200);
    }

    handle.addEventListener('pointerdown', function (ev) {
      if (ev.pointerType === 'mouse' && ev.button !== 0) return;
      if (overlay.hidden || !overlay.classList.contains('show')) return;
      if (st) return;
      if (sheet._snapTimer) { clearTimeout(sheet._snapTimer); sheet._snapTimer = null; }
      st = {
        id: ev.pointerId,
        startX: ev.clientX,
        startY: ev.clientY,
        lastY: ev.clientY,
        lastT: ev.timeStamp || performance.now(),
        vy: 0,
        dragging: false,
        height: sheet.getBoundingClientRect().height
      };
      try { handle.setPointerCapture(ev.pointerId); } catch (e) {}
      ev.preventDefault();
    });

    handle.addEventListener('pointermove', function (ev) {
      if (!st || ev.pointerId !== st.id) return;
      const dy = ev.clientY - st.startY;
      const dx = ev.clientX - st.startX;
      const now = ev.timeStamp || performance.now();
      const dt = Math.max(1, now - st.lastT);
      st.vy = (ev.clientY - st.lastY) / dt;
      st.lastY = ev.clientY;
      st.lastT = now;
      if (!st.dragging && dy > 4 && dy > Math.abs(dx)) {
        st.dragging = true;
        sheet.classList.add('dragging');
        sheet.style.transition = 'none';
        overlay.classList.add('dragging');
      }
      if (st.dragging) {
        sheet.style.transform = 'translateY(' + Math.max(0, dy) + 'px)';
      }
      ev.preventDefault();
    });

    function endDrag(ev, canceled) {
      if (!st || (ev && ev.pointerId !== st.id)) return;
      const s = st;
      st = null;
      try { handle.releasePointerCapture(s.id); } catch (e) {}
      sheet.classList.remove('dragging');
      overlay.classList.remove('dragging');
      if (!s.dragging) {
        clearInline();
        const dx = ev ? ev.clientX - s.startX : 0;
        const dy = ev ? ev.clientY - s.startY : 0;
        if (!canceled && Math.abs(dy) <= 5 && Math.abs(dx) <= 5) onClose();
        return;
      }
      const dy = ev ? ev.clientY - s.startY : 0;
      const threshold = Math.min(130, Math.max(64, s.height * 0.18));
      const fling = s.vy > 0.55 && dy > 8;
      if (canceled || (dy < threshold && !fling)) {
        snapBack();
      } else {
        clearInline();
        onClose();
      }
    }

    handle.addEventListener('pointerup', function (ev) { endDrag(ev, false); });
    handle.addEventListener('pointercancel', function (ev) { endDrag(ev, true); });
    handle.addEventListener('lostpointercapture', function (ev) {
      if (st && ev.pointerId === st.id) endDrag(ev, true);
    });
  }

  function showConnectError(msg) {
    if (!msg) {
      connectError.textContent = '';
      connectError.hidden = true;
    } else {
      connectError.textContent = msg;
      connectError.hidden = false;
    }
  }

  function openConnectSheet(error) {
    showConnectError(error || '');
    etCode.value = token || '';
    renderLedCode(codeLed, etCode.value);
    openSheet(connectOverlay);
  }

  async function submitConnect() {
    const code = etCode.value.replace(/\D/g, '').trim();
    if (code.length < 4) {
      showConnectError('Введите код подключения из окна программы на компьютере.');
      return;
    }
    showConnectError('');
    btnConnectSubmit.disabled = true;
    try {
      const r = await api('/api/auth', { token: code, clientId: clientId, device: device }, 8000);
      if (r && r.ok) {
        token = code;
        LS.set(STORE_TOKEN, token);
        if (r.pc) { pcName = r.pc; LS.set(STORE_PC, pcName); }
        if (r.theme) applyTheme(r.theme);
        applyServerButtons(r.programs);
        closeSheet(connectOverlay);
        setState('online', pcName);
      } else {
        showConnectError((r && r.error) || 'Неверный код подключения');
      }
    } catch (e) {
      showConnectError('Нет связи с ПК. Проверьте, что PC Deck Server запущен на компьютере.');
    } finally {
      btnConnectSubmit.disabled = false;
    }
  }

  function takeHashCode() {
    let raw = '';
    try { raw = (location.hash || '').slice(1); } catch (e) { raw = ''; }
    if (!raw) return '';
    try { history.replaceState(null, '', location.pathname + location.search); } catch (e) {}
    let code = '';
    try { code = decodeURIComponent(raw); } catch (e) { code = raw; }
    return code.replace(/[^0-9A-Za-z_-]/g, '');
  }

  async function autoConnect(code) {
    qrConnecting = true;
    setState('connecting');
    try {
      const r = await api('/api/auth', { token: code, clientId: clientId, device: device }, 8000);
      if (r && r.ok) {
        token = code;
        LS.set(STORE_TOKEN, token);
        if (r.pc) { pcName = r.pc; LS.set(STORE_PC, pcName); }
        if (r.theme) applyTheme(r.theme);
        applyServerButtons(r.programs);
        setState('online', pcName);
        toast('Подключено · ' + (pcName || 'ПК'));
      } else {
        const msg = (r && r.error) || 'Неверный код подключения';
        setState('offline');
        openConnectSheet(msg);
        etCode.value = code;
        renderLedCode(codeLed, code);
      }
    } catch (e) {
      setState('offline');
      openConnectSheet('Нет связи с ПК. Проверьте, что PC Deck Server запущен на компьютере.');
      etCode.value = code;
      renderLedCode(codeLed, code);
    } finally {
      qrConnecting = false;
    }
  }

  // ---------- toast ----------
  let toastTimer = null;
  function toast(msg) {
    toastEl.textContent = msg;
    toastEl.hidden = false;
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toastEl.hidden = true; }, 2400);
  }

  // ---------- buttons storage ----------
  function mk(label, icon, color, specId, action, params) {
    return { id: uid(), label: label, icon: icon, color: color, specId: specId, action: action, params: params || {} };
  }

  function createDefaults() {
    return [
      mk('Микрофон', '🎙️', 0xFF5865F2, 'discord_mute', 'discord_mute', {}),
      mk('Звук Discord', '🎧', 0xFF6366F1, 'discord_deafen', 'discord_deafen', {}),
      mk('Discord', '💬', 0xFF7C3AED, 'discord_focus', 'discord_focus', {}),
      mk('Свернуть окно', '➖', 0xFF64748B, 'window_minimize', 'window_minimize', {}),
      mk('Размер окна', '🔲', 0xFF06B6D4, 'window_maximize', 'window_maximize', {}),
      mk('Закрыть окно', '❌', 0xFFEF4444, 'window_close', 'window_close', {}),
      mk('Рабочий стол', '🖥️', 0xFF3B82F6, 'show_desktop', 'show_desktop', {}),
      mk('Alt+Tab', '🔄', 0xFF8B5CF6, 'task_switch', 'task_switch', {}),
      mk('Play / Пауза', '⏯️', 0xFF10B981, 'media_play_pause', 'media', { command: 'play_pause' }),
      mk('Громкость', '🔊', 0xFF14B8A6, 'volume', 'volume', {}),
      mk('Блокировка', '🔒', 0xFFF59E0B, 'lock', 'lock', {}),
      mk('Проводник', '📁', 0xFFF97316, 'explorer', 'explorer', {}),
      mk('Калькулятор', '🧮', 0xFFEC4899, 'run', 'run', { target: 'calc.exe' })
    ];
  }

  function normalizeButton(o) {
    o = o || {};
    return {
      id: typeof o.id === 'string' && o.id ? o.id : uid(),
      label: typeof o.label === 'string' ? o.label : '',
      icon: typeof o.icon === 'string' && o.icon ? o.icon : DEFAULT_ICON,
      color: typeof o.color === 'number' ? o.color : 0xFF3B82F6,
      specId: typeof o.specId === 'string' ? o.specId : '',
      action: typeof o.action === 'string' ? o.action : '',
      params: (o.params && typeof o.params === 'object') ? o.params : {}
    };
  }

  let buttons = [];
  function isVolumeButton(b) { return !!b && String(b.action || '').toLowerCase() === 'volume'; }
  function isRemovedButton(b) {
    if (!b) return false;
    const action = String(b.action || '').trim().toLowerCase();
    const spec = String(b.specId || '').trim().toLowerCase();
    return action === 'monitor_off' || spec === 'monitor_off';
  }
  function isOldVolumeButton(b) {
    if (!b) return false;
    if (b.specId === 'media_volume_up' || b.specId === 'media_volume_down') return true;
    if (b.action === 'media' && b.params) {
      const cmd = String(b.params.command || '');
      return cmd === 'volume_up' || cmd === 'volume_down';
    }
    return false;
  }
  function migrateVolumeButtons(list) {
    if (LS.get(STORE_VOL_MIGRATED, '') === '1') return { list: list, changed: false };
    const out = [];
    let firstOld = null;
    let insertAt = -1;
    let hasVolume = false;
    for (let i = 0; i < list.length; i++) {
      const b = list[i];
      if (isOldVolumeButton(b)) {
        if (!firstOld) { firstOld = b; insertAt = out.length; }
        continue;
      }
      if (isVolumeButton(b)) hasVolume = true;
      out.push(b);
    }
    if (firstOld && !hasVolume) {
      out.splice(insertAt, 0, {
        id: firstOld.id,
        label: 'Громкость',
        icon: '🔊',
        color: typeof firstOld.color === 'number' ? firstOld.color : 0xFF14B8A6,
        specId: 'volume',
        action: 'volume',
        params: {}
      });
    } else if (!hasVolume) {
      out.push(mk('Громкость', '🔊', 0xFF14B8A6, 'volume', 'volume', {}));
    }
    LS.set(STORE_VOL_MIGRATED, '1');
    return { list: out, changed: true };
  }
  // ---------- local profiles storage ----------
  let profileState = null;

  function normalizeProfileName(raw) {
    let name = typeof raw === 'string' ? raw.trim() : '';
    if (name.length > MAX_PROFILE_NAME) name = name.slice(0, MAX_PROFILE_NAME).trim();
    return name;
  }

  function copyButton(b) {
    try {
      return normalizeButton(JSON.parse(JSON.stringify(b)));
    } catch (e) {
      return normalizeButton(b);
    }
  }

  function loadLegacyOrder() {
    const raw = LS.get(STORE_ORDER, null);
    if (raw == null) return [];
    try {
      const arr = JSON.parse(raw);
      if (Array.isArray(arr)) {
        return arr.filter(function (x) { return typeof x === 'string' && x.length > 0; });
      }
    } catch (e) {}
    return [];
  }
  function saveLegacyOrder(order) { LS.set(STORE_ORDER, JSON.stringify(order)); }

  function loadLegacyButtons() {
    const raw = LS.get(STORE_BUTTONS, null);
    if (raw == null) {
      const defs = createDefaults();
      LS.set(STORE_BUTTONS, JSON.stringify(defs));
      LS.set(STORE_VOL_MIGRATED, '1');
      return defs;
    }
    try {
      const arr = JSON.parse(raw);
      if (Array.isArray(arr)) {
        const norm = arr.map(normalizeButton);
        const cleaned = [];
        const removedIds = [];
        for (let i = 0; i < norm.length; i++) {
          if (isRemovedButton(norm[i])) {
            if (removedIds.indexOf(norm[i].id) < 0) removedIds.push(norm[i].id);
            continue;
          }
          cleaned.push(norm[i]);
        }
        const mig = migrateVolumeButtons(cleaned);
        if (mig.changed || removedIds.length > 0) LS.set(STORE_BUTTONS, JSON.stringify(mig.list));
        if (removedIds.length > 0) {
          const ord = loadLegacyOrder();
          const kept = ord.filter(function (id) { return removedIds.indexOf(id) < 0; });
          if (kept.length !== ord.length) saveLegacyOrder(kept);
        }
        return mig.list;
      }
    } catch (e) {}
    return createDefaults();
  }

  function normalizeProfile(o) {
    o = o || {};
    const removedIds = [];
    const list = [];
    if (Array.isArray(o.buttons)) {
      const norm = o.buttons.map(normalizeButton);
      for (let i = 0; i < norm.length; i++) {
        if (isRemovedButton(norm[i])) {
          if (removedIds.indexOf(norm[i].id) < 0) removedIds.push(norm[i].id);
          continue;
        }
        list.push(norm[i]);
      }
    }
    const order = [];
    if (Array.isArray(o.order)) {
      const seen = {};
      for (let i = 0; i < o.order.length; i++) {
        const id = o.order[i];
        if (typeof id !== 'string' || !id || seen[id]) continue;
        if (removedIds.indexOf(id) >= 0) continue;
        seen[id] = true;
        order.push(id);
      }
    }
    return {
      id: typeof o.id === 'string' && o.id ? o.id : uid(),
      name: normalizeProfileName(o.name) || 'Профиль',
      buttons: list,
      order: order
    };
  }

  function findProfileById(st, id) {
    if (!st || !Array.isArray(st.profiles) || typeof id !== 'string' || !id) return null;
    for (let i = 0; i < st.profiles.length; i++) {
      if (st.profiles[i].id === id) return st.profiles[i];
    }
    return null;
  }

  function parseProfileState(raw) {
    if (raw == null || raw === '') return null;
    try {
      const root = JSON.parse(raw);
      if (!root || !Array.isArray(root.profiles) || root.profiles.length === 0) return null;
      const profiles = [];
      const seen = {};
      for (let i = 0; i < root.profiles.length; i++) {
        const p = normalizeProfile(root.profiles[i]);
        if (seen[p.id]) p.id = uid();
        seen[p.id] = true;
        profiles.push(p);
      }
      if (profiles.length === 0) return null;
      let active = typeof root.active === 'string' ? root.active : '';
      if (!findProfileById({ profiles: profiles }, active)) active = profiles[0].id;
      return { active: active, profiles: profiles };
    } catch (e) {
      return null;
    }
  }

  function saveProfileState(st) {
    profileState = st;
    LS.set(STORE_PROFILES, JSON.stringify({ active: st.active, profiles: st.profiles }));
  }

  function migrateLegacyProfileState() {
    const def = {
      id: uid(),
      name: DEFAULT_PROFILE_NAME,
      buttons: loadLegacyButtons().map(copyButton),
      order: loadLegacyOrder()
    };
    const st = { active: def.id, profiles: [def] };
    saveProfileState(st);
    return st;
  }

  function loadProfileState() {
    if (profileState) return profileState;
    const parsed = parseProfileState(LS.get(STORE_PROFILES, null));
    if (parsed) {
      profileState = parsed;
      return profileState;
    }
    return migrateLegacyProfileState();
  }

  function getActiveProfile() {
    const st = loadProfileState();
    return findProfileById(st, st.active) || st.profiles[0];
  }

  function profileNameTaken(name, exceptId) {
    const clean = normalizeProfileName(name).toLowerCase();
    if (!clean) return false;
    const st = loadProfileState();
    for (let i = 0; i < st.profiles.length; i++) {
      const p = st.profiles[i];
      if (exceptId && p.id === exceptId) continue;
      if (p.name.toLowerCase() === clean) return true;
    }
    return false;
  }

  function suggestProfileName() {
    const st = loadProfileState();
    const used = {};
    st.profiles.forEach(function (p) { used[p.name.toLowerCase()] = true; });
    for (let n = 1; n <= 99999; n++) {
      const candidate = 'Профиль ' + n;
      if (!used[candidate.toLowerCase()]) return candidate;
    }
    return 'Профиль';
  }

  function setActiveProfile(id) {
    const st = loadProfileState();
    if (!findProfileById(st, id)) return false;
    st.active = id;
    saveProfileState(st);
    return true;
  }

  function createProfile(name, copyCurrent) {
    const st = loadProfileState();
    const current = findProfileById(st, st.active) || st.profiles[0];
    let clean = normalizeProfileName(name);
    if (!clean) clean = suggestProfileName();
    const p = { id: uid(), name: clean, buttons: [], order: [] };
    if (copyCurrent && current) {
      p.buttons = (current.buttons || []).map(copyButton);
      p.order = (current.order || []).slice();
    }
    st.profiles.push(p);
    st.active = p.id;
    saveProfileState(st);
    return p;
  }

  function renameProfile(id, name) {
    const st = loadProfileState();
    const p = findProfileById(st, id);
    if (!p) return false;
    const clean = normalizeProfileName(name);
    if (!clean) return false;
    p.name = clean;
    saveProfileState(st);
    return true;
  }

  function deleteProfile(id) {
    const st = loadProfileState();
    if (st.profiles.length <= 1) return false;
    let idx = -1;
    for (let i = 0; i < st.profiles.length; i++) {
      if (st.profiles[i].id === id) { idx = i; break; }
    }
    if (idx < 0) return false;
    st.profiles.splice(idx, 1);
    if (!findProfileById(st, st.active)) {
      const next = Math.min(idx, st.profiles.length - 1);
      st.active = st.profiles[next].id;
    }
    saveProfileState(st);
    return true;
  }

  function loadButtons() {
    const p = getActiveProfile();
    return (p && Array.isArray(p.buttons)) ? p.buttons.map(copyButton) : [];
  }
  function saveButtons() {
    const p = getActiveProfile();
    if (!p) return;
    p.buttons = buttons.map(copyButton);
    saveProfileState(loadProfileState());
  }

  // ---------- volume state (shared by all volume tiles) ----------
  function clampLevel(v) {
    v = Math.round(Number(v));
    if (!isFinite(v)) v = 0;
    if (v < 0) return 0;
    if (v > 100) return 100;
    return v;
  }
  function speakerFamily(icon) {
    return SPEAKER_ICONS.indexOf(String(icon || '').replace(/\uFE0F/g, '')) >= 0;
  }
  function volumeIconFor(baseIcon, level, muted) {
    const raw = String(baseIcon || '').replace(/\uFE0F/g, '');
    if (SPEAKER_ICONS.indexOf(raw) < 0) return baseIcon || '🔊';
    if (muted || level <= 0) return '🔇';
    if (level <= 50) return '🔉';
    return '🔊';
  }
  function loadVolumeState() {
    const st = { level: 50, muted: false, known: false };
    try {
      const raw = LS.get(STORE_VOLUME, null);
      if (raw != null) {
        const o = JSON.parse(raw);
        if (o && typeof o.level === 'number' && isFinite(o.level)) {
          st.level = clampLevel(o.level);
          st.muted = !!o.muted;
          st.known = true;
        }
      }
    } catch (e) {}
    return st;
  }
  let volumeState = loadVolumeState();
  let volumeTiles = [];
  let volumeDragging = false;
  let volumeSetInFlight = false;
  let volumePendingLevel = null;
  let volumeFlushTimer = null;
  let volumeLastSetAt = 0;
  let volumeGetInFlight = false;
  let volumeMuteInFlight = false;
  let volumeMuteQueued = false;
  let volumeGestureSeq = 0;
  let volumeErrorAt = 0;

  const VOL_WAVE_SPILL = 10;
  const VOL_WAVE_ROWS_MAX = 64;
  const VOL_WAVE_PITCH = 5;
  const VOL_WAVE_FRAMES = 30;
  const VOL_SCALES = [0.5, 0.9, 1.15, 0.72, 0.42];
  const VOL_ALPHAS = [0.28, 0.72, 1.0, 0.58, 0.24];
  const VOL_BODY_DENSE = 0.94;
  let volWaveRaf = 0;
  let volWaveReduced = false;
  try {
    const waveMq = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)');
    if (waveMq) {
      volWaveReduced = !!waveMq.matches;
      if (waveMq.addEventListener) {
        waveMq.addEventListener('change', function (e) {
          volWaveReduced = !!e.matches;
          kickVolumeWaves();
        });
      }
    }
  } catch (e) {}

  function volHash(c, r) {
    let n = (Math.imul(c + 1, 374761393) + Math.imul(r + 1, 668265263)) | 0;
    n = Math.imul(n ^ (n >>> 13), 1274126177);
    n = n ^ (n >>> 16);
    return (n >>> 1) / 2147483647;
  }

  function volDensity(t) {
    if (t >= 2.5) return VOL_BODY_DENSE;
    if (t >= 1.5) return VOL_BODY_DENSE + (2.5 - t) * 0.06;
    if (t >= 0.5) return 1 - (1.5 - t) * 0.14;
    if (t >= -0.5) return 0.86 - (0.5 - t) * 0.34;
    if (t >= -1.5) return 0.52 - (-0.5 - t) * 0.24;
    if (t >= -1.75) return 0.28 * (t + 1.75) / 0.25;
    return 0;
  }

  function drawVolumeWave(canvas, now) {
    const tile = canvas.closest('.tile-volume');
    if (!tile) return false;
    const cs = getComputedStyle(canvas);
    if (cs.display === 'none' || cs.visibility === 'hidden') return false;
    const rect = canvas.getBoundingClientRect();
    const w = rect.width;
    const h = rect.height;
    if (w <= 0 || h <= 0) return false;
    const fillW = Math.max(0, w - VOL_WAVE_SPILL);
    const color = cs.color;
    const paused = volWaveReduced || tile.classList.contains('muted') || !!canvas.closest('.grid.editing');
    const dur = parseFloat(cs.getPropertyValue('--wave-dur')) || 3.6;
    const frame = paused ? 13 : Math.floor((now / 1000) / dur * VOL_WAVE_FRAMES) % VOL_WAVE_FRAMES;
    const full = tile.classList.contains('is-full');
    let leftF = parseFloat(cs.getPropertyValue('--vol-body-left'));
    if (!isFinite(leftF)) leftF = 0.207;
    let edgeF = parseFloat(cs.getPropertyValue('--vol-body-edge'));
    if (!isFinite(edgeF)) edgeF = 1;
    const dpr = Math.max(1, window.devicePixelRatio || 1);
    const key = frame + '|' + color + '|' + dpr + '|' + (paused ? 'p' : 'a') + '|' + (full ? 'f' : 'n') + '|' + leftF + '|' + edgeF;
    if (canvas._vwW === w && canvas._vwH === h && canvas._vwKey === key) return true;
    canvas._vwW = w;
    canvas._vwH = h;
    canvas._vwKey = key;
    const pw = Math.max(1, Math.round(w * dpr));
    const ph = Math.max(1, Math.round(h * dpr));
    if (canvas.width !== pw || canvas.height !== ph) {
      canvas.width = pw;
      canvas.height = ph;
    }
    const ctx = canvas.getContext('2d');
    if (!ctx) return false;
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.clearRect(0, 0, pw, ph);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.fillStyle = color;
    const pitch = VOL_WAVE_PITCH;
    const rows = Math.min(VOL_WAVE_ROWS_MAX, Math.max(10, Math.round(h / pitch)));
    const stepY = h / rows;
    let fullCols = 0;
    let fullEdgeC = -1;
    if (full) {
      fullCols = Math.floor(fillW / pitch + 0.5);
      const lastC = fullCols - 1;
      const gap = fullCols > 0 ? fillW - (lastC + 0.5) * pitch : fillW;
      if (fillW > 0.5 && (fullCols === 0 || gap > 1.25)) fullEdgeC = Math.ceil(fillW / pitch);
    }
    const maxCols = Math.floor(fillW / pitch + 1.25) + 1;
    function paintCell(c, r, cx, cy, weight) {
      if (volHash(c, r) > weight) return;
      const h2 = volHash(c + 17, r + 31);
      let base = 2;
      if (weight > 0.82) base = h2 > 0.42 ? 4 : 3;
      else if (weight > 0.55) base = h2 > 0.55 ? 3 : 2;
      const noise = Math.floor(volHash(c + 7, r + 13) * 4);
      const k = (r + c * 2 + noise) % VOL_WAVE_FRAMES;
      const local = (frame + k) % VOL_WAVE_FRAMES;
      const ki = Math.floor(local / 6);
      let size = Math.round(base * VOL_SCALES[ki]);
      if (size < 1) size = 1;
      else if (size > 4) size = 4;
      let factor = 1;
      if (cx <= fillW && fillW > 0.001) {
        let gx = cx / fillW;
        if (gx < 0) gx = 0;
        else if (gx > 1) gx = 1;
        factor = leftF + (edgeF - leftF) * gx;
      }
      ctx.globalAlpha = factor * VOL_ALPHAS[ki];
      ctx.fillRect(Math.round(cx - size / 2), Math.round(cy - size / 2), size, size);
    }
    for (let r = 0; r < rows; r++) {
      const cy = (r + 0.5) * stepY;
      if (full) {
        for (let c = 0; c < fullCols; c++) {
          paintCell(c, r, (c + 0.5) * pitch, cy, VOL_BODY_DENSE);
        }
        if (fullEdgeC >= 0) paintCell(fullEdgeC, r, fillW - 0.5, cy, VOL_BODY_DENSE);
      } else {
        for (let c = 0; c < maxCols; c++) {
          const cx = (c + 0.5) * pitch;
          const weight = volDensity((fillW - cx) / pitch);
          if (weight <= 0) continue;
          paintCell(c, r, cx, cy, weight);
        }
      }
    }
    ctx.globalAlpha = 1;
    return true;
  }

  function volumeWaveTick(now) {
    volWaveRaf = 0;
    let keep = false;
    const list = document.querySelectorAll('.vol-wave');
    for (let i = 0; i < list.length; i++) {
      if (drawVolumeWave(list[i], now)) keep = true;
    }
    if (keep) volWaveRaf = requestAnimationFrame(volumeWaveTick);
  }

  function kickVolumeWaves() {
    if (!volWaveRaf) volWaveRaf = requestAnimationFrame(volumeWaveTick);
  }

  function saveVolumeState() {
    LS.set(STORE_VOLUME, JSON.stringify({ level: volumeState.level, muted: volumeState.muted }));
  }
  function hasVolumeTile() {
    return buttons.some(isVolumeButton) || serverButtons.some(isVolumeButton);
  }
  function setVolumeVisual(el, level, muted) {
    if (!el) return;
    el.style.setProperty('--vol', String(level));
    el.classList.toggle('muted', !!muted);
    el.classList.toggle('is-zero', level <= 0);
    el.classList.toggle('is-full', level >= 100);
    kickVolumeWaves();
  }
  function refreshVolumeTile(rec) {
    if (!rec || !rec.el) return;
    const lv = clampLevel(volumeState.level);
    const muted = !!volumeState.muted;
    setVolumeVisual(rec.el, lv, muted);
    if (rec.iconEl) renderPixelInto(rec.iconEl, volumeIconFor(rec.b.icon, lv, muted));
    if (rec.numEl) rec.numEl.textContent = String(lv);
    const label = rec.b.label || 'Громкость';
    rec.el.setAttribute('aria-label', label + ': ' + (muted ? 'без звука' : lv + '%'));
  }
  function updateAllVolumeTiles() {
    for (let i = 0; i < volumeTiles.length; i++) refreshVolumeTile(volumeTiles[i]);
  }
  function applyVolumeServer(level, muted, animate) {
    if (typeof level !== 'number' || !isFinite(level)) return;
    const lv = clampLevel(level);
    const m = !!muted;
    const changed = lv !== volumeState.level || m !== volumeState.muted || !volumeState.known;
    volumeState.level = lv;
    volumeState.muted = m;
    volumeState.known = true;
    if (changed) {
      saveVolumeState();
      updateAllVolumeTiles();
    }
  }
  function flashVolumeTile(el, withPulse) {
    if (!el) return;
    if (withPulse) {
      el.classList.remove('pulse');
      void el.offsetWidth;
      el.classList.add('pulse');
    }
    el.classList.remove('settling');
    void el.offsetWidth;
    el.classList.add('settling');
    el.classList.remove('fx');
    void el.offsetWidth;
    el.classList.add('fx');
    if (el._volFxTimer) clearTimeout(el._volFxTimer);
    el._volFxTimer = setTimeout(function () {
      el.classList.remove('fx', 'settling');
      el._volFxTimer = null;
    }, 560);
  }
  function volumeOfflineNotice() {
    if (!token) { openConnectSheet(''); return; }
    toast('Нет связи с ПК');
    checkConnection(false);
  }
  function volumeActionError(msg) {
    const text = msg || 'Не удалось изменить громкость';
    if (text.indexOf('Неверный код') >= 0) { setState('error', text); return; }
    const now = Date.now();
    if (now - volumeErrorAt > 1400) {
      volumeErrorAt = now;
      toast(text);
    }
  }
  function volumeRequestFailed() {
    if (connState === 'online') {
      setState('offline');
      toast('Нет связи с ПК');
    }
  }
  function requestVolumeGet() {
    if (!token || connState !== 'online' || volumeDragging || volumeGetInFlight || volumeSetInFlight || volumeMuteInFlight) return;
    if (document.hidden || !hasVolumeTile()) return;
    volumeGetInFlight = true;
    const seq = volumeGestureSeq;
    api('/api/action', {
      token: token, clientId: clientId, device: device, action: 'volume', params: { command: 'get' }
    }, 6000).then(function (r) {
      if (r && r.ok && typeof r.volume === 'number') {
        if (!volumeDragging && !volumeSetInFlight && volumePendingLevel == null && seq === volumeGestureSeq) {
          applyVolumeServer(r.volume, !!r.muted, true);
        }
      }
    }).catch(function () {}).finally(function () {
      volumeGetInFlight = false;
    });
  }
  function flushVolumeSet() {
    if (volumeSetInFlight || volumePendingLevel == null) return;
    if (!token || connState !== 'online') { volumePendingLevel = null; return; }
    if (volumeFlushTimer) { clearTimeout(volumeFlushTimer); volumeFlushTimer = null; }
    const level = volumePendingLevel;
    volumePendingLevel = null;
    const seq = volumeGestureSeq;
    volumeSetInFlight = true;
    volumeLastSetAt = performance.now();
    api('/api/action', {
      token: token, clientId: clientId, device: device, action: 'volume', params: { command: 'set', level: level }
    }, 8000).then(function (r) {
      if (!r || !r.ok) {
        volumeActionError(r && r.error);
        return;
      }
      if (volumeDragging || volumePendingLevel != null || seq !== volumeGestureSeq) return;
      if (typeof r.volume === 'number') applyVolumeServer(r.volume, !!r.muted, true);
    }).catch(function () {
      volumeRequestFailed();
    }).finally(function () {
      volumeSetInFlight = false;
      if (volumePendingLevel != null) flushVolumeSet();
    });
  }
  function scheduleVolumeSet(level, immediate) {
    if (!token || connState !== 'online') return;
    volumePendingLevel = clampLevel(level);
    if (immediate) {
      if (volumeFlushTimer) { clearTimeout(volumeFlushTimer); volumeFlushTimer = null; }
      flushVolumeSet();
      return;
    }
    if (volumeSetInFlight || volumeFlushTimer) return;
    const wait = Math.max(0, 75 - (performance.now() - volumeLastSetAt));
    if (wait <= 0) flushVolumeSet();
    else volumeFlushTimer = setTimeout(function () {
      volumeFlushTimer = null;
      flushVolumeSet();
    }, wait);
  }
  function handleVolumeSwipeStart() {
    if (connState !== 'online' || !token) return false;
    volumeDragging = true;
    volumeGestureSeq++;
    volumePendingLevel = null;
    if (volumeFlushTimer) { clearTimeout(volumeFlushTimer); volumeFlushTimer = null; }
    return true;
  }
  function handleVolumeSwipeMove(level) {
    if (!volumeDragging) return;
    const lv = clampLevel(level);
    let changed = lv !== volumeState.level || !volumeState.known;
    volumeState.level = lv;
    volumeState.known = true;
    if (lv > 0 && volumeState.muted) { volumeState.muted = false; changed = true; }
    if (changed) {
      saveVolumeState();
      updateAllVolumeTiles();
    }
    scheduleVolumeSet(lv, false);
  }
  function handleVolumeSwipeEnd(level) {
    if (!volumeDragging) return;
    volumeDragging = false;
    volumeGestureSeq++;
    scheduleVolumeSet(level, true);
  }
  function sendVolumeMute(seq) {
    volumeMuteInFlight = true;
    api('/api/action', {
      token: token, clientId: clientId, device: device, action: 'volume', params: { command: 'mute' }
    }, 8000).then(function (r) {
      return { network: true, r: r };
    }, function () {
      return { network: false, r: null };
    }).then(function (res) {
      volumeMuteInFlight = false;
      if (!res.network) {
        volumeMuteQueued = false;
        volumeRequestFailed();
        return;
      }
      const r = res.r;
      if (!r || !r.ok) {
        volumeMuteQueued = false;
        volumeActionError(r && r.error);
        requestVolumeGet();
        return;
      }
      if (volumeMuteQueued) {
        volumeMuteQueued = false;
        sendVolumeMute(volumeGestureSeq);
        return;
      }
      if (!volumeDragging && !volumeSetInFlight && volumePendingLevel == null && seq === volumeGestureSeq && typeof r.volume === 'number') {
        applyVolumeServer(r.volume, !!r.muted, true);
      }
    });
  }
  function handleVolumeTap(el) {
    if (!token) { openConnectSheet(''); return; }
    if (connState !== 'online') {
      toast('Нет связи с ПК');
      checkConnection(false);
      return;
    }
    volumeGestureSeq++;
    volumeState.muted = !volumeState.muted;
    volumeState.known = true;
    saveVolumeState();
    updateAllVolumeTiles();
    flashVolumeTile(el, true);
    vibrate(10);
    if (volumeMuteInFlight) { volumeMuteQueued = true; return; }
    sendVolumeMute(volumeGestureSeq);
  }

  // ---------- buttons managed on the PC ----------
  let serverButtons = [];
  let serverButtonsSig = '[]';
  let serverButtonsSynced = false;

  function normalizeServerButton(o) {
    o = o || {};
    return {
      id: typeof o.id === 'string' && o.id ? o.id : ('srv-' + uid()),
      label: typeof o.label === 'string' ? o.label : '',
      icon: typeof o.icon === 'string' && o.icon ? o.icon : DEFAULT_ICON,
      color: typeof o.color === 'number' ? (o.color >>> 0) : 0xFF3B82F6,
      specId: typeof o.specId === 'string' ? o.specId : 'run',
      action: typeof o.action === 'string' ? o.action : 'run',
      params: (o.params && typeof o.params === 'object') ? o.params : {}
    };
  }

  function applyServerButtons(list) {
    if (!Array.isArray(list)) return;
    const norm = list.map(normalizeServerButton).filter(function (b) { return !isRemovedButton(b); });
    const sig = JSON.stringify(norm);
    const first = !serverButtonsSynced;
    serverButtonsSynced = true;
    if (sig === serverButtonsSig && !first) return;
    serverButtons = norm;
    serverButtonsSig = sig;
    renderGrid();
  }

  // ---------- tile order ----------
  let tileOrder = [];
  function loadOrder() {
    const p = getActiveProfile();
    if (!p || !Array.isArray(p.order)) return [];
    return p.order.filter(function (x) { return typeof x === 'string' && x.length > 0; });
  }
  function saveOrder() {
    const p = getActiveProfile();
    if (!p) return;
    p.order = tileOrder.slice();
    saveProfileState(loadProfileState());
  }

  function buildOrderedTiles() {
    const byId = {};
    buttons.forEach(function (b) { byId[b.id] = { b: b, isServer: false }; });
    serverButtons.forEach(function (b) { byId[b.id] = { b: b, isServer: true }; });
    const ordered = [];
    const used = {};
    const keptOrder = [];
    tileOrder.forEach(function (id) {
      if (byId[id]) {
        if (!used[id]) { used[id] = true; ordered.push(byId[id]); keptOrder.push(id); }
      } else if (!serverButtonsSynced) {
        keptOrder.push(id);
      }
    });
    buttons.forEach(function (b) {
      if (!used[b.id]) { used[b.id] = true; ordered.push({ b: b, isServer: false }); keptOrder.push(b.id); }
    });
    serverButtons.forEach(function (b) {
      if (!used[b.id]) { used[b.id] = true; ordered.push({ b: b, isServer: true }); keptOrder.push(b.id); }
    });
    let changed = tileOrder.length !== keptOrder.length;
    if (!changed) {
      for (let i = 0; i < keptOrder.length; i++) {
        if (keptOrder[i] !== tileOrder[i]) { changed = true; break; }
      }
    }
    if (changed) {
      tileOrder = keptOrder;
      saveOrder();
    }
    return ordered;
  }

  // ---------- deck grid ----------
  let editMode = false;
  let addTileEl = null;
  let dragState = null;

  function applyEditModeUi() {
    btnEdit.classList.toggle('active', editMode);
    icoEdit.classList.toggle('ic-hidden', editMode);
    icoCheck.classList.toggle('ic-hidden', !editMode);
    modeBanner.hidden = !editMode;
  }

  function toggleEditMode(on) {
    editMode = !!on;
    applyEditModeUi();
    renderGrid();
  }

  function buildVolumeLayer(el) {
    const fill = document.createElement('span');
    fill.className = 'vol-fill';
    fill.setAttribute('aria-hidden', 'true');
    const wave = document.createElement('canvas');
    wave.className = 'vol-wave';
    wave.setAttribute('aria-hidden', 'true');
    fill.appendChild(wave);
    el.appendChild(fill);
    const glow = document.createElement('span');
    glow.className = 'vol-glow';
    glow.setAttribute('aria-hidden', 'true');
    el.appendChild(glow);
    const ring = document.createElement('span');
    ring.className = 'vol-ring';
    ring.setAttribute('aria-hidden', 'true');
    el.appendChild(ring);
    const readout = document.createElement('span');
    readout.className = 'vol-readout';
    readout.setAttribute('aria-hidden', 'true');
    const num = document.createElement('span');
    num.className = 'vol-num';
    num.textContent = '50';
    const unit = document.createElement('span');
    unit.className = 'vol-unit';
    unit.textContent = '%';
    const muted = document.createElement('span');
    muted.className = 'vol-muted-text';
    muted.textContent = 'Без звука';
    readout.appendChild(num);
    readout.appendChild(unit);
    readout.appendChild(muted);
    el.appendChild(readout);
    const arrows = document.createElement('span');
    arrows.className = 'vol-arrows';
    arrows.setAttribute('aria-hidden', 'true');
    const left = document.createElement('i');
    left.className = 'vol-arrow vol-arrow-left';
    const right = document.createElement('i');
    right.className = 'vol-arrow vol-arrow-right';
    arrows.appendChild(left);
    arrows.appendChild(right);
    el.appendChild(arrows);
    return { numEl: num };
  }

  function makeTile(b, isServer) {
    const el = document.createElement('button');
    el.type = 'button';
    const isVol = isVolumeButton(b);
    el.className = isVol ? 'tile tile-volume' : 'tile';
    el.dataset.id = b.id;
    tileAccentStyle(el, b.color);
    if (isVol) {
      const p = rgbParts(b.color);
      el.style.setProperty('--vol-rgb', p[0] + ',' + p[1] + ',' + p[2]);
    }
    const dots = document.createElement('span');
    dots.className = 'tile-dots';
    for (let i = 0; i < 4; i++) dots.appendChild(document.createElement('i'));
    el.appendChild(dots);
    let numEl = null;
    if (isVol) {
      numEl = buildVolumeLayer(el).numEl;
    }
    const waveCanvas = document.createElement('canvas');
    waveCanvas.className = 'tile-wave';
    waveCanvas.setAttribute('aria-hidden', 'true');
    el.appendChild(waveCanvas);
    const ic = document.createElement('span');
    ic.className = 'tile-icon';
    ic.appendChild(makePixelIcon(b.icon || DEFAULT_ICON));
    const lb = document.createElement('span');
    lb.className = 'tile-label';
    lb.textContent = b.label || 'Кнопка';
    el.appendChild(ic);
    el.appendChild(lb);
    const bd = document.createElement('span');
    bd.className = 'tile-badge';
    bd.appendChild(makePixelIcon('✎'));
    el.appendChild(bd);
    if (isVol) {
      const rec = { el: el, b: b, iconEl: ic, numEl: numEl };
      volumeTiles.push(rec);
      refreshVolumeTile(rec);
    }
    bindTilePress(el, b, isServer);
    return el;
  }

  // ---------- horizontal (landscape) grid fit ----------
  const DECK_TILE_ASPECT = 1.08;
  const DECK_LAND_MAX_COLS = 12;
  const DECK_LAND_MIN_TILE = 76;
  const DECK_LAND_MAX_TILE = 136;

  function deckLandscapeMode() {
    return window.innerWidth > window.innerHeight && window.innerHeight <= 600;
  }

  function deckRowsFor(cols, spans) {
    let col = 0, row = 0, rows = 0;
    for (let i = 0; i < spans.length; i++) {
      const span = spans[i];
      if (col + span > cols) { row++; col = 0; }
      rows = Math.max(rows, row + 1);
      col += span;
      if (col >= cols) { col = 0; row++; }
    }
    return rows;
  }

  function layoutDeckGrid() {
    const cs = getComputedStyle(grid);
    const padL = parseFloat(cs.paddingLeft) || 0;
    const padR = parseFloat(cs.paddingRight) || 0;
    const padT = parseFloat(cs.paddingTop) || 0;
    const padB = parseFloat(cs.paddingBottom) || 0;
    const landscape = deckLandscapeMode();
    const gap = parseFloat(cs.columnGap) || (landscape ? 10 : 11);
    const width = grid.clientWidth || window.innerWidth;
    const avail = width - padL - padR;
    if (avail <= 0) return;
    let baseCols;
    if (landscape) {
      const maxCols = Math.max(3, Math.min(DECK_LAND_MAX_COLS, Math.floor((avail + gap) / (DECK_LAND_MIN_TILE + gap))));
      let minCols = Math.ceil((avail + gap) / (DECK_LAND_MAX_TILE + gap));
      if (minCols < 3) minCols = 3;
      if (minCols > maxCols) minCols = maxCols;
      const spans = [];
      for (let i = 0; i < grid.children.length; i++) {
        spans.push(grid.children[i].classList.contains('tile-volume') ? 2 : 1);
      }
      let viewport = scrollEl ? scrollEl.clientHeight : 0;
      if (!viewport || viewport <= 0) {
        const header = app.querySelector('.header');
        const safeTop = parseFloat(getComputedStyle(app).paddingTop) || 0;
        viewport = window.innerHeight - safeTop - (header ? header.offsetHeight : 0);
      }
      baseCols = maxCols;
      if (viewport > 0 && spans.length) {
        for (let c = minCols; c <= maxCols; c++) {
          const w = (avail - gap * (c - 1)) / c;
          const h = w * DECK_TILE_ASPECT;
          const rows = deckRowsFor(c, spans);
          const total = padT + padB + rows * h + Math.max(0, rows - 1) * gap;
          if (total <= viewport + 0.5) { baseCols = c; break; }
        }
      }
    } else {
      const vw = window.innerWidth;
      baseCols = vw >= 840 ? 6 : vw >= 640 ? 5 : vw >= 480 ? 4 : 3;
    }
    const delta = 1 - tileSize;
    const limit = landscape ? DECK_LAND_MAX_COLS : 7;
    const cols = Math.max(2, Math.min(limit, baseCols + delta));
    const next = String(cols);
    if (grid.style.getPropertyValue('--deck-cols') !== next) {
      grid.style.setProperty('--deck-cols', next);
    }
    const tileW = (avail - gap * (cols - 1)) / cols;
    grid.classList.toggle('tiles-sm', tileW < 98);
  }

  function renderGrid() {
    if (dragState) finishDrag(false);
    volumeTiles = [];
    grid.textContent = '';
    addTileEl = null;
    grid.classList.toggle('editing', editMode);
    buildOrderedTiles().forEach(function (item) {
      grid.appendChild(makeTile(item.b, item.isServer));
    });
    updateAllVolumeTiles();
    if (editMode || (buttons.length === 0 && serverButtons.length === 0)) {
      const add = document.createElement('button');
      add.type = 'button';
      add.className = 'tile-add';
      add.innerHTML = '<svg class="plus px-icon" viewBox="0 0 7 7" shape-rendering="crispEdges" aria-hidden="true"><path fill="currentColor" d="M3,0h1v1h-1zM3,1h1v1h-1zM3,2h1v1h-1zM0,3h1v1h-1zM1,3h1v1h-1zM2,3h1v1h-1zM3,3h1v1h-1zM4,3h1v1h-1zM5,3h1v1h-1zM6,3h1v1h-1zM3,4h1v1h-1zM3,5h1v1h-1zM3,6h1v1h-1z"/></svg><span class="add-label">Добавить</span>';
      add.addEventListener('click', function () { openEditor(null); });
      addTileEl = add;
      grid.appendChild(add);
    }
    layoutDeckGrid();
  }

  const TILE_WAVE_PITCH = 5;
  const TILE_WAVE_DURATION = 560;

  function tileWaveRadius(tt, maxR) {
    if (tt <= 0) return 0;
    const u = Math.min(1, tt / 0.9);
    return maxR * (1 - (1 - u) * (1 - u));
  }

  function tileWaveRing(dist, radius, pitch) {
    if (radius <= 0) return 0;
    const delta = dist - radius;
    const lead = 0.9 * pitch;
    const trail = 3.2 * pitch;
    if (delta >= 0) {
      if (delta >= lead) return 0;
      return 1 - delta / lead;
    }
    const u = -delta / trail;
    if (u >= 1) return 0;
    return (1 - u) * (1 - u * 0.35);
  }

  function drawTileWave(ctx, w, h, x0, y0, maxR, t, fill, glow) {
    const fade = t < 0.66 ? 1 : Math.max(0, 1 - (t - 0.66) / 0.34);
    if (fade <= 0) return;
    const pitch = TILE_WAVE_PITCH;
    const cols = Math.max(1, Math.ceil(w / pitch));
    const rows = Math.max(1, Math.ceil(h / pitch));
    const r1 = tileWaveRadius(t, maxR);
    const t2 = (t - 0.16) / 0.84;
    const r2 = t2 > 0 ? tileWaveRadius(t2, maxR) : 0;
    ctx.fillStyle = fill;
    for (let row = 0; row < rows; row++) {
      const cy = (row + 0.5) * pitch;
      for (let col = 0; col < cols; col++) {
        const cx = (col + 0.5) * pitch;
        const dist = Math.hypot(cx - x0, cy - y0);
        let s = tileWaveRing(dist, r1, pitch);
        if (r2 > 0) {
          const s2 = tileWaveRing(dist, r2, pitch) * 0.5;
          if (s2 > s) s = s2;
        }
        const weight = s * fade;
        if (weight < 0.08) continue;
        if (volHash(col, row) > weight) continue;
        const h2 = volHash(col + 17, row + 31);
        let size;
        if (weight > 0.82) size = h2 > 0.42 ? 4 : 3;
        else if (weight > 0.55) size = h2 > 0.55 ? 3 : 2;
        else if (weight > 0.32) size = h2 > 0.58 ? 2 : 1;
        else continue;
        const left = Math.round(cx - size / 2);
        const top = Math.round(cy - size / 2);
        const alpha = 0.78 * weight;
        if (glow) {
          const gs = size + 3;
          ctx.globalAlpha = alpha * 0.22;
          ctx.fillRect(Math.round(cx - gs / 2), Math.round(cy - gs / 2), gs, gs);
        }
        ctx.globalAlpha = alpha;
        ctx.fillRect(left, top, size, size);
      }
    }
    ctx.globalAlpha = 1;
  }

  function startTileWave(el, clientX, clientY, color) {
    try {
      if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    } catch (e) {}
    const canvas = el.querySelector('.tile-wave');
    if (!canvas) return;
    const rect = el.getBoundingClientRect();
    if (rect.width <= 0 || rect.height <= 0) return;
    const dpr = Math.max(1, window.devicePixelRatio || 1);
    const pw = Math.max(1, Math.round(rect.width * dpr));
    const ph = Math.max(1, Math.round(rect.height * dpr));
    if (canvas.width !== pw || canvas.height !== ph) {
      canvas.width = pw;
      canvas.height = ph;
    }
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    if (canvas._waveRaf) { cancelAnimationFrame(canvas._waveRaf); canvas._waveRaf = 0; }
    const w = rect.width;
    const h = rect.height;
    const x0 = clientX - rect.left;
    const y0 = clientY - rect.top;
    const maxR = Math.hypot(Math.max(x0, w - x0), Math.max(y0, h - y0));
    if (maxR < 1) return;
    const rgb = rgbParts(color);
    const cr = Math.round(rgb[0] + (255 - rgb[0]) * 0.52);
    const cg = Math.round(rgb[1] + (255 - rgb[1]) * 0.52);
    const cb = Math.round(rgb[2] + (255 - rgb[2]) * 0.52);
    const fill = 'rgb(' + cr + ',' + cg + ',' + cb + ')';
    const glow = document.documentElement.getAttribute('data-theme') === 'violet';
    const start = performance.now();
    function frame(now) {
      if (!canvas.isConnected) { canvas._waveRaf = 0; return; }
      const t = Math.min(1, (now - start) / TILE_WAVE_DURATION);
      ctx.setTransform(1, 0, 0, 1, 0, 0);
      ctx.clearRect(0, 0, pw, ph);
      if (t < 1) {
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        drawTileWave(ctx, w, h, x0, y0, maxR, t, fill, glow);
        canvas._waveRaf = requestAnimationFrame(frame);
      } else {
        canvas._waveRaf = 0;
      }
    }
    canvas._waveRaf = requestAnimationFrame(frame);
  }

  function bindTilePress(el, b, isServer) {
    const isVol = isVolumeButton(b);
    let timer = null;
    let longFired = false;
    let tracking = false;
    let suppressClick = false;
    let downX = 0, downY = 0, lastX = 0, lastY = 0;
    let pointerId = null;
    let swipe = null;

    function clearTimer() {
      if (timer) { clearTimeout(timer); timer = null; }
    }
    function clearTracking() {
      clearTimer();
      tracking = false;
    }
    function endSwipe() {
      if (!swipe) return;
      const sw = swipe;
      swipe = null;
      suppressClick = true;
      try { el.releasePointerCapture(sw.pointerId); } catch (e) {}
      el.classList.remove('adjusting', 'vol-left', 'vol-right');
      if (sw.online) {
        handleVolumeSwipeEnd(sw.level);
        flashVolumeTile(el, false);
        vibrate(5);
      }
    }

    el.addEventListener('pointerdown', function (ev) {
      if (ev.pointerType === 'mouse' && ev.button !== 0) return;
      if (dragState || swipe) return;
      startTileWave(el, ev.clientX, ev.clientY, b.color);
      longFired = false;
      suppressClick = false;
      downX = ev.clientX;
      downY = ev.clientY;
      lastX = downX;
      lastY = downY;
      pointerId = ev.pointerId;
      tracking = true;
      clearTimer();
      timer = setTimeout(function () {
        timer = null;
        if (!tracking || swipe) return;
        tracking = false;
        if (editMode) {
          longFired = true;
          vibrate(15);
          startTileDrag(el, b, pointerId, lastX, lastY);
        } else {
          longFired = true;
          vibrate(12);
          openEditor(b, isServer);
        }
      }, 420);
    });

    el.addEventListener('pointermove', function (ev) {
      if (ev.pointerId !== pointerId) return;
      lastX = ev.clientX;
      lastY = ev.clientY;
      if (swipe) {
        if (!swipe.online) return;
        const dx = ev.clientX - downX;
        if (dx > 0) {
          if (!el.classList.contains('vol-right')) { el.classList.remove('vol-left'); el.classList.add('vol-right'); }
        } else if (dx < 0) {
          if (!el.classList.contains('vol-left')) { el.classList.remove('vol-right'); el.classList.add('vol-left'); }
        }
        const lv = clampLevel(swipe.startLevel + (dx / swipe.rangePx) * 100);
        swipe.dir = dx > 0 ? 1 : (dx < 0 ? -1 : 0);
        if (lv !== swipe.level) {
          swipe.level = lv;
          handleVolumeSwipeMove(lv);
        }
        try { ev.preventDefault(); } catch (e) {}
        return;
      }
      if (!tracking) return;
      const dx = ev.clientX - downX;
      const dy = ev.clientY - downY;
      if (isVol && !editMode && !longFired) {
        if (Math.abs(dx) > 7 && Math.abs(dx) > Math.abs(dy) * 1.15) {
          clearTimer();
          tracking = false;
          const online = (connState === 'online' && !!token);
          const startLevel = volumeState.known ? volumeState.level : 50;
          swipe = {
            online: online,
            pointerId: pointerId,
            startLevel: startLevel,
            level: startLevel,
            dir: dx > 0 ? 1 : -1,
            rangePx: Math.max(el.getBoundingClientRect().width * 1.15, 130)
          };
          suppressClick = true;
          try { el.setPointerCapture(ev.pointerId); } catch (e) {}
          el.classList.remove('pulse');
          if (online && handleVolumeSwipeStart()) {
            el.classList.add('adjusting');
            el.classList.toggle('vol-right', dx > 0);
            el.classList.toggle('vol-left', dx < 0);
            vibrate(6);
            const lv = clampLevel(startLevel + (dx / swipe.rangePx) * 100);
            if (lv !== swipe.level) {
              swipe.level = lv;
              handleVolumeSwipeMove(lv);
            }
          } else {
            swipe.online = false;
            volumeOfflineNotice();
          }
          return;
        }
        if (Math.abs(dy) > 7 && Math.abs(dy) > Math.abs(dx)) {
          suppressClick = true;
          clearTracking();
          return;
        }
      }
      if (Math.abs(dx) > 12 || Math.abs(dy) > 12) {
        if (isVol && !editMode) suppressClick = true;
        clearTracking();
      }
    });

    function finish(ev, canceled) {
      if (ev && ev.pointerId !== pointerId) return;
      if (swipe) {
        endSwipe();
        tracking = false;
        clearTimer();
        return;
      }
      clearTracking();
    }
    el.addEventListener('pointerup', function (ev) { finish(ev, false); });
    el.addEventListener('pointercancel', function (ev) { finish(ev, true); });
    el.addEventListener('pointerleave', function () {
      if (swipe) return;
      if (tracking) clearTracking();
    });
    el.addEventListener('contextmenu', function (ev) { ev.preventDefault(); });
    if (isVol) {
      el.addEventListener('touchmove', function (ev) {
        if (swipe) {
          try { ev.preventDefault(); } catch (e) {}
          return;
        }
        if (editMode || !tracking) return;
        const t = ev.touches && ev.touches[0];
        if (!t) return;
        const dx = t.clientX - downX;
        const dy = t.clientY - downY;
        if (Math.abs(dx) > 7 && Math.abs(dx) > Math.abs(dy) * 1.15) {
          try { ev.preventDefault(); } catch (e) {}
        }
      }, { passive: false });
    }
    el.addEventListener('click', function () {
      if (suppressClick) { suppressClick = false; return; }
      if (longFired) { longFired = false; return; }
      if (editMode) {
        openEditor(b, isServer);
      } else if (isVol) {
        handleVolumeTap(el);
      } else {
        triggerAction(b, el);
      }
    });
  }

  // ---------- tile dragging (edit mode) ----------
  function startTileDrag(el, b, pointerId, px, py) {
    if (dragState || !editMode) return;
    const rect = el.getBoundingClientRect();
    if (rect.width <= 0 || rect.height <= 0) return;
    const ghost = el.cloneNode(true);
    ghost.classList.add('drag-ghost');
    ghost.classList.remove('drag-source', 'pulse');
    ghost.style.width = rect.width + 'px';
    ghost.style.height = rect.height + 'px';
    ghost.style.left = '0px';
    ghost.style.top = '0px';
    document.body.appendChild(ghost);
    el.classList.add('drag-source');
    document.body.classList.add('dragging-tile');
    const order = Array.prototype.map.call(grid.querySelectorAll('.tile'), function (t) { return t.dataset.id; });
    dragState = {
      id: b.id,
      el: el,
      ghost: ghost,
      pointerId: pointerId,
      startOrder: order.slice(),
      x: px,
      y: py,
      grabX: px - rect.left,
      grabY: py - rect.top,
      raf: 0
    };
    window.addEventListener('pointermove', onDragMove);
    window.addEventListener('pointerup', onDragUp);
    window.addEventListener('pointercancel', onDragCancel);
    document.addEventListener('touchmove', onDragTouchMove, { passive: false });
    moveGhost();
    dragState.raf = requestAnimationFrame(dragAutoScroll);
  }

  function moveGhost() {
    if (!dragState) return;
    dragState.ghost.style.transform =
      'translate(' + (dragState.x - dragState.grabX) + 'px,' + (dragState.y - dragState.grabY) + 'px) scale(1.04)';
  }

  function updateDragTarget() {
    if (!dragState) return;
    const tiles = Array.prototype.slice.call(grid.querySelectorAll('.tile'));
    if (tiles.length === 0) return;
    const x = dragState.x;
    const y = dragState.y;
    let target = -1;
    if (addTileEl) {
      const ar = addTileEl.getBoundingClientRect();
      if (x >= ar.left && x <= ar.right && y >= ar.top && y <= ar.bottom) target = tiles.length - 1;
    }
    if (target < 0) {
      let bestDist = Infinity;
      for (let i = 0; i < tiles.length; i++) {
        const r = tiles[i].getBoundingClientRect();
        if (x >= r.left && x <= r.right && y >= r.top && y <= r.bottom) { target = i; break; }
        const dx = r.left + r.width / 2 - x;
        const dy = r.top + r.height / 2 - y;
        const d = dx * dx + dy * dy;
        if (d < bestDist) { bestDist = d; target = i; }
      }
    }
    const from = tiles.indexOf(dragState.el);
    if (from < 0 || target < 0 || from === target) return;
    const moved = tiles.splice(from, 1)[0];
    tiles.splice(target, 0, moved);
    tiles.forEach(function (t) { grid.appendChild(t); });
    if (addTileEl) grid.appendChild(addTileEl);
    tileOrder = tiles.map(function (t) { return t.dataset.id; });
  }

  function dragAutoScroll() {
    if (!dragState) return;
    const r = scrollEl.getBoundingClientRect();
    const edge = 56;
    const maxStep = 10;
    let dy = 0;
    if (dragState.y < r.top + edge) {
      dy = -Math.max(3, Math.min(maxStep, Math.ceil((r.top + edge - dragState.y) / 4)));
    } else if (dragState.y > r.bottom - edge) {
      dy = Math.max(3, Math.min(maxStep, Math.ceil((dragState.y - (r.bottom - edge)) / 4)));
    }
    if (dy !== 0) {
      const before = scrollEl.scrollTop;
      scrollEl.scrollTop += dy;
      if (scrollEl.scrollTop !== before) updateDragTarget();
    }
    if (dragState) dragState.raf = requestAnimationFrame(dragAutoScroll);
  }

  function onDragMove(ev) {
    if (!dragState) return;
    if (dragState.pointerId != null && ev.pointerId !== dragState.pointerId) return;
    dragState.x = ev.clientX;
    dragState.y = ev.clientY;
    moveGhost();
    updateDragTarget();
  }

  function onDragUp(ev) {
    if (!dragState) return;
    if (dragState.pointerId != null && ev.pointerId !== dragState.pointerId) return;
    dragState.x = ev.clientX;
    dragState.y = ev.clientY;
    updateDragTarget();
    finishDrag(true);
  }

  function onDragCancel(ev) {
    if (!dragState) return;
    if (ev && dragState.pointerId != null && ev.pointerId !== dragState.pointerId) return;
    finishDrag(false);
  }

  function onDragTouchMove(ev) {
    if (dragState) ev.preventDefault();
  }

  function finishDrag(commit) {
    if (!dragState) return;
    const st = dragState;
    dragState = null;
    if (st.raf) cancelAnimationFrame(st.raf);
    window.removeEventListener('pointermove', onDragMove);
    window.removeEventListener('pointerup', onDragUp);
    window.removeEventListener('pointercancel', onDragCancel);
    document.removeEventListener('touchmove', onDragTouchMove);
    if (st.ghost && st.ghost.parentNode) st.ghost.parentNode.removeChild(st.ghost);
    if (st.el) st.el.classList.remove('drag-source');
    document.body.classList.remove('dragging-tile');
    if (commit) {
      const tiles = Array.prototype.slice.call(grid.querySelectorAll('.tile'));
      tileOrder = tiles.map(function (t) { return t.dataset.id; });
      saveOrder();
      vibrate(8);
    } else {
      tileOrder = st.startOrder.slice();
    }
    renderGrid();
  }

  const POWER_CONFIRM = {
    shutdown: {
      title: 'Выключить компьютер?',
      desc: 'ПК выключится сразу. Все открытые программы будут закрыты — сохраните несохранённые данные.',
      note: 'Команда отправится на компьютер сразу после подтверждения.',
      button: 'ВЫКЛЮЧИТЬ',
      cls: 'btn-danger-solid'
    },
    restart: {
      title: 'Перезагрузить компьютер?',
      desc: 'ПК перезагрузится сразу. Все открытые программы будут закрыты — сохраните несохранённые данные.',
      note: 'Команда отправится на компьютер сразу после подтверждения.',
      button: 'ПЕРЕЗАГРУЗИТЬ',
      cls: 'btn-amber-solid'
    },
    sleep: {
      title: 'Спящий режим?',
      desc: 'ПК перейдёт в спящий режим. Разбудить его можно кнопкой питания или клавиатурой.',
      note: 'Команда отправится на компьютер сразу после подтверждения.',
      button: 'УСЫПИТЬ',
      cls: 'btn-accent'
    }
  };
  const POWER_CONFIRM_DEFAULT = {
    title: 'Управление питанием?',
    desc: 'На компьютере будет выполнена команда питания.',
    note: 'Команда отправится на компьютер сразу после подтверждения.',
    button: 'ВЫПОЛНИТЬ',
    cls: 'btn-danger-solid'
  };
  let pendingPower = null;

  function openPowerConfirm(b, tile) {
    const cmd = String((b.params && b.params.command) || '').toLowerCase();
    const info = POWER_CONFIRM[cmd] || POWER_CONFIRM_DEFAULT;
    powerTitle.textContent = info.title;
    powerDesc.textContent = info.desc;
    powerNote.textContent = info.note;
    btnPowerConfirm.textContent = info.button;
    btnPowerConfirm.className = 'btn ' + info.cls;
    pendingPower = { b: b, tile: tile };
    vibrate(8);
    openSheet(powerOverlay);
  }

  function closePowerConfirm() {
    pendingPower = null;
    closeSheet(powerOverlay);
  }

  async function confirmPower() {
    const pend = pendingPower;
    if (!pend) return;
    pendingPower = null;
    closeSheet(powerOverlay);
    await runAction(pend.b, pend.tile);
  }

  async function triggerAction(b, tile) {
    if (!token) { openConnectSheet(''); return; }
    if (connState !== 'online') {
      toast('Нет связи с ПК');
      checkConnection(false);
      return;
    }
    if (b.action === 'power') {
      openPowerConfirm(b, tile);
      return;
    }
    await runAction(b, tile);
  }

  async function runAction(b, tile) {
    if (tile) {
      tile.classList.remove('pulse');
      void tile.offsetWidth;
      tile.classList.add('pulse');
    }
    vibrate(8);
    try {
      const r = await api('/api/action', {
        token: token, clientId: clientId, device: device, action: b.action, params: b.params || {}
      }, 20000);
      if (!r || !r.ok) {
        const err = (r && r.error) || 'Не удалось выполнить действие';
        toast(err);
        if (err.indexOf('Неверный код') >= 0) setState('error', err);
        return;
      }
      if (r.message) toast(r.message);
    } catch (e) {
      setState('offline');
      toast('Нет связи с ПК');
    }
  }

  // ---------- button editor ----------
  const SERVER_BUTTON_HINT = 'Кнопка с компьютера: можно изменить название, иконку и цвет. Действие и параметры заданы на ПК.';
  let editing = null;
  let editingServer = false;
  let selectedIcon = DEFAULT_ICON;
  let selectedColor = 0xFF3B82F6;
  let keyIdx = 0;
  let currentSpec = SPECS[0];
  let labelTouched = false;
  let iconTouched = false;
  let colorTouched = false;
  let mods = [false, false, false, false];
  let binding = false;
  let iconEls = [];
  let colorEls = [];
  let modEls = [];

  function keyIndex(name) {
    const i = KEY_NAMES.indexOf(name);
    return i < 0 ? 0 : i;
  }

  function indexOfSpec(specId, action, params) {
    if (specId) {
      for (let i = 0; i < SPECS.length; i++) if (SPECS[i].id === specId) return i;
    }
    const command = params && params.command ? String(params.command) : '';
    if (action === 'media' && command.length > 0) {
      for (let i = 0; i < SPECS.length; i++) {
        const sp = SPECS[i];
        if (sp.action === 'media' && String(sp.params.command || '') === command) return i;
      }
    }
    if (action === 'hotkey' && params) {
      const modsStr = params.mods || '';
      const key = params.key || '';
      for (let i = 0; i < SPECS.length; i++) {
        const sp = SPECS[i];
        if (sp.action === 'hotkey' && sp.id !== 'hotkey' &&
            String(sp.params.mods || '') === String(modsStr) && String(sp.params.key || '') === String(key)) return i;
      }
    }
    for (let i = 0; i < SPECS.length; i++) if (SPECS[i].id === action) return i;
    return 0;
  }

  function initSelects() {
    SPECS.forEach(function (sp, i) {
      const o = document.createElement('option');
      o.value = String(i);
      o.textContent = sp.title;
      selAction.appendChild(o);
    });
    KEY_LABELS.forEach(function (lb, i) {
      const o = document.createElement('option');
      o.value = String(i);
      o.textContent = lb;
      selKey.appendChild(o);
    });
  }

  function buildColorSwatches() {
    colorRow.textContent = '';
    colorEls = [];
    PALETTE.forEach(function (color) {
      const el = document.createElement('button');
      el.type = 'button';
      el.className = 'swatch';
      el.style.background = hexColor(color);
      el.setAttribute('aria-label', hexColor(color));
      el.addEventListener('click', function () { selectColor(color, true); });
      colorRow.appendChild(el);
      colorEls.push({ el: el, color: color });
    });
  }

  function styleColorSwatches() {
    colorEls.forEach(function (c) { c.el.classList.toggle('sel', c.color === selectedColor); });
  }

  function scrollRowTo(row, el) {
    if (!row || !el) return;
    const rr = row.getBoundingClientRect();
    const er = el.getBoundingClientRect();
    const delta = (er.left + er.width / 2) - (rr.left + rr.width / 2);
    const target = Math.max(0, row.scrollLeft + delta);
    try { row.scrollTo({ left: target, behavior: 'smooth' }); } catch (e) { row.scrollLeft = target; }
  }

  function scrollColorIntoView() {
    for (let i = 0; i < colorEls.length; i++) {
      if (colorEls[i].color === selectedColor) { scrollRowTo(colorRow, colorEls[i].el); break; }
    }
  }

  function buildIconChips() {
    iconRow.textContent = '';
    iconEls = [];
    const icons = ICONS.slice();
    if (selectedIcon && icons.indexOf(selectedIcon) < 0) icons.unshift(selectedIcon);
    icons.forEach(function (icon) {
      const el = document.createElement('button');
      el.type = 'button';
      el.className = 'icon-chip';
      el.appendChild(makePixelIcon(icon));
      el.addEventListener('click', function () { selectIcon(icon, true); });
      iconRow.appendChild(el);
      iconEls.push({ el: el, icon: icon });
    });
  }

  function styleIconChips() {
    iconEls.forEach(function (c) { c.el.classList.toggle('sel', c.icon === selectedIcon); });
  }

  function scrollIconIntoView() {
    for (let i = 0; i < iconEls.length; i++) {
      if (iconEls[i].icon === selectedIcon) { scrollRowTo(iconRow, iconEls[i].el); break; }
    }
  }

  function selectIcon(icon, user) {
    selectedIcon = icon || DEFAULT_ICON;
    if (user) iconTouched = true;
    styleIconChips();
    scrollIconIntoView();
    updatePreview();
  }

  function selectColor(color, user) {
    selectedColor = color;
    if (user) colorTouched = true;
    styleColorSwatches();
    scrollColorIntoView();
    updatePreview();
  }

  function initMods() {
    modEls = Array.prototype.slice.call(modRow.querySelectorAll('.mod-chip'));
    modEls.forEach(function (el, i) {
      el.addEventListener('click', function () {
        mods[i] = !mods[i];
        updateModChips();
      });
    });
  }

  function updateModChips() {
    modEls.forEach(function (el, i) { el.classList.toggle('sel', !!mods[i]); });
  }

  function anyMod() { return mods.some(Boolean); }

  function parseHotkeyParams(params) {
    mods = [false, false, false, false];
    const modsStr = params && params.mods ? String(params.mods) : '';
    if (modsStr.length > 0) {
      modsStr.split(',').forEach(function (part) {
        const m = part.trim().toLowerCase();
        for (let i = 0; i < MOD_NAMES.length; i++) if (MOD_NAMES[i] === m) mods[i] = true;
      });
    }
    let key = params && params.key ? String(params.key) : 'M';
    if (!key) key = 'M';
    keyIdx = keyIndex(key.toUpperCase());
  }

  function updatePreview() {
    const label = etLabel.value.trim() || 'Кнопка';
    const isVol = editingServer ? !!(editing && isVolumeButton(editing)) : currentSpec.action === 'volume';
    preview.classList.toggle('tile-volume', !!isVol);
    preview.classList.toggle('preview-volume', !!isVol);
    tileAccentStyle(preview, selectedColor);
    if (isVol) {
      const lv = volumeState.known ? volumeState.level : 68;
      const muted = volumeState.known ? volumeState.muted : false;
      const p = rgbParts(selectedColor);
      preview.style.setProperty('--vol-rgb', p[0] + ',' + p[1] + ',' + p[2]);
      setVolumeVisual(preview, lv, muted);
      const num = preview.querySelector('.vol-num');
      if (num) num.textContent = String(lv);
      renderPixelInto(previewIcon, volumeIconFor(selectedIcon, lv, muted));
    } else {
      preview.style.removeProperty('--vol');
      preview.style.removeProperty('--vol-rgb');
      preview.classList.remove('muted', 'is-zero', 'is-full');
      renderPixelInto(previewIcon, selectedIcon || DEFAULT_ICON);
    }
    previewLabel.textContent = label;
  }

  function applySpec(spec, fromUser) {
    binding = true;
    currentSpec = spec;
    const pos = SPECS.indexOf(spec);
    if (Number(selAction.value) !== pos) selAction.value = String(pos);
    if (!labelTouched || etLabel.value.trim().length === 0) etLabel.value = spec.defaultLabel;
    if (!iconTouched) {
      selectedIcon = spec.defaultIcon;
      styleIconChips();
      scrollIconIntoView();
    }
    if (!colorTouched) {
      selectedColor = spec.defaultColor;
      styleColorSwatches();
      scrollColorIntoView();
    }
    if (fromUser && !editing) {
      if (spec.paramKind === KIND_RUN) {
        if (etTarget.value.trim().length === 0) etTarget.value = 'notepad.exe';
        if (etWindow.value.trim().length === 0) etWindow.value = 'notepad';
      } else if (spec.paramKind === KIND_HOTKEY || spec.paramKind === KIND_APP_HOTKEY) {
        if (spec.paramKind === KIND_APP_HOTKEY && etAppWindow.value.trim().length === 0) etAppWindow.value = 'notepad.exe';
        if (!anyMod()) mods[0] = true;
        if (keyIdx === 0) {
          keyIdx = keyIndex('M');
          selKey.value = String(keyIdx);
        }
      }
    }
    binding = false;
    if (editingServer) {
      paramsRun.hidden = true;
      paramsAppHotkey.hidden = true;
      paramsHotkey.hidden = true;
      actionHint.textContent = SERVER_BUTTON_HINT;
    } else {
      paramsRun.hidden = spec.paramKind !== KIND_RUN;
      paramsAppHotkey.hidden = spec.paramKind !== KIND_APP_HOTKEY;
      paramsHotkey.hidden = !(spec.paramKind === KIND_HOTKEY || spec.paramKind === KIND_APP_HOTKEY);
      actionHint.textContent = spec.hint;
    }
    updateModChips();
    updatePreview();
  }

  function openEditor(b, isServer) {
    editing = b || null;
    editingServer = !!(editing && isServer);
    labelTouched = !!editing;
    iconTouched = !!editing;
    colorTouched = !!editing;
    mods = [false, false, false, false];
    editorTitle.textContent = editing ? 'Изменить кнопку' : 'Новая кнопка';
    editorAction.hidden = editingServer;
    btnDelete.hidden = !editing || editingServer;
    let specIdx;
    if (editing) {
      etLabel.value = editing.label || '';
      selectedIcon = editing.icon || DEFAULT_ICON;
      selectedColor = typeof editing.color === 'number' ? editing.color : 0xFF3B82F6;
      specIdx = indexOfSpec(editing.specId, editing.action, editing.params || {});
      etTarget.value = (editing.params && editing.params.target) || '';
      etWindow.value = (editing.params && editing.params.window) || '';
      etAppWindow.value = (editing.params && editing.params.window) || '';
      parseHotkeyParams(editing.params || {});
    } else {
      specIdx = 0;
      etLabel.value = SPECS[0].defaultLabel;
      selectedIcon = SPECS[0].defaultIcon;
      selectedColor = SPECS[0].defaultColor;
      etTarget.value = '';
      etWindow.value = '';
      etAppWindow.value = '';
      keyIdx = 0;
    }
    currentSpec = SPECS[specIdx];
    buildIconChips();
    styleIconChips();
    styleColorSwatches();
    updateModChips();
    binding = true;
    selAction.value = String(specIdx);
    selKey.value = String(keyIdx);
    binding = false;
    applySpec(currentSpec, false);
    openSheet(editorOverlay);
    editorBody.scrollTop = 0;
    requestAnimationFrame(function () {
      editorBody.scrollTop = 0;
      scrollIconIntoView();
      scrollColorIntoView();
    });
  }

  async function saveEditor() {
    const label = etLabel.value.trim();
    if (!label) { toast('Введите название кнопки'); etLabel.focus(); return; }
    if (editingServer) {
      if (!editing || btnSave.disabled) return;
      btnSave.disabled = true;
      try {
        const r = await api('/api/button', {
          token: token,
          clientId: clientId,
          device: device,
          id: editing.id,
          label: label,
          icon: selectedIcon,
          color: selectedColor
        }, 6000);
        if (r && r.ok) {
          if (r.programs) applyServerButtons(r.programs);
          closeSheet(editorOverlay);
          toast('Кнопка сохранена');
        } else {
          toast((r && r.error) || 'Не удалось сохранить кнопку');
        }
      } catch (e) {
        toast('Нет связи с ПК');
      } finally {
        btnSave.disabled = false;
      }
      return;
    }
    const spec = currentSpec;
    const params = {};
    if (spec.paramKind === KIND_RUN) {
      const target = etTarget.value.trim();
      if (!target) { toast('Укажите программу, файл или ссылку'); etTarget.focus(); return; }
      params.target = target;
      const win = etWindow.value.trim();
      if (win.length > 0) params.window = win;
      if (editing && editing.params && editing.params.args) params.args = editing.params.args;
    } else if (spec.paramKind === KIND_HOTKEY || spec.paramKind === KIND_APP_HOTKEY) {
      if (spec.paramKind === KIND_APP_HOTKEY) {
        const win = etAppWindow.value.trim();
        if (!win) { toast('Укажите программу или окно'); etAppWindow.focus(); return; }
        params.window = win;
      }
      const selected = [];
      for (let i = 0; i < MOD_NAMES.length; i++) if (mods[i]) selected.push(MOD_NAMES[i]);
      params.mods = selected.join(',');
      params.key = KEY_NAMES[keyIdx] || 'A';
    } else {
      Object.keys(spec.params).forEach(function (k) { params[k] = spec.params[k]; });
    }
    const btn = editing || { id: uid(), label: '', icon: DEFAULT_ICON, color: 0xFF3B82F6, specId: '', action: '', params: {} };
    btn.label = label;
    btn.icon = selectedIcon;
    btn.color = selectedColor;
    btn.specId = spec.id;
    btn.action = spec.action;
    btn.params = params;
    const idx = buttons.findIndex(function (x) { return x.id === btn.id; });
    const added = idx < 0;
    if (added) buttons.push(btn);
    else buttons[idx] = btn;
    saveButtons();
    renderGrid();
    closeSheet(editorOverlay);
    toast(added ? 'Кнопка добавлена' : 'Кнопка сохранена');
    if (spec.action === 'volume') requestVolumeGet();
  }

  function deleteEditing() {
    if (!editing) return;
    const id = editing.id;
    buttons = buttons.filter(function (x) { return x.id !== id; });
    saveButtons();
    renderGrid();
    closeSheet(editorOverlay);
    toast('Кнопка удалена');
  }

  // ---------- profiles UI ----------
  let pendingDeleteProfileId = null;
  let editingProfileId = null;
  let profileCopyCurrent = false;

  function profileHintText(p) {
    const n = p && Array.isArray(p.buttons) ? p.buttons.length : 0;
    if (n <= 0) return 'нет своих кнопок';
    const mod100 = n % 100;
    const mod10 = n % 10;
    let word;
    if (mod100 >= 11 && mod100 <= 14) word = 'кнопок';
    else if (mod10 === 1) word = 'кнопка';
    else if (mod10 >= 2 && mod10 <= 4) word = 'кнопки';
    else word = 'кнопок';
    return n + ' ' + word;
  }

  function persistCurrentProfile() {
    saveButtons();
    saveOrder();
  }

  function loadActiveProfileIntoDeck() {
    buttons = loadButtons();
    tileOrder = loadOrder();
    editMode = false;
    applyEditModeUi();
    renderProfileBar();
    renderGrid();
    if (scrollEl) scrollEl.scrollTop = 0;
    if (hasVolumeTile()) requestVolumeGet();
  }

  function scrollActiveProfileChip(onlyIfClipped) {
    if (!profileChips) return;
    const target = profileChips.querySelector('.profile-chip.active');
    if (!target) return;
    requestAnimationFrame(function () {
      if (!target.parentNode) return;
      const cr = profileChips.getBoundingClientRect();
      const tr = target.getBoundingClientRect();
      if (onlyIfClipped && tr.left >= cr.left + 2 && tr.right <= cr.right - 2) return;
      let left;
      if (!onlyIfClipped) {
        left = profileChips.scrollLeft + (tr.left - cr.left) - 12;
      } else if (tr.left < cr.left + 2) {
        left = profileChips.scrollLeft + (tr.left - cr.left) - 12;
      } else {
        left = profileChips.scrollLeft + (tr.right - cr.right) + 12;
      }
      const max = Math.max(0, profileChips.scrollWidth - profileChips.clientWidth);
      left = Math.max(0, Math.min(left, max));
      if (Math.abs(profileChips.scrollLeft - left) > 1) {
        try { profileChips.scrollTo({ left: left, behavior: 'smooth' }); }
        catch (e) { profileChips.scrollLeft = left; }
      }
    });
  }

  function renderProfileBar() {
    if (!profileChips) return;
    const st = loadProfileState();
    profileChips.textContent = '';
    st.profiles.forEach(function (p) {
      const active = p.id === st.active;
      const chip = document.createElement('button');
      chip.type = 'button';
      chip.className = 'profile-chip' + (active ? ' active' : '');
      chip.textContent = p.name;
      chip.setAttribute('data-profile-id', p.id);
      chip.setAttribute('aria-label', (active ? 'Активный профиль ' : 'Профиль ') + p.name);
      chip.setAttribute('aria-pressed', active ? 'true' : 'false');
      chip.addEventListener('click', function () {
        if (active) openProfilesDialog();
        else switchProfile(p.id);
      });
      profileChips.appendChild(chip);
    });
    scrollActiveProfileChip(false);
  }

  function switchProfile(id) {
    if (id == null) return;
    const activeId = loadProfileState().active;
    if (id === activeId) {
      if (!profilesOverlay.hidden) refreshProfilesDialog();
      return;
    }
    persistCurrentProfile();
    if (!setActiveProfile(id)) return;
    loadActiveProfileIntoDeck();
    const now = getActiveProfile();
    if (now) toast('Профиль · ' + now.name);
    if (!profilesOverlay.hidden) refreshProfilesDialog();
  }

  function deleteProfileById(id) {
    if (id == null) return;
    const activeId = loadProfileState().active;
    const deletingActive = id === activeId;
    persistCurrentProfile();
    const ok = deleteProfile(id);
    if (!ok) {
      if (!profilesOverlay.hidden) refreshProfilesDialog();
      return;
    }
    if (deletingActive) {
      loadActiveProfileIntoDeck();
    } else {
      renderProfileBar();
    }
    toast('Профиль удалён');
    if (!profilesOverlay.hidden) refreshProfilesDialog();
  }

  function makeProfileActionIcon(icon) {
    const svg = makePixelIcon(icon);
    svg.setAttribute('class', 'ic ic-sm');
    return svg;
  }

  function buildProfileRow(p, count, active) {
    const row = document.createElement('div');
    row.className = 'profile-row' + (active ? ' sel' : '');
    row.setAttribute('data-profile-id', p.id);

    const main = document.createElement('button');
    main.type = 'button';
    main.className = 'profile-row-main';
    main.setAttribute('aria-label', 'Профиль ' + p.name);
    const txt = document.createElement('span');
    txt.className = 'profile-row-text';
    const nm = document.createElement('span');
    nm.className = 'profile-row-name';
    nm.textContent = p.name;
    const hint = document.createElement('span');
    hint.className = 'profile-row-hint';
    hint.textContent = (active ? 'Активный · ' : '') + profileHintText(p);
    txt.appendChild(nm);
    txt.appendChild(hint);
    main.appendChild(txt);
    main.addEventListener('click', function () {
      pendingDeleteProfileId = null;
      switchProfile(p.id);
    });
    row.appendChild(main);

    const edit = document.createElement('button');
    edit.type = 'button';
    edit.className = 'icon-btn icon-btn-sm profile-icon-btn';
    edit.setAttribute('aria-label', 'Переименовать профиль ' + p.name);
    edit.setAttribute('title', 'Переименовать');
    edit.appendChild(makeProfileActionIcon('✎'));
    edit.addEventListener('click', function () {
      pendingDeleteProfileId = null;
      openRenameProfileDialog(p.id);
    });
    row.appendChild(edit);

    if (count > 1) {
      const del = document.createElement('button');
      del.type = 'button';
      del.className = 'icon-btn icon-btn-sm profile-icon-btn danger';
      del.setAttribute('aria-label', 'Удалить профиль ' + p.name);
      del.setAttribute('title', 'Удалить');
      del.appendChild(makeProfileActionIcon('🗑'));
      del.addEventListener('click', function () {
        pendingDeleteProfileId = p.id;
        refreshProfilesDialog();
      });
      row.appendChild(del);
    }
    return row;
  }

  function buildProfileConfirmRow(p) {
    const box = document.createElement('div');
    box.className = 'profile-confirm';
    box.setAttribute('data-profile-id', p.id);
    const title = document.createElement('div');
    title.className = 'profile-confirm-title';
    title.textContent = 'Удалить профиль «' + p.name + '»?';
    const sub = document.createElement('div');
    sub.className = 'profile-confirm-sub';
    sub.textContent = 'Свои кнопки и порядок плиток этого профиля будут удалены.';
    const actions = document.createElement('div');
    actions.className = 'profile-confirm-actions';
    const cancel = document.createElement('button');
    cancel.type = 'button';
    cancel.className = 'btn btn-ghost';
    cancel.textContent = 'ОТМЕНА';
    cancel.addEventListener('click', function () {
      pendingDeleteProfileId = null;
      refreshProfilesDialog();
    });
    const del = document.createElement('button');
    del.type = 'button';
    del.className = 'btn btn-ghost btn-danger';
    del.textContent = 'УДАЛИТЬ';
    del.addEventListener('click', function () {
      pendingDeleteProfileId = null;
      deleteProfileById(p.id);
    });
    actions.appendChild(cancel);
    actions.appendChild(del);
    box.appendChild(title);
    box.appendChild(sub);
    box.appendChild(actions);
    return box;
  }

  function refreshProfilesDialog() {
    if (!profilesList) return;
    const st = loadProfileState();
    const profiles = st.profiles;
    const activeId = st.active;
    if (pendingDeleteProfileId != null && !findProfileById(st, pendingDeleteProfileId)) {
      pendingDeleteProfileId = null;
    }
    profilesList.textContent = '';
    const count = profiles.length;
    for (let i = 0; i < count; i++) {
      const p = profiles[i];
      if (pendingDeleteProfileId != null && p.id === pendingDeleteProfileId) {
        profilesList.appendChild(buildProfileConfirmRow(p));
      } else {
        profilesList.appendChild(buildProfileRow(p, count, p.id === activeId));
      }
    }
    if (count <= 1) {
      const note = document.createElement('p');
      note.className = 'profile-single-note';
      note.textContent = 'Единственный профиль удалить нельзя — создайте новый, чтобы переключаться между сценариями.';
      profilesList.appendChild(note);
    }
  }

  function openProfilesDialog() {
    if (!profilesOverlay) return;
    if (!profilesOverlay.hidden && profilesOverlay.classList.contains('show')) {
      refreshProfilesDialog();
      return;
    }
    pendingDeleteProfileId = null;
    refreshProfilesDialog();
    openSheet(profilesOverlay);
  }

  function showProfileEditError(msg) {
    if (!profileEditError) return;
    if (!msg) {
      profileEditError.textContent = '';
      profileEditError.hidden = true;
    } else {
      profileEditError.textContent = msg;
      profileEditError.hidden = false;
    }
  }

  function renderProfileSourceChips() {
    if (btnSourceEmpty) {
      btnSourceEmpty.classList.toggle('sel', !profileCopyCurrent);
      btnSourceEmpty.setAttribute('aria-pressed', !profileCopyCurrent ? 'true' : 'false');
    }
    if (btnSourceCopy) {
      btnSourceCopy.classList.toggle('sel', profileCopyCurrent);
      btnSourceCopy.setAttribute('aria-pressed', profileCopyCurrent ? 'true' : 'false');
    }
  }

  function openNewProfileDialog() {
    editingProfileId = null;
    profileCopyCurrent = false;
    profileEditTitle.textContent = 'Новый профиль';
    btnProfileSave.textContent = 'СОЗДАТЬ';
    profileSourceSection.hidden = false;
    renderProfileSourceChips();
    showProfileEditError('');
    etProfileName.value = suggestProfileName();
    openSheet(profileEditOverlay);
  }

  function openRenameProfileDialog(id) {
    const target = findProfileById(loadProfileState(), id);
    if (!target) return;
    editingProfileId = id;
    profileEditTitle.textContent = 'Переименовать профиль';
    btnProfileSave.textContent = 'СОХРАНИТЬ';
    profileSourceSection.hidden = true;
    showProfileEditError('');
    etProfileName.value = target.name;
    openSheet(profileEditOverlay);
    try { etProfileName.setSelectionRange(target.name.length, target.name.length); } catch (e) {}
  }

  function attemptSaveProfile() {
    const clean = normalizeProfileName(etProfileName.value);
    if (!clean) {
      showProfileEditError('Введите название профиля');
      return;
    }
    if (profileNameTaken(clean, editingProfileId)) {
      showProfileEditError('Профиль с таким названием уже есть');
      return;
    }
    const createMode = editingProfileId == null;
    const copy = profileCopyCurrent;
    const id = editingProfileId;
    closeSheet(profileEditOverlay);
    if (createMode) {
      persistCurrentProfile();
      const created = createProfile(clean, copy);
      pendingDeleteProfileId = null;
      loadActiveProfileIntoDeck();
      toast('Профиль создан · ' + (created ? created.name : clean));
      if (!profilesOverlay.hidden) refreshProfilesDialog();
    } else if (renameProfile(id, clean)) {
      renderProfileBar();
      toast('Профиль переименован');
      if (!profilesOverlay.hidden) refreshProfilesDialog();
    }
  }

  function updateProfilesHint() {
    if (!profilesHint) return;
    const st = loadProfileState();
    const active = findProfileById(st, st.active) || st.profiles[0];
    profilesHint.textContent = 'Профилей: ' + st.profiles.length + (active ? ' · «' + active.name + '»' : '');
  }

  // ---------- events ----------
  function bindEvents() {
    btnSettings.addEventListener('click', function () { openSettingsSheet(); });
    btnSettingsClose.addEventListener('click', function () { closeSheet(settingsOverlay); });
    btnEdit.addEventListener('click', function () { toggleEditMode(!editMode); });
    offlineBanner.addEventListener('click', function () { openConnectSheet(''); });
    btnOpenConnect.addEventListener('click', function () {
      closeSheet(settingsOverlay);
      openConnectSheet('');
    });
    sizeRow.addEventListener('click', function (ev) {
      let el = ev.target;
      while (el && el !== sizeRow && !(el.classList && el.classList.contains('size-opt'))) el = el.parentNode;
      if (!el || el === sizeRow) return;
      setTileSize(Number(el.getAttribute('data-size')));
    });
    btnOpenProfiles.addEventListener('click', function () {
      closeSheet(settingsOverlay);
      openProfilesDialog();
    });
    btnProfileAdd.addEventListener('click', openNewProfileDialog);
    btnProfilesClose.addEventListener('click', function () { closeSheet(profilesOverlay); });
    btnProfilesDone.addEventListener('click', function () { closeSheet(profilesOverlay); });
    btnProfileNew.addEventListener('click', openNewProfileDialog);
    btnSourceEmpty.addEventListener('click', function () {
      profileCopyCurrent = false;
      renderProfileSourceChips();
    });
    btnSourceCopy.addEventListener('click', function () {
      profileCopyCurrent = true;
      renderProfileSourceChips();
    });
    etProfileName.addEventListener('input', function () { showProfileEditError(''); });
    etProfileName.addEventListener('keydown', function (ev) {
      if (ev.key === 'Enter') { ev.preventDefault(); attemptSaveProfile(); }
    });
    btnProfileCancel.addEventListener('click', function () { closeSheet(profileEditOverlay); });
    btnProfileSave.addEventListener('click', attemptSaveProfile);
    profilesOverlay.addEventListener('click', function (ev) {
      if (ev.target === profilesOverlay) closeSheet(profilesOverlay);
    });
    profileEditOverlay.addEventListener('click', function (ev) {
      if (ev.target === profileEditOverlay) closeSheet(profileEditOverlay);
    });
    bindSheetHandle(profilesOverlay, function () { closeSheet(profilesOverlay); });
    bindSheetHandle(profileEditOverlay, function () { closeSheet(profileEditOverlay); });

    btnConnectClose.addEventListener('click', function () { closeSheet(connectOverlay); });
    btnConnectCancel.addEventListener('click', function () { closeSheet(connectOverlay); });
    btnConnectSubmit.addEventListener('click', submitConnect);
    etCode.addEventListener('input', function () {
      const v = etCode.value.replace(/\D/g, '').slice(0, 6);
      if (v !== etCode.value) etCode.value = v;
      renderLedCode(codeLed, v);
    });
    etCode.addEventListener('keydown', function (ev) {
      if (ev.key === 'Enter') { ev.preventDefault(); submitConnect(); }
    });

    etLabel.addEventListener('input', function () {
      if (binding) return;
      labelTouched = true;
      updatePreview();
    });
    selAction.addEventListener('change', function () {
      if (binding) return;
      const sp = SPECS[Number(selAction.value)];
      if (!sp || sp === currentSpec) return;
      applySpec(sp, true);
    });
    selKey.addEventListener('change', function () {
      if (binding) return;
      keyIdx = Number(selKey.value) || 0;
    });

    btnCancel.addEventListener('click', function () { closeSheet(editorOverlay); });
    btnSave.addEventListener('click', saveEditor);
    btnDelete.addEventListener('click', deleteEditing);

    btnPowerClose.addEventListener('click', closePowerConfirm);
    btnPowerCancel.addEventListener('click', closePowerConfirm);
    btnPowerConfirm.addEventListener('click', confirmPower);

    connectOverlay.addEventListener('click', function (ev) {
      if (ev.target === connectOverlay) closeSheet(connectOverlay);
    });
    editorOverlay.addEventListener('click', function (ev) {
      if (ev.target === editorOverlay) closeSheet(editorOverlay);
    });
    powerOverlay.addEventListener('click', function (ev) {
      if (ev.target === powerOverlay) closePowerConfirm();
    });
    settingsOverlay.addEventListener('click', function (ev) {
      if (ev.target === settingsOverlay) closeSheet(settingsOverlay);
    });

    bindSheetHandle(connectOverlay, function () { closeSheet(connectOverlay); });
    bindSheetHandle(editorOverlay, function () { closeSheet(editorOverlay); });
    bindSheetHandle(powerOverlay, function () { closePowerConfirm(); });
    bindSheetHandle(settingsOverlay, function () { closeSheet(settingsOverlay); });

    document.addEventListener('keydown', function (ev) {
      if (ev.key !== 'Escape') return;
      if (!profileEditOverlay.hidden && profileEditOverlay.classList.contains('show')) { closeSheet(profileEditOverlay); return; }
      if (!profilesOverlay.hidden && profilesOverlay.classList.contains('show')) { closeSheet(profilesOverlay); return; }
      if (!powerOverlay.hidden) closePowerConfirm();
      if (!settingsOverlay.hidden) closeSheet(settingsOverlay);
    });

    document.addEventListener('visibilitychange', function () {
      if (!document.hidden && token) checkConnection(false);
    });
    window.addEventListener('focus', function () {
      if (token && connState === 'online') requestVolumeGet();
    });
    window.addEventListener('resize', function () {
      layoutDeckGrid();
      scrollActiveProfileChip(true);
    });
    window.addEventListener('orientationchange', function () {
      setTimeout(function () {
        layoutDeckGrid();
        scrollActiveProfileChip(true);
      }, 60);
    });
  }

  // ---------- theme (synced with PC server) ----------
  const THEMES = [
    { id: 'cyan', name: 'Кибер', accent: '#6AD3FF', hint: 'Точки · моноширинный · округлые формы' },
    { id: 'marathon', name: 'Marathon', accent: '#C2FE0B', hint: 'Сканирование · узкий шрифт · срезы' },
    { id: 'amber', name: 'Янтарь', accent: '#FFB454', hint: 'CRT · шрифт с засечками · капсулы' },
    { id: 'violet', name: 'Неон', accent: '#C08BFF', hint: 'Ретро-сетка · тонкий шрифт · трубки' },
    { id: 'crimson', name: 'Рубин', accent: '#FF5C7E', hint: 'Угли · тяжёлый шрифт · гранёные углы' }
  ];
  const THEME_BACKDROP = { cyan: 'dots', marathon: 'scan', amber: 'crt', violet: 'grid', crimson: 'embers' };
  let currentTheme = '';
  let backdropMode = 'dots';
  let backdropRedraw = null;
  function applyTheme(name) {
    let t = String(name || '').trim().toLowerCase();
    if (!/^[a-z]+$/.test(t)) t = 'cyan';
    if (t === currentTheme) return;
    currentTheme = t;
    backdropMode = THEME_BACKDROP[t] || 'dots';
    try {
      if (t === 'cyan') document.documentElement.removeAttribute('data-theme');
      else document.documentElement.setAttribute('data-theme', t);
    } catch (e) {}
    LS.set(STORE_THEME, t);
    try {
      const bg = getComputedStyle(document.documentElement).getPropertyValue('--bg').trim() || '#05070A';
      const meta = document.querySelector('meta[name="theme-color"]');
      if (meta) meta.setAttribute('content', bg);
    } catch (e) {}
    refreshDotColors();
    if (backdropRedraw) { try { backdropRedraw(); } catch (e) {} }
    kickVolumeWaves();
    if (themeList && settingsOverlay && !settingsOverlay.hidden) renderThemeList();
  }

  function renderThemeList() {
    if (!themeList) return;
    themeList.textContent = '';
    THEMES.forEach(function (t) {
      const sel = t.id === currentTheme;
      const row = document.createElement('button');
      row.type = 'button';
      row.className = 'theme-row' + (sel ? ' sel' : '');
      row.setAttribute('data-theme-option', t.id);
      row.setAttribute('aria-pressed', sel ? 'true' : 'false');
      const sw = document.createElement('span');
      sw.className = 'theme-swatch';
      sw.style.background = t.accent;
      sw.style.color = t.accent;
      const txt = document.createElement('span');
      txt.className = 'theme-text';
      const nm = document.createElement('span');
      nm.className = 'theme-name';
      nm.textContent = t.name;
      const hint = document.createElement('span');
      hint.className = 'theme-hint';
      hint.textContent = t.hint;
      txt.appendChild(nm);
      txt.appendChild(hint);
      const chk = document.createElement('span');
      chk.className = 'theme-check';
      if (sel) {
        const svg = makePixelIcon('✓');
        svg.setAttribute('class', 'ic ic-sm');
        chk.appendChild(svg);
      }
      row.appendChild(sw);
      row.appendChild(txt);
      row.appendChild(chk);
      row.addEventListener('click', function () { chooseTheme(t.id); });
      themeList.appendChild(row);
    });
  }

  function renderSizeOptions() {
    if (!sizeRow) return;
    const opts = sizeRow.querySelectorAll('.size-opt');
    for (let i = 0; i < opts.length; i++) {
      const sel = Number(opts[i].getAttribute('data-size')) === tileSize;
      opts[i].classList.toggle('sel', sel);
      opts[i].setAttribute('aria-pressed', sel ? 'true' : 'false');
    }
  }

  function setTileSize(size) {
    const next = normalizeTileSize(size);
    if (next === tileSize) return;
    tileSize = next;
    LS.set(STORE_TILE_SIZE, String(tileSize));
    renderSizeOptions();
    layoutDeckGrid();
  }

  function openSettingsSheet() {
    renderThemeList();
    renderSizeOptions();
    updateConnectHint();
    updateProfilesHint();
    openSheet(settingsOverlay);
  }

  async function chooseTheme(id) {
    let t = null;
    for (let i = 0; i < THEMES.length; i++) {
      if (THEMES[i].id === id) { t = THEMES[i]; break; }
    }
    if (!t) return;
    const changed = t.id !== currentTheme;
    applyTheme(t.id);
    renderThemeList();
    if (changed) toast('Тема · ' + t.name);
    if (!token) return;
    try {
      const r = await api('/api/theme', { token: token, clientId: clientId, device: device, theme: t.id }, 6000);
      if (r && r.ok && r.theme) {
        applyTheme(r.theme);
        renderThemeList();
      } else if (r && !r.ok && r.error) {
        toast(r.error);
      }
    } catch (e) {
    }
  }

  // ---------- animated backdrop (same algorithms as the PC window) ----------
  const DOT_LEVELS = 40;
  let DOT_COLORS = [];
  let DOT_HALO_COLOR = 'rgba(246,250,255,' + (38 / 255).toFixed(3) + ')';
  let BACKDROP_COLORS = { accent: [106, 211, 255], bright: [246, 250, 255], glow: [64, 160, 255] };

  function rgba(rgb, a) {
    if (a < 0) a = 0; else if (a > 1) a = 1;
    return 'rgba(' + rgb[0] + ',' + rgb[1] + ',' + rgb[2] + ',' + a.toFixed(3) + ')';
  }

  function cssRgbTriplet(name) {
    try {
      const v = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
      const m = v.match(/^#([0-9a-f]{6})$/i);
      if (m) {
        const n = parseInt(m[1], 16);
        return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
      }
      const m2 = v.match(/^(\d+)\s*,\s*(\d+)\s*,\s*(\d+)$/);
      if (m2) return [Number(m2[1]), Number(m2[2]), Number(m2[3])];
    } catch (e) {}
    return null;
  }

  function refreshDotColors() {
    const acc = cssRgbTriplet('--accent') || [106, 211, 255];
    const bright = cssRgbTriplet('--bright') || [246, 250, 255];
    const baseR = Math.round(acc[0] + (255 - acc[0]) * 0.3);
    const baseG = Math.round(acc[1] + (255 - acc[1]) * 0.3);
    const baseB = Math.round(acc[2] + (255 - acc[2]) * 0.3);
    const arr = [];
    for (let i = 0; i < DOT_LEVELS; i++) {
      const v = i / (DOT_LEVELS - 1);
      const mix = v * v;
      const a = Math.round(13 + 122 * Math.pow(v, 0.85)) / 255;
      arr.push('rgba(' + Math.round(255 - (255 - baseR) * mix) + ',' + Math.round(255 - (255 - baseG) * mix) + ',' + Math.round(255 - (255 - baseB) * mix) + ',' + a.toFixed(3) + ')');
    }
    DOT_COLORS = arr;
    DOT_HALO_COLOR = 'rgba(' + bright[0] + ',' + bright[1] + ',' + bright[2] + ',' + (38 / 255).toFixed(3) + ')';
    const glow = cssRgbTriplet('--glow-rgb') || [64, 160, 255];
    BACKDROP_COLORS = { accent: acc, bright: bright, glow: glow };
  }
  refreshDotColors();

  function dotPhase(gx, gy) {
    let h = (Math.imul(gx, 374761393) + Math.imul(gy, 668265263)) | 0;
    h = Math.imul(h ^ (h >>> 13), 1274126177);
    h ^= h >>> 16;
    return (h & 1023) * (Math.PI * 2 / 1024);
  }

  function hash01(n) {
    let h = Math.imul(n | 0, 374761393);
    h = Math.imul(h ^ (h >>> 13), 1274126177);
    h ^= h >>> 16;
    return (h & 0xFFFF) / 65535;
  }

  function initBackdrop() {
    const canvas = document.getElementById('dotField');
    if (!canvas || !canvas.getContext) return;
    const ctx = canvas.getContext('2d');
    let w = 0, h = 0, dpr = 1, cols = 0, rows = 0, total = 0;
    let xs = [], ys = [], phases = null, levels = null, haloX = null, haloY = null, haloN = 0;
    const buckets = [];
    for (let i = 0; i < DOT_LEVELS; i++) buckets.push([]);
    let stars = [], twinkles = [], embers = [], scanBlocks = [];

    function resize() {
      dpr = Math.min(window.devicePixelRatio || 1, 2.5);
      w = Math.max(1, window.innerWidth);
      h = Math.max(1, window.innerHeight);
      canvas.width = Math.round(w * dpr);
      canvas.height = Math.round(h * dpr);
      cols = w > 9 ? Math.ceil((w - 9) / 18) : 0;
      rows = h > 9 ? Math.ceil((h - 9) / 18) : 0;
      total = cols * rows;
      xs = new Array(cols);
      ys = new Array(rows);
      for (let c = 0; c < cols; c++) xs[c] = 9 + 18 * c;
      for (let r = 0; r < rows; r++) ys[r] = 9 + 18 * r;
      phases = new Float32Array(total);
      levels = new Uint8Array(total);
      haloX = new Float32Array(total);
      haloY = new Float32Array(total);
      for (let r = 0; r < rows; r++) {
        for (let c = 0; c < cols; c++) phases[r * cols + c] = dotPhase(c, r);
      }
      stars = [];
      twinkles = [];
      for (let i = 0; i < 90; i++) {
        stars.push({ x: hash01(i * 7 + 1) * w, y: hash01(i * 7 + 2) * h * 0.376, r: 0.5 + hash01(i * 7 + 3) * 0.9, a: 0.11 + hash01(i * 7 + 4) * 0.22 });
      }
      for (let i = 0; i < 16; i++) {
        twinkles.push({ x: hash01(i * 11 + 3) * w, y: hash01(i * 11 + 7) * h * 0.36, r: 0.8 + hash01(i * 11 + 1) * 1.0, ph: hash01(i * 11 + 5) * Math.PI * 2, sp: 1.2 + hash01(i * 11 + 9) * 2.2 });
      }
      embers = [];
      for (let i = 0; i < 56; i++) {
        embers.push({ h1: hash01(i * 5 + 1), h2: hash01(i * 5 + 2), h3: hash01(i * 5 + 3), h4: hash01(i * 5 + 4) });
      }
      scanBlocks = [];
      const scols = Math.floor(w / 24), srows = Math.floor(h / 24) + 1;
      for (let gy = 0; gy < srows; gy++) {
        for (let gx = 0; gx < scols; gx++) {
          const r = hash01(gx * 131 + gy * 977 + 17);
          if (r < 0.045) scanBlocks.push({ x: gx * 24 + 9, y: gy * 24 + 9, sp: 1.4 + r * 40, ph: r * 91 });
        }
      }
    }

    function drawDots(t) {
      if (!total) return;
      const p1 = t * 1.15, p2 = t * 0.85, p3 = t * 2.1, p4 = t * 0.5;
      haloN = 0;
      for (let r = 0; r < rows; r++) {
        const y = ys[r];
        const row = r * cols;
        for (let c = 0; c < cols; c++) {
          const x = xs[c];
          const wa = Math.sin((x + y * 0.62) * 0.054 - p1);
          const wb = Math.sin((x * 0.78 - y) * 0.047 + p2);
          let ca = 0, cb = 0;
          if (wa > 0) { const a2 = wa * wa; ca = a2 * a2 * wa; }
          if (wb > 0) { const b2 = wb * wb; cb = b2 * b2 * wb; }
          const tw = Math.sin(p3 + phases[row + c]);
          let sp = 0;
          if (tw > 0) { const s2 = tw * tw; const s4 = s2 * s2; const s8 = s4 * s4; sp = s8 * s8; }
          const breath = 0.5 + 0.5 * Math.sin(y * 0.05 + x * 0.012 + p4);
          let v = 0.80 * ca + 0.55 * cb + 0.66 * sp + 0.07 * breath;
          if (v > 1) v = 1;
          const li = (v * (DOT_LEVELS - 1) + 0.5) | 0;
          levels[row + c] = li;
          if (li > 22) { haloX[haloN] = x - 1; haloY[haloN] = y - 1; haloN++; }
        }
      }
      if (haloN > 0) {
        ctx.fillStyle = DOT_HALO_COLOR;
        ctx.beginPath();
        for (let i = 0; i < haloN; i++) ctx.rect(haloX[i], haloY[i], 3, 3);
        ctx.fill();
      }
      for (let l = 0; l < DOT_LEVELS; l++) buckets[l].length = 0;
      for (let r = 0; r < rows; r++) {
        const y = ys[r];
        const row = r * cols;
        for (let c = 0; c < cols; c++) buckets[levels[row + c]].push(xs[c], y);
      }
      for (let l = 0; l < DOT_LEVELS; l++) {
        const bk = buckets[l];
        if (!bk.length) continue;
        ctx.fillStyle = DOT_COLORS[l];
        ctx.beginPath();
        for (let i = 0; i < bk.length; i += 2) ctx.rect(bk[i], bk[i + 1], 1, 1);
        ctx.fill();
      }
    }

    function drawScan(t) {
      const acc = BACKDROP_COLORS.accent;
      ctx.lineWidth = 1;
      ctx.strokeStyle = 'rgba(255,255,255,0.035)';
      ctx.beginPath();
      for (let x = 0.5; x < w; x += 24) { ctx.moveTo(x, 0); ctx.lineTo(x, h); }
      for (let y = 0.5; y < h; y += 24) { ctx.moveTo(0, y); ctx.lineTo(w, y); }
      ctx.stroke();
      ctx.strokeStyle = rgba(acc, 58 / 255);
      ctx.beginPath();
      for (let y = 96; y < h; y += 96) {
        for (let x = 96; x < w; x += 96) {
          ctx.moveTo(x - 5, y + 0.5); ctx.lineTo(x + 5, y + 0.5);
          ctx.moveTo(x + 0.5, y - 5); ctx.lineTo(x + 0.5, y + 5);
        }
      }
      ctx.stroke();
      const period = 3.4;
      let phase = (t / period) % 1;
      if (phase < 0) phase += 1;
      const yb = phase * (h + 180) - 90;
      const trailH = 96;
      if (yb > -trailH && yb - trailH < h) {
        const g = ctx.createLinearGradient(0, yb - trailH, 0, yb);
        g.addColorStop(0, rgba(acc, 0));
        g.addColorStop(1, rgba(acc, 30 / 255));
        ctx.fillStyle = g;
        ctx.fillRect(0, yb - trailH, w, trailH);
      }
      ctx.fillStyle = rgba(acc, 150 / 255);
      ctx.fillRect(0, Math.round(yb), w, 3);
      ctx.fillStyle = rgba(acc, 60 / 255);
      ctx.fillRect(0, Math.round(yb) - 14, w, 1);
      for (let i = 0; i < scanBlocks.length; i++) {
        const b = scanBlocks[i];
        const blink = Math.sin(t * b.sp + b.ph);
        if (blink <= 0.35) continue;
        ctx.fillStyle = rgba(acc, Math.min(255, 40 + 110 * blink) / 255);
        ctx.fillRect(b.x, b.y, 6, 6);
      }
    }

    function drawCrt(t) {
      const acc = BACKDROP_COLORS.accent, glow = BACKDROP_COLORS.glow;
      let g = ctx.createRadialGradient(w * 0.5, h * 0.5, 0, w * 0.5, h * 0.5, Math.max(w, h) * 0.62);
      g.addColorStop(0, rgba(glow, 26 / 255));
      g.addColorStop(1, rgba(glow, 0));
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, h);
      ctx.fillStyle = 'rgba(0,0,0,0.27)';
      for (let y = 0; y < h; y += 3) ctx.fillRect(0, y, w, 1);
      const ev = Math.min(140, Math.max(40, h / 5));
      const eh = Math.min(120, Math.max(36, w / 4));
      g = ctx.createLinearGradient(0, 0, 0, ev);
      g.addColorStop(0, 'rgba(0,0,0,0.43)'); g.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = g; ctx.fillRect(0, 0, w, ev);
      g = ctx.createLinearGradient(0, h - ev, 0, h);
      g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,0.43)');
      ctx.fillStyle = g; ctx.fillRect(0, h - ev, w, ev);
      g = ctx.createLinearGradient(0, 0, eh, 0);
      g.addColorStop(0, 'rgba(0,0,0,0.35)'); g.addColorStop(1, 'rgba(0,0,0,0)');
      ctx.fillStyle = g; ctx.fillRect(0, 0, eh, h);
      g = ctx.createLinearGradient(w - eh, 0, w, 0);
      g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,0.35)');
      ctx.fillStyle = g; ctx.fillRect(w - eh, 0, eh, h);
      const period = 6.8;
      let phase = (t / period) % 1;
      if (phase < 0) phase += 1;
      const yd = phase * (h + 260) - 130;
      const bandH = 140;
      if (yd + bandH / 2 > 0 && yd - bandH / 2 < h) {
        g = ctx.createLinearGradient(0, yd - bandH / 2, 0, yd + bandH / 2);
        g.addColorStop(0, rgba(acc, 0));
        g.addColorStop(0.5, rgba(acc, 22 / 255));
        g.addColorStop(1, rgba(acc, 0));
        ctx.fillStyle = g;
        ctx.fillRect(0, yd - bandH / 2, w, bandH);
      }
      ctx.fillStyle = rgba(acc, 45 / 255);
      ctx.fillRect(0, Math.round(yd), w, 1);
    }

    function drawGrid(t) {
      const acc = BACKDROP_COLORS.accent, glow = BACKDROP_COLORS.glow;
      const hy = h * 0.40, depth = h - hy, cx = w * 0.5;
      ctx.save();
      ctx.translate(cx, hy);
      ctx.scale(1, 0.42);
      ctx.translate(-cx, -hy);
      let g = ctx.createRadialGradient(cx, hy, 0, cx, hy, Math.max(w * 0.75, 200));
      g.addColorStop(0, rgba(glow, 60 / 255));
      g.addColorStop(1, rgba(glow, 0));
      ctx.fillStyle = g;
      ctx.fillRect(0, hy - w, w, w * 2);
      ctx.restore();
      g = ctx.createLinearGradient(0, hy, 0, h);
      g.addColorStop(0, rgba(acc, 18 / 255));
      g.addColorStop(1, rgba(acc, 0));
      ctx.fillStyle = g;
      ctx.fillRect(0, hy, w, depth);
      for (let i = 0; i < stars.length; i++) {
        const s = stars[i];
        ctx.fillStyle = 'rgba(255,255,255,' + s.a.toFixed(3) + ')';
        ctx.beginPath();
        ctx.arc(s.x, s.y, s.r, 0, Math.PI * 2);
        ctx.fill();
      }
      for (let i = 0; i < twinkles.length; i++) {
        const s = twinkles[i];
        let tw = 0.5 + 0.5 * Math.sin(t * s.sp + s.ph);
        tw *= tw;
        const a = (170 / 255) * tw;
        if (a < 8 / 255) continue;
        ctx.fillStyle = 'rgba(255,255,255,' + a.toFixed(3) + ')';
        ctx.beginPath();
        ctx.arc(s.x, s.y, s.r, 0, Math.PI * 2);
        ctx.fill();
      }
      ctx.fillStyle = rgba(acc, 150 / 255);
      ctx.fillRect(0, hy - 0.8, w, 1.6);
      for (let i = 0; i < 16; i++) {
        let d = ((i / 16) + t * 0.16) % 1;
        if (d < 0) d += 1;
        const y = hy + depth * Math.pow(d, 2.15);
        const la = Math.min(255, Math.round(22 + 120 * d)) / 255;
        ctx.fillStyle = rgba(acc, la);
        ctx.fillRect(0, y, w, 1);
      }
      ctx.strokeStyle = rgba(acc, 74 / 255);
      ctx.lineWidth = 1;
      ctx.beginPath();
      const kmax = Math.ceil((cx / 54)) + 2;
      for (let k = -kmax; k <= kmax; k++) {
        const xb = cx + k * 54;
        const xt = cx + (xb - cx) * 0.08;
        ctx.moveTo(xt, hy);
        ctx.lineTo(xb, h);
      }
      ctx.stroke();
    }

    function drawEmbers(t) {
      const acc = BACKDROP_COLORS.accent, bright = BACKDROP_COLORS.bright, glow = BACKDROP_COLORS.glow;
      let g = ctx.createRadialGradient(w * 0.5, h + 20, 0, w * 0.5, h + 20, 320);
      g.addColorStop(0, rgba(glow, 46 / 255));
      g.addColorStop(1, rgba(glow, 0));
      ctx.fillStyle = g;
      ctx.fillRect(0, h - 320, w, 320);
      g = ctx.createRadialGradient(w * 0.72, 0, 0, w * 0.72, 0, 240);
      g.addColorStop(0, rgba(glow, 22 / 255));
      g.addColorStop(1, rgba(glow, 0));
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, w, 240);
      for (let i = 0; i < embers.length; i++) {
        const e = embers[i];
        const speed = 0.055 + 0.09 * e.h3;
        let rise = (t * speed + e.h1) % 1;
        if (rise < 0) rise += 1;
        const y = h + 12 - rise * (h + 36);
        const x = e.h1 * w + Math.sin(t * (0.5 + e.h2 * 0.9) + e.h4 * Math.PI * 2) * (8 + 26 * e.h2) + rise * (e.h3 - 0.5) * 60;
        const size = 1.1 + 2.4 * e.h2 * (0.35 + 0.65 * rise);
        let fade = Math.sin(Math.PI * rise);
        if (fade < 0) fade = 0;
        let alpha = Math.round(200 * fade * (0.35 + 0.65 * e.h4));
        if (alpha < 4) continue;
        if (alpha > 255) alpha = 255;
        const hs = size * 2.6;
        ctx.fillStyle = rgba(acc, Math.floor(alpha / 5) / 255);
        ctx.beginPath();
        ctx.arc(x, y, hs * 0.5, 0, Math.PI * 2);
        ctx.fill();
        const k = e.h4 * 0.7;
        const cr = Math.round(acc[0] + (bright[0] - acc[0]) * k);
        const cg = Math.round(acc[1] + (bright[1] - acc[1]) * k);
        const cb = Math.round(acc[2] + (bright[2] - acc[2]) * k);
        ctx.fillStyle = 'rgba(' + cr + ',' + cg + ',' + cb + ',' + (alpha / 255).toFixed(3) + ')';
        ctx.beginPath();
        ctx.arc(x, y, size * 0.5, 0, Math.PI * 2);
        ctx.fill();
      }
    }

    function draw(t) {
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      ctx.clearRect(0, 0, w, h);
      if (backdropMode === 'scan') { drawScan(t); return; }
      if (backdropMode === 'crt') { drawCrt(t); return; }
      if (backdropMode === 'grid') { drawGrid(t); return; }
      if (backdropMode === 'embers') { drawEmbers(t); return; }
      drawDots(t);
    }

    resize();
    let reduce = false;
    try { reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches; } catch (e) {}
    if (reduce) {
      backdropRedraw = function () { draw(0); };
      draw(0);
      window.addEventListener('resize', function () { resize(); draw(0); });
      return;
    }
    const start = performance.now();
    let last = -1e9;
    function frame(now) {
      requestAnimationFrame(frame);
      if (now - last < 36) return;
      last = now;
      draw((now - start) / 1000);
    }
    window.addEventListener('resize', resize);
    requestAnimationFrame(frame);
  }

  // ---------- init ----------
  buttons = loadButtons();
  tileOrder = loadOrder();
  applyTheme(LS.get(STORE_THEME, 'cyan'));
  initBackdrop();
  initSelects();
  buildColorSwatches();
  initMods();
  bindEvents();
  renderProfileBar();
  renderGrid();

  const qrCode = takeHashCode();
  if (qrCode.length >= 4) {
    autoConnect(qrCode);
  } else if (!token) {
    setState('offline');
    setTimeout(function () { if (connState !== 'online') openConnectSheet(''); }, 450);
  } else {
    setState('connecting');
    checkConnection(true);
  }
  pingTick();
})();
