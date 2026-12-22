import { deviceStorage } from '../lessons/device-storage.js';
import { WritingBoard } from '../writing/board.js';
import { ExamplePlayer } from '../writing/example-player.js';
import { showReference } from '../writing/reference-glyph.js';

const WRITER_KEY = 'sumi.sample-writer';
const REQUEST_TIMEOUT_MS = 10000;

const byId = (id) => document.getElementById(id);
const url = byId('samples').dataset.url;
const storage = deviceStorage();
const player = new ExamplePlayer();

let writer = '';
let task = null;
let strokes = [];
let example = null;
let isSaving = false;

const board = new WritingBoard(byId('board'), {
  onStart: () => {
    stopExample();
    render();
  },
  onStroke: (stroke) => {
    strokes = [...strokes, stroke];
    render();
  },
});

// Screens

function show(id) {
  for (const section of ['start', 'task', 'finished']) byId(section).hidden = section !== id;
}

function askWriter() {
  stopExample();
  byId('start-error').textContent = '';
  show('start');
  byId('writer').focus();
}

function openProgress({ next, done, total }) {
  strokes = [];
  task = next;
  stopExample();
  if (task === null) {
    show('finished');
    return;
  }

  byId('count').textContent = `Tulisan ${done + 1} dari ${total}`;
  byId('change-writer').textContent = `Penulis ${writer}, ganti`;
  byId('sound').textContent = task.sound;
  byId('stroke-count').textContent = `${task.strokes.length} goresan`;
  byId('instruction').textContent = task.instruction;
  byId('save-error').textContent = '';
  showReference(byId('reference'), task.strokes, { numbered: true });
  show('task');
  render();
}

function render() {
  const isFull = strokes.length === task.strokes.length;
  board.enabled = !isFull && !isSaving;
  board.show({ strokes: example ? [] : strokes, example });
  byId('written').textContent = `${strokes.length} dari ${task.strokes.length} goresan`;
  byId('undo').disabled = byId('restart').disabled = strokes.length === 0 || isSaving;
  byId('save').disabled = !isFull || isSaving;
}

function stopExample() {
  player.stop();
  example = null;
}

// Server

async function request(address, options = {}) {
  const response = await fetch(address, { ...options, signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) });
  if (!response.ok) throw new Error(`Request failed with status ${response.status}`);
  return response.json();
}

async function open(code) {
  const progress = await request(`${url}?writer=${encodeURIComponent(code)}`);
  writer = code;
  try {
    storage.setItem(WRITER_KEY, code);
  } catch {
    // The writer then types the code again next time.
  }
  openProgress(progress);
}

async function save() {
  isSaving = true;
  byId('save-error').textContent = '';
  render();
  let progress = null;
  try {
    progress = await request(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        writer,
        character: task.character,
        expected: task.expected,
        targetStroke: task.targetStroke,
        strokes: strokes.map(({ points }) => points.map(({ x, y }) => ({ x, y }))),
        device: strokes.at(-1).device,
      }),
    });
  } catch {
    byId('save-error').textContent = 'Belum tersimpan. Periksa koneksi, lalu tekan Simpan lagi.';
  }
  isSaving = false;
  if (progress) openProgress(progress);
  else render();
}

// Controls

byId('start').addEventListener('submit', async (event) => {
  event.preventDefault();
  byId('start-error').textContent = '';
  try {
    await open(byId('writer').value.trim().toUpperCase());
  } catch {
    byId('start-error').textContent = 'Gagal memuat. Periksa koneksi, lalu coba lagi.';
  }
});
byId('change-writer').addEventListener('click', askWriter);
byId('new-writer').addEventListener('click', () => {
  byId('writer').value = '';
  askWriter();
});
byId('save').addEventListener('click', save);
byId('undo').addEventListener('click', () => {
  stopExample();
  board.abandonStroke();
  strokes = strokes.slice(0, -1);
  render();
});
byId('restart').addEventListener('click', () => {
  stopExample();
  board.abandonStroke();
  strokes = [];
  render();
});
byId('example').addEventListener('click', () => {
  board.abandonStroke();
  player.play(task.strokes, {
    onFrame: (shown) => {
      example = { strokes: shown, firstNumber: 1 };
      render();
    },
    onEnd: () => {
      example = null;
      render();
    },
  });
});

const known = storage.getItem(WRITER_KEY);
byId('writer').value = known ?? '';
if (known) open(known).catch(askWriter);
else askWriter();
