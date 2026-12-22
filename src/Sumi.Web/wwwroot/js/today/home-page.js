import { deviceStorage } from '../lessons/device-storage.js';
import { Progress } from '../lessons/progress.js';
import { ReviewDeck } from '../reviews/review-deck.js';
import { Speech } from '../speech.js';
import { Settings } from './settings.js';
import { StudyLog } from './study-log.js';

const byId = (id) => document.getElementById(id);
const speech = new Speech();

async function render() {
  const storage = deviceStorage();
  if (new Progress(storage).isEmpty) return;
  byId('landing').hidden = true;
  byId('today').hidden = false;

  const settings = new Settings(storage);
  const log = new StudyLog(storage);
  renderTime(Math.floor(log.secondsOn(new Date()) / 60), settings.dailyTargetMinutes);

  const streak = log.streak();
  byId('today-streak').hidden = streak === 0;
  byId('today-streak').textContent = streak === 1 ? 'Kamu sudah belajar 1 hari. Besok lanjut lagi.' : `Kamu sudah belajar ${streak} hari berturut-turut.`;

  for (const input of byId('targets').querySelectorAll('input')) input.checked = Number(input.value) === settings.dailyTargetMinutes;
  byId('silent').checked = settings.isSilent;

  // Finding a voice can take a moment; the page is usable before that.
  const deck = new ReviewDeck(storage);
  renderNext(deck.due(new Date(), { canHear: false }).length);
  if (!settings.isSilent && await speech.ready()) renderNext(deck.due().length);
}

function renderNext(dueCount) {
  const { reviewUrl, lessonsUrl } = byId('today').dataset;
  byId('continue').href = dueCount > 0 ? reviewUrl : lessonsUrl;
  byId('continue').textContent = dueCount > 0 ? `Ulangi ${dueCount} yang mulai terlupa` : 'Lanjutkan belajar';
  byId('all-lessons').hidden = dueCount === 0;
}

function renderTime(minutes, target) {
  byId('today-track').hidden = target === null;
  byId('today-fill').style.width = target ? `${Math.min(minutes / target, 1) * 100}%` : '0';
  byId('today-minutes').textContent = target === null
    ? 'Pilih target harian yang sanggup kamu jaga.'
    : minutes >= target
      ? `Target ${target} menit hari ini tercapai.`
      : `${minutes} dari ${target} menit`;
}

byId('targets').addEventListener('change', ({ target }) => {
  new Settings(deviceStorage()).dailyTargetMinutes = Number(target.value);
  render();
});
byId('silent').addEventListener('change', ({ target }) => {
  new Settings(deviceStorage()).isSilent = target.checked;
  render();
});

// Also runs when the browser restores this page with the back button.
window.addEventListener('pageshow', render);
