import { deviceStorage } from '../lessons/device-storage.js';
import { QuizView } from '../lessons/quiz-view.js';
import { Speech } from '../speech.js';
import { Settings } from '../today/settings.js';
import { trackStudyTime } from '../today/study-log.js';
import { WritingBoard } from '../writing/board.js';
import { ExamplePlayer } from '../writing/example-player.js';
import { ManualSession } from '../writing/manual-session.js';
import { ReviewDeck } from './review-deck.js';
import { schedule } from './schedule.js';

const REQUEST_TIMEOUT_MS = 10000;
const STRICTNESS_KEY = 'sumi.strictness';

const byId = (id) => document.getElementById(id);
const root = byId('review');
const maxItems = Number(root.dataset.maxItems);
const storage = deviceStorage();
const deck = new ReviewDeck(storage);
const player = new ExamplePlayer();
const speech = new Speech();
let canHear = false;

/** Which list of the server an entry or card belongs to: a kanji and a word can be written the same way. */
const LISTS = { word: 'words', vocabulary: 'vocabulary' };
const listOf = (kind) => LISTS[kind] ?? 'items';

let writing = []; // cards still to write; the first one is on screen
let quizzes = []; // { ask, cards } for the multiple choice that follows
let readings = [];
let total = 0;
let doneCount = 0;
let missed = [];
let unsavedCount = 0;
let saving = Promise.resolve();

let session = null;
let hadMistake = false;
let hasGivenUp = false;
let startedAt = 0;
let example = null;

const board = new WritingBoard(byId('board'), {
  onStart: (device) => {
    root.dataset.device = device;
    stopExample();
    render();
  },
  onStroke: (stroke) => session.submit(stroke),
});

// Session

async function start(entries) {
  if (entries.length === 0) {
    showSummary('Belum ada yang perlu diulang.', 'Huruf dan kata yang sudah kamu pelajari akan muncul lagi di sini saat mulai terlupa.');
    return;
  }

  const chosen = entries.slice(0, maxItems);
  let response;
  try {
    const names = chosen.map(({ item, kind }) => [listOf(kind), item]);
    const query = new URLSearchParams([...new Map(names.map((name) => [name.join(), name])).values()]);
    response = await getJson(`${root.dataset.cardsUrl}?${query}`);
  } catch {
    showSummary('Ulangan gagal dimuat.', 'Periksa koneksi internetmu, lalu buka halaman ini lagi.');
    return;
  }

  const keyOf = ({ item }, kind) => `${listOf(kind)}:${item}`;
  const cards = new Map(response.cards.map((card) => [keyOf(card, card.readingKind), card]));
  const known = chosen
    .map((entry) => ({ entry, card: cards.get(keyOf(entry, entry.kind)) }))
    .filter(({ card }) => card)
    .map(({ entry, card }) => ({ ...card, ...entry }));
  writing = known.filter(({ kind, strokes }) => kind === 'write' && strokes.length > 0);
  quizzes = [['read', 'sound'], ['word', 'sound'], ['vocabulary', 'sound'], ['listen', 'text']]
    .map(([wanted, ask]) => ({ ask, cards: known.filter(({ kind }) => kind === wanted) }))
    .filter(({ cards: own }) => own.length > 0);
  readings = response.readings;
  total = writing.length + quizzes.reduce((sum, { cards: own }) => sum + own.length, 0);
  doneCount = 0;
  missed = [];
  unsavedCount = 0;
  next();
}

function next() {
  stopExample();
  byId('count').textContent = `${doneCount} dari ${total} selesai`;
  show(writing.length > 0 ? 'writing' : quizzes.length > 0 ? 'quiz' : 'summary');
  if (writing.length > 0) openCard();
  else if (quizzes.length > 0) openQuiz();
  else {
    showSummary('Menyimpan jadwal…', '');
    byId('early').hidden = true;
    saving.then(finish);
  }
}

/** Stores results as they come, so leaving halfway loses nothing. */
function save(results) {
  doneCount += results.length;
  for (const { text, sound, passed, hadMistake: struggled } of results) {
    if ((!passed || struggled) && !missed.some((m) => m.text === text)) missed.push({ text, sound });
  }
  const request = schedule(root.dataset.scheduleUrl, deck, results.map(({ text, sound, ...result }) => result)).catch(() => {
    unsavedCount += results.length; // still due, so it comes back by itself
  });
  saving = Promise.all([saving, request]);
}

function finish() {
  const text = unsavedCount > 0
    ? `${unsavedCount} jadwal belum tersimpan karena koneksi terputus, jadi akan muncul lagi hari ini.`
    : missed.length > 0 ? 'Yang ini masih perlu kamu latih:' : 'Semuanya langsung benar.';
  showSummary(`${total} ulangan selesai.`, text);
}

function showSummary(title, text) {
  show('summary');
  byId('count').textContent = '';
  byId('summary-title').textContent = title;
  byId('summary-text').textContent = text;
  byId('summary-missed').hidden = missed.length === 0;
  byId('summary-missed').replaceChildren(...missed.map(({ text: kana, sound }) => {
    const item = document.createElement('li');
    if (kana.length > 1) item.className = 'is-word';
    const glyph = document.createElement('span');
    glyph.className = 'kana';
    glyph.lang = 'ja';
    glyph.textContent = kana;
    item.append(glyph, sound);
    return item;
  }));

  const now = new Date();
  const [label, entries] = deck.due(now, { canHear }).length > 0 && unsavedCount === 0
    ? ['Ulangi lagi yang tersisa', () => deck.due(new Date(), { canHear })]
    : ['Ulangi lebih awal dari jadwal', () => deck.upcoming(new Date(), { canHear })];
  byId('early').textContent = label;
  byId('early').onclick = () => start(entries());
  byId('early').hidden = entries().length === 0;
  byId('summary-title').focus();
}

function show(id) {
  for (const section of ['writing', 'quiz', 'summary']) byId(section).hidden = section !== id;
}

// Reading and listening

function openQuiz() {
  const { ask, cards } = quizzes.shift();
  const view = new QuizView(byId('quiz'), {
    ask,
    speak: canHear ? (text) => speech.speak(text) : undefined,
    lesson: { quiz: cards.map(({ item, text, sound, readingKind, meaning, furigana }) => ({ item, text, sound, kind: readingKind, meaning, furigana })), known: readings },
    onPassed: (wrong) => {
      save(cards.map(({ item, text, kind, memory, sound }) => ({
        item, text, kind, memory, sound, passed: true, hadMistake: wrong.some((w) => w.item === item), seconds: null,
      })));
      next();
    },
  });
  view.start();
}

// Writing

function openCard() {
  hadMistake = false;
  hasGivenUp = false;
  startedAt = performance.now();
  session = new ManualSession({
    grade: gradeCharacter,
    onChange: () => {
      if (session.outcome?.kind === 'wrong' && !example) {
        hadMistake = true;
        playExample();
      }
      render();
    },
  });
  render();
}

function card() {
  return writing[0];
}

function closeCard(passed) {
  const { item, text, kind, memory, sound } = writing.shift();
  const seconds = (performance.now() - startedAt) / 1000;
  save([{ item, text, kind, memory, sound, passed, hadMistake, seconds }]);
  next();
}

const toPoints = ({ points }) => points.map(({ x, y }) => ({ x, y }));

function gradeCharacter(strokes) {
  return getJson(root.dataset.gradeUrl, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      character: card().item,
      mode: 'recall',
      strictness: savedStrictness(),
      strokes: strokes.map(toPoints),
      device: strokes.at(-1).device,
    }),
  });
}

function savedStrictness() {
  const saved = storage.getItem(STRICTNESS_KEY);
  return ['loose', 'normal', 'strict'].includes(saved) ? saved : 'loose';
}

async function getJson(url, options = {}) {
  const response = await fetch(url, { ...options, signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) });
  if (!response.ok) throw new Error(`Request failed with status ${response.status}`);
  return response.json();
}

function playExample() {
  board.abandonStroke();
  example = { strokes: [], firstNumber: 1 };
  player.play(card().strokes, {
    onFrame: (shown) => {
      example = { strokes: shown, firstNumber: 1 };
      renderBoard();
    },
    onEnd: () => {
      // After giving up the finished character stays on the board.
      if (!hasGivenUp) example = null;
      render();
    },
  });
}

function stopExample() {
  player.stop();
  example = null;
}

// Rendering

function render() {
  if (writing.length === 0) return;
  const { sound, script, hint, readingKind } = card();
  const isMeaning = readingKind === 'meaning';
  byId('instruction').textContent = `Tulis ${script} untuk ${isMeaning ? 'arti' : 'bunyi'}`;
  byId('sound').classList.toggle('is-long', isMeaning);
  byId('sound').textContent = sound;
  byId('hint').textContent = hint ? `dari kelompok ${hint}` : '';
  byId('forgot').hidden = hasGivenUp || session.outcome !== null;
  renderBoard();

  const { tone = 'neutral', badge, headline, messages = [], detail = '' } = feedback();
  byId('feedback').dataset.tone = tone;
  byId('badge').textContent = badge;
  byId('headline').textContent = headline;
  byId('detail').textContent = detail;
  byId('messages').hidden = messages.length === 0;
  byId('messages').replaceChildren(...messages.map((message) => {
    const item = document.createElement('li');
    item.textContent = message;
    return item;
  }));

  byId('undo').disabled = byId('restart').disabled = !session.canUndo || session.isComplete || hasGivenUp;
  const { label, run, disabled = false } = primaryAction();
  byId('primary').textContent = label;
  byId('primary').disabled = disabled;
  byId('primary').onclick = run;
}

function renderBoard() {
  board.enabled = session.canWrite && !hasGivenUp;
  board.show({
    strokes: example ? [] : session.visible.map((stroke, i) => ({ points: stroke.points, isWrong: session.wrong.includes(i) })),
    example,
  });
}

function feedback() {
  if (hasGivenUp) {
    return { badge: '!', headline: 'Begini cara menulisnya.', detail: 'Huruf ini muncul lagi besok.' };
  }
  if (session.isGrading) return { badge: '…', headline: 'Sedang dinilai.' };
  switch (session.outcome?.kind) {
    case 'complete':
      return {
        badge: '✓',
        headline: 'Semua goresannya benar.',
        detail: hadMistake ? 'Karena sempat salah, huruf ini muncul lagi lebih cepat.' : '',
      };
    case 'wrong':
      return {
        tone: 'wrong',
        badge: '!',
        headline: `${session.visible.length - session.wrong.length} dari ${session.visible.length} goresanmu benar.`,
        messages: session.outcome.messages,
      };
    case 'failed':
      return {
        badge: '!',
        headline: 'Tulisanmu belum sempat dinilai.',
        detail: 'Periksa koneksi internetmu, lalu tekan Selesai lagi.',
      };
    default:
      return hadMistake
        ? { badge: '!', headline: 'Coba tulis sekali lagi.' }
        : { badge: '?', headline: 'Tulis dari ingatan.', detail: 'Tekan Selesai kalau hurufnya sudah utuh.' };
  }
}

function primaryAction() {
  if (hasGivenUp) return { label: 'Lanjut', run: () => closeCard(false) };
  if (session.isComplete) return { label: 'Lanjut', run: () => closeCard(true) };
  if (session.outcome?.kind === 'wrong') {
    return {
      label: 'Coba lagi',
      run: () => {
        stopExample();
        session.restart();
      },
    };
  }
  return { label: 'Selesai', disabled: !session.canFinish, run: () => session.finish() };
}

// Controls

byId('forgot').addEventListener('click', () => {
  hasGivenUp = true;
  playExample();
  render();
});
for (const action of ['undo', 'restart']) {
  byId(action).addEventListener('click', () => {
    stopExample();
    board.abandonStroke();
    session[action]();
  });
}

trackStudyTime(storage);
const findingVoice = new Settings(storage).isSilent
  ? Promise.resolve()
  : speech.ready().then((isReady) => { canHear = isReady; });
// Only worth waiting for when there is something to listen to.
if ([...deck.due(), ...deck.upcoming()].some(({ kind }) => kind === 'listen')) await findingVoice;
start(deck.due(new Date(), { canHear }));
