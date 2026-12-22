import { ReviewDeck } from '../reviews/review-deck.js';
import { Speech } from '../speech.js';
import { Settings } from '../today/settings.js';
import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';

const SCRIPT_KEY = 'sumi.script';
const PREVIEW_LETTERS = 6;

const byId = (id) => document.getElementById(id);
const tabs = [...document.querySelectorAll('[role="tab"]')];
const storage = deviceStorage();

// Tabs

function select(tab) {
  for (const other of tabs) {
    const isSelected = other === tab;
    other.setAttribute('aria-selected', isSelected);
    other.tabIndex = isSelected ? 0 : -1;
    panelOf(other).hidden = !isSelected;
  }
}

function panelOf(tab) {
  return byId(tab.getAttribute('aria-controls'));
}

function choose(tab) {
  select(tab);
  try {
    storage.setItem(SCRIPT_KEY, panelOf(tab).id);
  } catch {
    // The page then opens on the first tab next time.
  }
}

for (const [i, tab] of tabs.entries()) {
  tab.addEventListener('click', () => choose(tab));
  tab.addEventListener('keydown', ({ key }) => {
    const step = { ArrowRight: 1, ArrowLeft: -1 }[key];
    if (!step) return;
    const next = tabs.at((i + step) % tabs.length);
    choose(next);
    next.focus();
  });
}

// Progress

function renderPanel(panel, progress) {
  for (const tile of panel.querySelectorAll('.tile')) {
    const { letter, quiz } = tile.dataset;
    tile.dataset.done = letter ? progress.isWritten(letter) : progress.isQuizPassed(quiz);
  }

  const lessons = JSON.parse(panel.querySelector('.lesson-order').textContent);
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

async function render() {
  const progress = new Progress(storage);
  for (const tab of tabs) renderPanel(panelOf(tab), progress);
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

const wanted = location.hash.slice(1) || storage.getItem(SCRIPT_KEY);
select(tabs.find((tab) => panelOf(tab).id === wanted) ?? tabs[0]);

// Also runs when the browser restores this page with the back button.
window.addEventListener('pageshow', render);
