import { ReviewDeck } from '../reviews/review-deck.js';
import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';

const storage = deviceStorage();
if (!new Progress(storage).isEmpty) {
  const dueCount = new ReviewDeck(storage).due().length;
  const start = document.getElementById('start');
  start.href = dueCount > 0 ? start.dataset.reviewHref : start.dataset.returningHref;
  start.textContent = dueCount > 0 ? 'Ulangi yang mulai terlupa' : 'Lanjutkan belajar';
  document.getElementById('start-note').textContent = 'Progresmu tersimpan di perangkat ini.';
}
