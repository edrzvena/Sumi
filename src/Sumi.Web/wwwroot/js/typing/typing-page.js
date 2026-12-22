import { deviceStorage } from '../lessons/device-storage.js';
import { Progress } from '../lessons/progress.js';
import { trackStudyTime } from '../today/study-log.js';
import { toHiragana } from './romaji.js';

const DRILLS = [
  { kana: 'か', latin: 'ka' },
  { kana: 'し', latin: 'shi' },
  { kana: 'つ', latin: 'tsu' },
  { kana: 'ん', latin: 'nn', note: 'Huruf n ditekan dua kali.' },
  { kana: 'きゃ', latin: 'kya', note: 'Bunyi gabungan diketik sekaligus.' },
  { kana: 'きっぷ', latin: 'kippu', note: 'Huruf dobel menghasilkan っ kecil.' },
  { kana: 'すし', latin: 'sushi' },
  { kana: 'おにぎり', latin: 'onigiri' },
];

const byId = (id) => document.getElementById(id);
const storage = deviceStorage();
const input = byId('typing-input');
let index = 0;

function open() {
  const { kana, latin, note = '' } = DRILLS[index];
  byId('typing-count').textContent = `${index + 1} dari ${DRILLS.length}`;
  byId('typing-target').textContent = kana;
  byId('typing-hint').textContent = `Ketik ${latin}. ${note}`.trim();
  byId('typing-output').textContent = '';
  byId('typing-next').hidden = true;
  byId('typing-next').textContent = index + 1 < DRILLS.length ? 'Lanjut' : 'Selesai';
  input.value = '';
  input.readOnly = false;
  input.focus({ preventScroll: index === 0 });
}

function check() {
  const typed = toHiragana(input.value.trim());
  const isRight = typed === DRILLS[index].kana;
  byId('typing-output').textContent = isRight ? `Benar, jadi ${typed}.` : typed && `Hasilnya: ${typed}`;
  input.readOnly = isRight;
  byId('typing-next').hidden = !isRight;
}

byId('typing').addEventListener('submit', (event) => {
  event.preventDefault();
  if (byId('typing-next').hidden) return;
  index++;
  if (index < DRILLS.length) {
    open();
    return;
  }
  new Progress(storage).markGuideFinished('typing');
  byId('typing').hidden = true;
  byId('typing-finished').hidden = false;
  byId('typing-finished-title').focus();
});
input.addEventListener('input', check);

trackStudyTime(storage);
open();
