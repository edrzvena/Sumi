import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';

function render() {
  const progress = new Progress(deviceStorage());
  const lessons = [...document.querySelectorAll('.lesson-row')].map((row) => ({
    row,
    slug: row.dataset.slug,
    title: row.dataset.title,
    letters: [...row.dataset.letters],
  }));

  for (const lesson of lessons) {
    const written = lesson.letters.filter((letter) => progress.isWritten(letter)).length;
    const state = lesson.row.querySelector('.lesson-state');
    if (progress.isLessonFinished(lesson)) {
      lesson.row.dataset.state = 'finished';
      state.textContent = 'Selesai';
    } else if (written === lesson.letters.length && written > 0) {
      state.textContent = 'Tinggal kuis';
    } else if (written > 0) {
      state.textContent = `${written} dari ${lesson.letters.length} huruf`;
    }
  }

  const letters = lessons.flatMap((lesson) => lesson.letters);
  const written = letters.filter((letter) => progress.isWritten(letter)).length;
  document.getElementById('written-count').textContent = written;
  document.getElementById('track-fill').style.width = `${(written / letters.length) * 100}%`;

  const next = lessons.find((lesson) => !progress.isLessonFinished(lesson));
  const button = document.getElementById('continue');
  if (!next) {
    button.href = lessons[0].row.href;
    button.textContent = 'Semua hiragana selesai. Ulangi dari awal';
  } else if (!progress.isEmpty) {
    button.href = next.row.href;
    button.textContent = `Lanjutkan ${next.title.toLowerCase()}`;
  }
}

// Also runs when the browser restores this page with the back button.
window.addEventListener('pageshow', render);
