import { ReviewDeck } from '../reviews/review-deck.js';
import { Speech } from '../speech.js';
import { setUpTabs } from '../tabs.js';
import { Settings } from '../today/settings.js';
import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';

const SCRIPT_KEY = 'sumi.script';
const LEVEL_KEY = 'sumi.level';
const PREVIEW_LETTERS = 6;

const byId = (id) => document.getElementById(id);
const storage = deviceStorage();

const select = setUpTabs((panelId) => remember(SCRIPT_KEY, panelId));

function remember(key, value) {
  try {
    storage.setItem(key, value);
  } catch {
    // The page then opens on the first tab and level next time.
  }
}

/** The address names the level; without one the page goes back to the last level that was chosen. */
function openLastLevel() {
  const chosen = new URLSearchParams(location.search).get('level');
  if (chosen) {
    remember(LEVEL_KEY, chosen);
    return;
  }
  const last = storage.getItem(LEVEL_KEY);
  if (/^n[1-4]$/.test(last)) location.replace(`?level=${last}${location.hash}`);
}

// Progress

function renderPanel(panel, progress) {
  for (const tile of panel.querySelectorAll('.tile')) {
    const { letter, quiz } = tile.dataset;
    tile.dataset.done = letter ? progress.isWritten(letter) : progress.isQuizPassed(quiz);
  }

  const lessons = JSON.parse(panel.querySelector('.lesson-order').textContent);
  if ('topic' in lessons[0]) {
    renderTopics(panel, lessons, progress);
    return;
  }
  const letters = lessons.flatMap((lesson) => lesson.letters);
  const written = letters.filter((letter) => progress.isWritten(letter)).length;
  panel.querySelector('.track-fill').style.width = `${(written / letters.length) * 100}%`;
  panel.querySelector('.lessons-count').textContent = `${written} dari ${letters.length} sudah bisa kamu tulis.`;

  const next = lessons.find((lesson) => !progress.isLessonFinished(lesson));
  const button = panel.querySelector('[data-continue]');
  button.hidden = !next;
  if (!next) return;

  const left = next.letters.filter((letter) => !progress.isWritten(letter));
  const items = left.length > 0 ? left : next.quiz;
  const kana = document.createElement('span');
  kana.className = 'kana';
  kana.lang = 'ja';
  kana.textContent = items.slice(0, PREVIEW_LETTERS).join(' ');
  button.href = next.url;
  button.replaceChildren(left.length > 0 ? 'Belajar ' : 'Kuis ', kana, items.length > PREVIEW_LETTERS ? ' …' : '');
}

function renderTopics(panel, lessons, progress) {
  const isDone = ({ slug }) => progress.isQuizPassed(slug);
  const countWords = (list) => list.reduce((sum, { wordCount }) => sum + wordCount, 0);
  const next = lessons.find((lesson) => !isDone(lesson));

  const total = countWords(lessons);
  const learnt = countWords(lessons.filter(isDone));
  panel.querySelector('.track-fill').style.width = `${(learnt / total) * 100}%`;
  panel.querySelector('.lessons-count').textContent = `${learnt} dari ${total} kata sudah kamu pelajari.`;

  const button = panel.querySelector('[data-continue]');
  button.hidden = !next;
  if (next) {
    button.href = next.url;
    button.textContent = `${learnt === 0 ? 'Mulai' : 'Lanjut'}: ${next.topic}`;
  }

  for (const link of panel.querySelectorAll('[data-topic]')) {
    const own = lessons.filter(({ topic }) => topic === link.dataset.topic);
    link.href = (own.find((lesson) => !isDone(lesson)) ?? own[0]).url;
    link.dataset.done = own.every(isDone);
    const done = countWords(own.filter(isDone));
    link.querySelector('.topic-count').textContent = done > 0 ? `${done} dari ${countWords(own)} kata` : `${countWords(own)} kata`;
  }
}

async function render() {
  const progress = new Progress(storage);
  for (const panel of document.querySelectorAll('[role="tabpanel"]')) renderPanel(panel, progress);
  for (const guide of document.querySelectorAll('[data-guide]')) {
    guide.dataset.done = progress.isGuideFinished(guide.dataset.guide);
  }

  // Finding a voice can take a moment; the page is usable before that.
  const deck = new ReviewDeck(storage);
  renderDue(deck.due(new Date(), { canHear: false }).length);
  if (!new Settings(storage).isSilent && await new Speech().ready()) renderDue(deck.due().length);
}

function renderDue(dueCount) {
  byId('review-link').hidden = dueCount === 0;
  byId('review-due').textContent = `${dueCount} yang mulai terlupa`;
}

openLastLevel();
select(location.hash.slice(1) || storage.getItem(SCRIPT_KEY));

// Also runs when the browser restores this page with the back button.
window.addEventListener('pageshow', render);
