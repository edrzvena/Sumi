import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';
import { Speech } from '../speech.js';
import { Settings } from '../today/settings.js';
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

async function render() {
  const storage = deviceStorage();
  const progress = new Progress(storage);
  for (const guide of document.querySelectorAll('[data-guide]')) {
    if (!progress.isGuideFinished(guide.dataset.guide)) continue;
    guide.dataset.state = 'finished';
    guide.querySelector('.lesson-state').textContent = 'Selesai';
  }
  const lessons = [];

  for (const stage of document.querySelectorAll('.stage[data-title]')) {
    const own = [...stage.querySelectorAll('.lesson-row[data-slug]')].map((row) => readLesson(row, stage.dataset.title));
    own.forEach((lesson) => renderLesson(lesson, progress));
    lessons.push(...own);

    const letters = own.flatMap((lesson) => lesson.letters);
    const written = letters.filter((letter) => progress.isWritten(letter)).length;
    stage.querySelector('.written-count').textContent = written;
    stage.querySelector('.track-fill').style.width = `${(written / letters.length) * 100}%`;
  }

  const next = lessons.find((lesson) => !progress.isLessonFinished(lesson));
  const button = document.getElementById('continue');
  if (!next) {
    button.href = lessons[0].row.href;
    button.textContent = 'Semua pelajaran selesai. Ulangi dari awal';
  } else if (!progress.isEmpty) {
    button.href = next.row.href;
    button.textContent = `Lanjutkan ${next.stageTitle.toLowerCase()}, ${next.title.toLowerCase()}`;
  }

  // Finding a voice can take a moment; the page is usable before that.
  const deck = new ReviewDeck(storage);
  renderDue(deck.due(new Date(), { canHear: false }).length);
  if (!new Settings(storage).isSilent && await new Speech().ready()) renderDue(deck.due().length);
}

function renderDue(dueCount) {
  document.getElementById('review-link').hidden = dueCount === 0;
  document.getElementById('review-due').textContent = `${dueCount} yang mulai terlupa`;
}

// Also runs when the browser restores this page with the back button.
window.addEventListener('pageshow', render);
