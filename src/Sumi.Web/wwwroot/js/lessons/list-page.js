import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';
import { ReviewDeck } from '../reviews/review-deck.js';

function readLesson(row, stageTitle) {
  return { row, stageTitle, slug: row.dataset.slug, title: row.dataset.title, letters: [...row.dataset.letters] };
}

function renderLesson(lesson, progress) {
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

function render() {
  const progress = new Progress(deviceStorage());
  const lessons = [];

  for (const stage of document.querySelectorAll('.stage')) {
    const own = [...stage.querySelectorAll('.lesson-row')].map((row) => readLesson(row, stage.dataset.title));
    own.forEach((lesson) => renderLesson(lesson, progress));
    lessons.push(...own);

    const letters = own.flatMap((lesson) => lesson.letters);
    const written = letters.filter((letter) => progress.isWritten(letter)).length;
    stage.querySelector('.written-count').textContent = written;
    stage.querySelector('.track-fill').style.width = `${(written / letters.length) * 100}%`;
  }

  const dueCount = new ReviewDeck(deviceStorage()).due().length;
  document.getElementById('review-link').hidden = dueCount === 0;
  document.getElementById('review-due').textContent = `${dueCount} yang mulai terlupa`;

  const next = lessons.find((lesson) => !progress.isLessonFinished(lesson));
  const button = document.getElementById('continue');
  if (!next) {
    button.href = lessons[0].row.href;
    button.textContent = 'Semua pelajaran selesai. Ulangi dari awal';
  } else if (!progress.isEmpty) {
    button.href = next.row.href;
    button.textContent = `Lanjutkan ${next.stageTitle.toLowerCase()}, ${next.title.toLowerCase()}`;
  }
}

// Also runs when the browser restores this page with the back button.
window.addEventListener('pageshow', render);
