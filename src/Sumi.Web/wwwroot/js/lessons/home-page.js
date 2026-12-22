import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';

if (!new Progress(deviceStorage()).isEmpty) {
  const start = document.getElementById('start');
  start.href = start.dataset.returningHref;
  start.textContent = 'Lanjutkan belajar';
  document.getElementById('start-note').textContent = 'Progresmu tersimpan di perangkat ini.';
}
