import { deviceStorage } from '../lessons/device-storage.js';
import { Speech } from '../speech.js';
import { setUpTabs } from '../tabs.js';
import { Settings } from '../today/settings.js';
import { toHiragana } from '../typing/romaji.js';
import { listenToWords, showListenButtons, wordRow } from '../words.js';
import { WritingBoard } from '../writing/board.js';

const TYPING_PAUSE_MS = 250;
const REQUEST_TIMEOUT_MS = 10000;
const OFFLINE = 'Pencarian gagal. Periksa koneksi internetmu, lalu coba lagi.';

const byId = (id) => document.getElementById(id);
const root = byId('search');
const { searchUrl, partsUrl, recognizeUrl, kanjiUrl, lessonsUrl } = root.dataset;

/** Only the newest answer counts, however late older ones arrive. */
function newestOnly(request) {
  let latest = 0;
  return async (...args) => {
    const own = ++latest;
    const result = await request(...args).catch(() => null);
    return own === latest ? { result } : null;
  };
}

async function getJson(url, options = {}) {
  const response = await fetch(url, { ...options, signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) });
  if (!response.ok) throw new Error(`Search failed with status ${response.status}`);
  return response.json();
}

/** @param isCompact leaves the meaning to screen readers */
function tile({ char, meaning, isTranslated, lessonSlug }, isCompact = false) {
  const link = document.createElement('a');
  link.className = 'tile';
  link.href = lessonSlug
    ? `${lessonsUrl}/${encodeURIComponent(lessonSlug)}#${encodeURIComponent(char)}`
    : `${kanjiUrl}/${encodeURIComponent(char)}`;
  const glyph = document.createElement('span');
  glyph.className = 'kana';
  glyph.lang = 'ja';
  glyph.textContent = char;
  const label = document.createElement('span');
  label.textContent = meaning?.split(',')[0] ?? '';
  if (!isTranslated) label.lang = 'en';
  if (isCompact) label.className = 'sr-only';
  link.append(glyph, label);
  return link;
}

/** Keeps the search in the address, so the back button returns to it. */
function remember(params) {
  const query = new URLSearchParams(params).toString();
  history.replaceState(null, '', query ? `?${query}` : location.pathname);
}

// Text

const search = newestOnly(async (text) => (text
  ? getJson(`${searchUrl}?${new URLSearchParams({ text, reading: toHiragana(text, { isFinished: true }) })}`)
  : { kanji: [], words: [] }));
let canHear = false;
let typingTimer = 0;

async function searchText() {
  const text = byId('query').value.trim();
  remember(text ? { q: text } : {});
  const answer = await search(text);
  if (!answer) return;

  const { kanji = [], words = [] } = answer.result ?? {};
  byId('text-status').textContent = !answer.result ? OFFLINE
    : text && kanji.length + words.length === 0 ? `Tidak ada hasil untuk “${text}”.` : '';
  byId('text-kanji').replaceChildren(...kanji.map((found) => tile(found)));
  byId('words-title').hidden = words.length === 0;
  byId('words').replaceChildren(...words.map((word) => wordRow(byId('word-template'), word)));
  byId('english-note').hidden = [...kanji, ...words].every(({ isTranslated }) => isTranslated);
  showListenButtons(byId('words'), canHear);
}

byId('query').addEventListener('input', () => {
  clearTimeout(typingTimer);
  typingTimer = setTimeout(searchText, TYPING_PAUSE_MS);
});

if (!new Settings(deviceStorage()).isSilent) {
  const speech = new Speech();
  listenToWords(root, (text) => speech.speak(text));
  speech.ready().then((isReady) => {
    canHear = isReady;
    showListenButtons(byId('words'), canHear);
  });
}

// Drawing

const recognize = newestOnly((strokes) => getJson(recognizeUrl, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ strokes }),
}));
let drawn = [];

const board = new WritingBoard(byId('board'), {
  onStroke: ({ points }) => showDrawing([...drawn, points]),
});

async function showDrawing(strokes) {
  drawn = strokes;
  board.show({ strokes: drawn.map((points) => ({ points })) });
  byId('undo').disabled = byId('clear').disabled = drawn.length === 0;

  const answer = await recognize(drawn.map((points) => points.map(({ x, y }) => ({ x, y }))));
  if (!answer) return;
  byId('drawing-status').textContent = !answer.result ? OFFLINE
    : drawn.length === 0 ? 'Gambar kanji yang kamu lihat. Urutan goresannya bebas.'
      : answer.result.length === 0 ? 'Belum ada yang mirip.' : 'Pilih yang paling mirip.';
  byId('drawing-kanji').replaceChildren(...(answer.result ?? []).map((kanji) => tile(kanji, true)));
}

byId('undo').addEventListener('click', () => {
  board.abandonStroke();
  showDrawing(drawn.slice(0, -1));
});
byId('clear').addEventListener('click', () => {
  board.abandonStroke();
  showDrawing([]);
});

// Parts

const findByParts = newestOnly(async (parts) => (parts.length > 0
  ? getJson(`${partsUrl}?${new URLSearchParams(parts.map((part) => ['parts', part]))}`)
  : { kanji: [], total: 0, possibleParts: null }));
const partButtons = [...document.querySelectorAll('[data-part]')];

async function searchParts() {
  const chosen = partButtons.filter((button) => button.getAttribute('aria-pressed') === 'true').map(({ dataset }) => dataset.part);
  remember(chosen.map((part) => ['parts', part]));
  const answer = await findByParts(chosen);
  if (!answer) return;

  const { kanji = [], total = 0, possibleParts = null } = answer.result ?? {};
  byId('parts-clear').hidden = chosen.length === 0;
  byId('parts-status').textContent = !answer.result ? OFFLINE
    : chosen.length === 0 ? 'Pilih bagian yang kamu kenali.'
      : total > kanji.length ? `${total} kanji. Pilih bagian lain untuk mempersempit.` : `${total} kanji`;
  byId('parts-kanji').replaceChildren(...kanji.map((found) => tile(found)));
  byId('parts-kanji').scrollTop = 0;
  for (const button of partButtons) {
    button.disabled = possibleParts !== null && !possibleParts.includes(button.dataset.part);
  }
}

for (const button of partButtons) {
  button.addEventListener('click', () => {
    button.setAttribute('aria-pressed', button.getAttribute('aria-pressed') !== 'true');
    searchParts();
  });
}
byId('parts-clear').addEventListener('click', () => {
  for (const button of partButtons) button.setAttribute('aria-pressed', false);
  searchParts();
});

// Opening

const select = setUpTabs((panel) => {
  if (panel === 'text') searchText();
  else if (panel === 'parts') searchParts();
  else remember({});
});
const params = new URLSearchParams(location.search);
const wantedParts = params.getAll('parts');
if (wantedParts.length > 0) {
  for (const button of partButtons) button.setAttribute('aria-pressed', wantedParts.includes(button.dataset.part));
  select('parts');
  searchParts();
} else {
  select('text');
  byId('query').value = params.get('q') ?? '';
  searchText();
}
