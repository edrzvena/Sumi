import { ReviewDeck } from '../reviews/review-deck.js';
import { schedule } from '../reviews/schedule.js';
import { hasOwnSound, Speech } from '../speech.js';
import { Settings } from '../today/settings.js';
import { trackStudyTime } from '../today/study-log.js';
import { WritingBoard } from '../writing/board.js';
import { ExamplePlayer } from '../writing/example-player.js';
import { ManualSession } from '../writing/manual-session.js';
import { showReference } from '../writing/reference-glyph.js';
import { PracticeSession } from '../writing/session.js';
import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';
import { QuizView } from './quiz-view.js';

const REJECTED_VISIBLE_MS = 1400;
const REQUEST_TIMEOUT_MS = 10000;
const STRICTNESS_KEY = 'sumi.strictness';

const NEXT_MODE = { meaning: 'trace', trace: 'guided', guided: 'manual' };
const INSTRUCTIONS = {
  trace: 'Tebalkan huruf samar ini',
  guided: 'Sekarang tanpa panduan',
  manual: 'Tulis utuh dari ingatan',
};

const byId = (id) => document.getElementById(id);
const root = byId('lesson');
const lesson = JSON.parse(byId('lesson-data').textContent);
const storage = deviceStorage();
const progress = new Progress(storage);
const deck = new ReviewDeck(storage);
const speech = new Speech();
const { isSilent } = new Settings(storage);
const strictness = byId('strictness');
const player = new ExamplePlayer();

let canHear = false;
let letterIndex = 0;
let mode = 'trace';
let session = null;
let example = null; // what the board shows while an example plays
let rejectedTimer = 0;

const board = new WritingBoard(byId('board'), {
  onStart: (device) => {
    root.dataset.device = device;
    stopExample();
    if (mode !== 'manual') session.clearRejected();
    render();
  },
  onStroke: (stroke) => session.submit(stroke),
});

const quizView = new QuizView(byId('quiz'), {
  lesson,
  speak,
  onPassed: (missed) => {
    progress.markQuizPassed(lesson.slug);
    const textsOf = (readings, ...kinds) => readings.filter(({ kind }) => kinds.includes(kind)).map(({ text }) => text);
    startReviewing('read', textsOf(lesson.quiz, 'sound', 'meaning'), textsOf(missed, 'sound', 'meaning'));
    startReviewing('word', textsOf(lesson.quiz, 'word'), textsOf(missed, 'word'));
    if (canHear) startReviewing('listen', textsOf(lesson.quiz, 'sound'));
    renderSteps('quiz');
  },
  summaryAction: () => {
    const left = lesson.letters.findIndex((letter) => !progress.isWritten(letter.character));
    if (left >= 0) {
      return {
        note: 'Masih ada huruf yang belum kamu tulis utuh di mode Manual.',
        label: `Tulis ${nameOf(lesson.letters[left])}`,
        onClick: () => openLetter(left),
      };
    }
    return root.dataset.nextUrl
      ? { label: 'Lanjut ke huruf berikutnya', href: root.dataset.nextUrl }
      : { label: 'Lihat semua huruf', href: root.dataset.lessonsUrl };
  },
});

function speak(text) {
  if (!isSilent) speech.speak(text);
}

// Moving around

function openLetter(index) {
  letterIndex = index;
  byId('quiz').hidden = true;
  byId('writing').hidden = false;
  renderSteps('letter');
  renderPrintNote();
  if (isKanji(letter()) && isNew()) openMode('meaning');
  else startWriting();
}

/** Starts with tracing; a new letter is shown first. */
function startWriting() {
  openMode('trace');
  const prefersStill = matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (isNew() && !prefersStill) playExample(letter().strokes);
}

function openMode(next) {
  mode = next;
  stopExample();
  board.abandonStroke();
  byId('practice').hidden = mode === 'meaning';
  byId('meaning').hidden = mode !== 'meaning';
  if (mode === 'meaning') {
    session = null;
    renderModes();
    renderMeaning();
    return;
  }
  session = mode === 'manual' ? manualSession(letter()) : new PracticeSession({ check: checkStroke, onChange: render });
  render();
}

function openQuiz() {
  stopExample();
  board.abandonStroke();
  byId('writing').hidden = true;
  byId('quiz').hidden = false;
  renderSteps('quiz');
  quizView.open();
}

function openNextStep() {
  if (NEXT_MODE[mode]) openMode(NEXT_MODE[mode]);
  else if (letterIndex + 1 < lesson.letters.length) openLetter(letterIndex + 1);
  else openQuiz();
}

function letter() {
  return lesson.letters[letterIndex];
}

function isNew() {
  return !progress.isWritten(letter().character);
}

/** Kanji are taught through words, kana through their sound. */
function isKanji({ words }) {
  return words.length > 0;
}

function nameOf(which) {
  return isKanji(which) ? `kanji ${which.character}` : `huruf ${which.sound}`;
}

function manualSession({ character }) {
  const created = new ManualSession({
    grade: gradeCharacter,
    onChange: () => {
      if (created.isComplete) {
        progress.markWritten(character);
        startReviewing('write', [character]);
        renderSteps('letter');
      }
      render();
    },
  });
  return created;
}

/** Hands what was just learnt to the spaced repetition. Repeating a lesson only affects missed items. */
function startReviewing(kind, items, missed = []) {
  const added = deck.add(items.map((item) => ({ item, kind })));
  const isNew = ({ item }) => added.some((a) => a.item === item);
  deck.makeDue(missed.map((item) => ({ item, kind })).filter((entry) => !isNew(entry)));
  if (added.length === 0) return;

  const results = added.map(({ item }) => ({
    item, kind, memory: null, passed: true, hadMistake: missed.includes(item), seconds: null,
  }));
  schedule(root.dataset.scheduleUrl, deck, results).catch(() => {
    // Without a schedule the items simply stay due.
  });
}

// Talking to the grader

const toPoints = ({ points }) => points.map(({ x, y }) => ({ x, y }));

function checkStroke(previousStrokes, stroke) {
  return post(root.dataset.checkUrl, {
    previousStrokes: previousStrokes.map(toPoints),
    stroke: toPoints(stroke),
    device: stroke.device,
  });
}

function gradeCharacter(strokes) {
  return post(root.dataset.gradeUrl, { strokes: strokes.map(toPoints), device: strokes.at(-1).device });
}

async function post(url, body) {
  const response = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
    body: JSON.stringify({ character: letter().character, mode, strictness: mode === 'trace' ? 'loose' : strictness.value, ...body }),
  });
  if (!response.ok) throw new Error(`Grading failed with status ${response.status}`);
  return response.json();
}

// Example

/** Plays reference strokes. With `keepWriting` they are drawn over what is already on the board. */
function playExample(strokes, { firstNumber = 1, keepWriting = false } = {}) {
  stopExample();
  board.abandonStroke();
  example = { strokes: [], firstNumber, keepWriting };
  render();

  player.play(strokes, {
    onFrame: (shown) => {
      example = { strokes: shown, firstNumber, keepWriting };
      renderBoard();
    },
    onEnd: () => {
      stopExample();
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
  renderBoard();

  clearTimeout(rejectedTimer);
  if (session.rejected) rejectedTimer = setTimeout(() => session.clearRejected?.(), REJECTED_VISIBLE_MS);

  renderModes();

  const { sound, strokes } = letter();
  byId('prompt-instruction').textContent = INSTRUCTIONS[mode];
  byId('prompt-sound').textContent = sound;
  byId('prompt-sound').classList.toggle('is-long', isKanji(letter()));
  byId('listen').hidden = isSilent || !canHear || isKanji(letter()) || !hasOwnSound(letter().character);
  byId('prompt-count').textContent = `${strokes.length} goresan`;

  // Tracing is always graded loosely.
  byId('strictness-field').hidden = mode === 'trace';

  renderProgress(strokes.length);
  renderFeedback();
  renderTools();
}

function renderModes() {
  byId('modes').querySelector('[data-mode="meaning"]').hidden = !isKanji(letter());
  for (const button of byId('modes').children) button.setAttribute('aria-pressed', button.dataset.mode === mode);
}

function renderMeaning() {
  const { character, sound, strokes, words } = letter();
  byId('meaning-title').textContent = sound;
  byId('meaning-count').textContent = `${strokes.length} goresan`;
  byId('meaning-glyph').setAttribute('aria-label', `Kanji ${character} dengan nomor goresan`);
  showReference(byId('meaning-glyph'), strokes, { numbered: true });
  byId('words').replaceChildren(...words.map(wordRow));
}

function wordRow({ reading, meaning, furigana }) {
  const row = byId('word-template').content.cloneNode(true);
  row.querySelector('.word-text').append(...furigana.map(({ text, ruby }) => {
    if (!ruby) return text;
    const node = document.createElement('ruby');
    const above = document.createElement('rt');
    above.textContent = ruby;
    node.append(text, above);
    return node;
  }));
  row.querySelector('.word-meaning').textContent = meaning;
  const listen = row.querySelector('button');
  listen.hidden = isSilent || !canHear;
  listen.setAttribute('aria-label', `Dengar ${reading}`);
  listen.addEventListener('click', () => speak(reading));
  return row;
}

function renderBoard() {
  const { strokes } = letter();
  const next = session.visible.length;
  const isTracing = mode === 'trace';
  board.enabled = mode === 'manual' ? session.canWrite : !session.isComplete;
  board.show({
    ghost: isTracing ? strokes : null,
    strokes: example && !example.keepWriting
      ? []
      : session.visible.map((stroke, i) => ({ points: stroke.points, isWrong: session.wrong?.includes(i) })),
    rejected: example ? null : session.rejected,
    hint: isTracing && !example && !session.isComplete && strokes[next]
      ? { points: strokes[next], number: next + 1 }
      : null,
    example,
  });
}

function renderProgress(strokeCount) {
  const done = mode === 'manual' ? session.visible.length : session.accepted.length;
  byId('progress-label').textContent = `${done} dari ${strokeCount} goresan`;
  byId('progress-dots').replaceChildren(...Array.from({ length: strokeCount }, (_, i) => {
    const dot = document.createElement('span');
    dot.className = 'dot';
    const isWrong = mode === 'manual' ? session.wrong.includes(i) : i === done && session.outcome?.kind === 'wrong';
    dot.dataset.state = isWrong ? 'wrong' : i < done ? 'correct' : '';
    return dot;
  }));
}

function renderFeedback() {
  const { tone = 'neutral', badge, headline, messages = [], detail = '' } = currentFeedback();
  byId('feedback').dataset.tone = tone;
  byId('feedback-badge').textContent = badge;
  byId('feedback-headline').textContent = headline;
  byId('feedback-detail').textContent = detail;
  byId('feedback-list').hidden = messages.length === 0;
  byId('feedback-list').replaceChildren(...messages.map((message) => {
    const item = document.createElement('li');
    item.textContent = message;
    return item;
  }));

  const replay = byId('replay');
  replay.hidden = mode === 'manual' || session.outcome?.kind !== 'wrong';
  if (!replay.hidden) replay.textContent = `Putar goresan ke-${session.outcome.strokeNumber}`;
}

function currentFeedback() {
  if (example && !example.keepWriting) {
    return {
      badge: letter().strokes.length,
      headline: 'Perhatikan urutan dan arah goresannya.',
      detail: 'Kamu bisa langsung menulis kapan saja.',
    };
  }
  return mode === 'manual' ? manualFeedback() : strokeFeedback();
}

function strokeFeedback() {
  const { outcome } = session;
  const next = session.accepted.length + 1;
  const isTracing = mode === 'trace';

  switch (outcome?.kind) {
    case 'complete':
      return {
        badge: '✓',
        headline: isTracing ? 'Semua goresan sudah kamu tebalkan.' : 'Semua goresannya benar.',
        detail: isTracing ? 'Berikutnya, tulis tanpa huruf samar.' : 'Berikutnya, tulis satu huruf utuh tanpa disela.',
      };
    case 'wrong':
      return {
        tone: 'wrong',
        badge: outcome.strokeNumber,
        headline: outcome.message,
        detail: outcome.strokeNumber > 1
          ? `Goresan sebelumnya sudah benar. Ulangi goresan ke-${outcome.strokeNumber} saja.`
          : 'Ulangi goresan ini.',
      };
    case 'failed':
      return {
        badge: outcome.strokeNumber,
        headline: 'Goresanmu belum sempat dicek.',
        detail: 'Periksa koneksi internetmu, lalu tulis ulang goresan ini.',
      };
    default:
      if (isTracing) {
        return {
          badge: next,
          headline: `Goresan ke-${next}: mulai dari titik.`,
          detail: 'Ikuti garis putus-putus sampai ujung panah.',
        };
      }
      return outcome
        ? { badge: next, headline: `Goresan ke-${outcome.strokeNumber} benar.`, detail: `Lanjut ke goresan ke-${next}.` }
        : { badge: next, headline: `Tulis goresan ke-${next}.`, detail: 'Setiap goresan langsung dicek begitu selesai.' };
  }
}

function capitalize(text) {
  return text[0].toUpperCase() + text.slice(1);
}

function manualFeedback() {
  const { outcome, visible, wrong } = session;
  if (session.isGrading) return { badge: '…', headline: 'Sedang dinilai.' };

  switch (outcome?.kind) {
    case 'complete':
      return { badge: '✓', headline: `${capitalize(nameOf(letter()))} lulus.`, detail: 'Semua goresannya benar.' };
    case 'wrong':
      return {
        tone: 'wrong',
        badge: '!',
        headline: `${visible.length - wrong.length} dari ${visible.length} goresanmu benar.`,
        messages: outcome.messages,
      };
    case 'failed':
      return {
        badge: '!',
        headline: 'Tulisanmu belum sempat dinilai.',
        detail: 'Periksa koneksi internetmu, lalu tekan Selesai lagi.',
      };
    default:
      return {
        badge: visible.length + 1,
        headline: 'Tekan Selesai kalau hurufnya sudah utuh.',
        detail: 'Penilaiannya baru muncul setelah itu.',
      };
  }
}

function renderTools() {
  byId('undo').disabled = !session.canUndo;
  byId('restart').disabled = !session.canUndo;

  const primary = byId('primary');
  const action = primaryAction();
  primary.hidden = action === null;
  byId('tool-buttons').classList.toggle('has-primary', action !== null);
  if (action === null) return;
  primary.textContent = action.label;
  primary.disabled = action.disabled ?? false;
  primary.onclick = action.run;
}

function primaryAction() {
  if (session.isComplete) {
    const nextLetter = lesson.letters[letterIndex + 1];
    const label = mode !== 'manual' ? 'Lanjut' : nextLetter ? `Lanjut ke ${nameOf(nextLetter)}` : 'Lanjut ke kuis';
    return { label, run: openNextStep };
  }
  if (mode !== 'manual') return null;
  return session.outcome?.kind === 'wrong'
    ? { label: 'Coba lagi', run: () => session.restart() }
    : { label: 'Selesai', disabled: !session.canFinish, run: () => session.finish() };
}

function renderSteps(place) {
  for (const button of byId('steps').children) {
    const isQuiz = 'quiz' in button.dataset;
    const index = Number(button.dataset.letter);
    const isCurrent = place === 'quiz' ? isQuiz : !isQuiz && index === letterIndex;
    const isDone = isQuiz ? progress.isQuizPassed(lesson.slug) : progress.isWritten(lesson.letters[index].character);
    if (isCurrent) button.setAttribute('aria-current', 'step');
    else button.removeAttribute('aria-current');
    button.dataset.done = isDone;
  }
}

function renderPrintNote() {
  const { character, strokes, printNote } = letter();
  byId('print-note').hidden = !printNote;
  if (!printNote) return;
  byId('print-note-text').textContent = printNote;
  byId('print-glyph').textContent = character;
  showReference(byId('hand-glyph'), strokes);
}

// Controls

byId('steps').addEventListener('click', ({ target }) => {
  if ('quiz' in target.dataset) openQuiz();
  else if ('letter' in target.dataset) openLetter(Number(target.dataset.letter));
});
byId('modes').addEventListener('click', ({ target }) => {
  if (target.dataset.mode) openMode(target.dataset.mode);
});
byId('start-writing').addEventListener('click', startWriting);
byId('listen').addEventListener('click', () => speak(letter().character));
byId('example').addEventListener('click', () => playExample(letter().strokes));
byId('replay').addEventListener('click', () => {
  const { strokeNumber } = session.outcome;
  playExample([letter().strokes[strokeNumber - 1]], { firstNumber: strokeNumber, keepWriting: true });
});
for (const [id, action] of [['undo', 'undo'], ['restart', 'restart']]) {
  byId(id).addEventListener('click', () => {
    stopExample();
    board.abandonStroke();
    session[action]();
  });
}

const savedStrictness = storage.getItem(STRICTNESS_KEY);
if ([...strictness.options].some((option) => option.value === savedStrictness)) strictness.value = savedStrictness;
strictness.addEventListener('change', () => {
  try {
    storage.setItem(STRICTNESS_KEY, strictness.value);
  } catch {
    // The choice then only lasts until the page is closed.
  }
});

speech.ready().then((isReady) => {
  canHear = isReady;
  if (session) render();
  else if (mode === 'meaning') renderMeaning();
});
trackStudyTime(storage);

const place = decodeURIComponent(location.hash.slice(1));
const chosen = lesson.letters.findIndex(({ character }) => character === place);
const firstUnwritten = lesson.letters.findIndex(({ character }) => !progress.isWritten(character));
if (chosen >= 0) openLetter(chosen);
else if (firstUnwritten >= 0) openLetter(firstUnwritten);
else if (lesson.letters.length === 0 || !progress.isQuizPassed(lesson.slug)) openQuiz();
else openLetter(0);
