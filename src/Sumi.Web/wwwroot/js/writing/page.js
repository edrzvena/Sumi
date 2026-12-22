import { WritingBoard } from './board.js';
import { PracticeSession } from './session.js';

const REJECTED_VISIBLE_MS = 1400;
const REQUEST_TIMEOUT_MS = 10000;

const root = document.getElementById('writing');
const { character, sound, checkUrl } = root.dataset;
const strokeCount = Number(root.dataset.strokeCount);

const byId = (id) => document.getElementById(id);
const strictness = byId('strictness');
const undoButton = byId('undo');
const restartButton = byId('restart');

let rejectedTimer = 0;

const session = new PracticeSession({ check: checkStroke, onChange: render });

const board = new WritingBoard(byId('board'), {
  onStart: (device) => {
    root.dataset.device = device;
    session.clearRejected();
  },
  onStroke: (stroke) => session.submit(stroke),
});

undoButton.addEventListener('click', () => {
  board.abandonStroke();
  session.undo();
});
restartButton.addEventListener('click', () => {
  board.abandonStroke();
  session.restart();
});

async function checkStroke(previousStrokes, stroke) {
  const toPoints = ({ points }) => points.map(({ x, y }) => ({ x, y }));
  const response = await fetch(checkUrl, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
    body: JSON.stringify({
      character,
      previousStrokes: previousStrokes.map(toPoints),
      stroke: toPoints(stroke),
      strictness: strictness.value,
      device: stroke.device,
    }),
  });
  if (!response.ok) throw new Error(`Stroke check failed with status ${response.status}`);
  return response.json();
}

function render() {
  board.enabled = !session.isComplete;
  board.show({ strokes: session.visible, rejected: session.rejected });

  clearTimeout(rejectedTimer);
  if (session.rejected) rejectedTimer = setTimeout(() => session.clearRejected(), REJECTED_VISIBLE_MS);

  undoButton.disabled = !session.canUndo;
  restartButton.disabled = !session.canUndo;

  const done = session.accepted.length;
  byId('progress-label').textContent = `${done} dari ${strokeCount} goresan`;
  [...byId('progress-dots').children].forEach((dot, i) => {
    dot.dataset.state = i < done ? 'correct' : i === done && session.outcome?.kind === 'wrong' ? 'wrong' : '';
  });

  const { tone, badge, headline, detail } = feedback();
  byId('feedback').dataset.tone = tone;
  byId('feedback-badge').textContent = badge;
  byId('feedback-headline').textContent = headline;
  byId('feedback-detail').textContent = detail;
}

function feedback() {
  const { outcome } = session;
  const next = session.accepted.length + 1;

  switch (outcome?.kind) {
    case 'complete':
      return {
        tone: 'neutral',
        badge: '✓',
        headline: `Huruf ${sound} selesai. Semua goresannya benar.`,
        detail: 'Tekan Mulai ulang untuk menulisnya sekali lagi.',
      };
    case 'correct':
      return {
        tone: 'neutral',
        badge: next,
        headline: `Goresan ke-${outcome.strokeNumber} benar.`,
        detail: `Lanjut ke goresan ke-${next}.`,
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
        tone: 'neutral',
        badge: outcome.strokeNumber,
        headline: 'Goresanmu belum sempat dicek.',
        detail: 'Periksa koneksi internetmu, lalu tulis ulang goresan ini.',
      };
    default:
      return {
        tone: 'neutral',
        badge: next,
        headline: `Tulis goresan ke-${next}.`,
        detail: 'Setiap goresan langsung dicek begitu selesai.',
      };
  }
}
