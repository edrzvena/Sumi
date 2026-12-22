import { furiganaNodes } from '../furigana.js';
import { ReviewDeck } from '../reviews/review-deck.js';
import { startReviewing } from '../reviews/start-reviewing.js';
import { Speech } from '../speech.js';
import { Settings } from '../today/settings.js';
import { trackStudyTime } from '../today/study-log.js';
import { deviceStorage } from './device-storage.js';
import { Progress } from './progress.js';
import { isLongWord, QuizView } from './quiz-view.js';

const MAX_SENTENCES = 3;

const byId = (id) => document.getElementById(id);
const root = byId('lesson');
const lesson = JSON.parse(byId('lesson-data').textContent);
const storage = deviceStorage();
const progress = new Progress(storage);
const deck = new ReviewDeck(storage);
const speech = new Speech();
const { isSilent } = new Settings(storage);

let index = 0;
let canHear = false;

const plainText = (furigana) => furigana.map(({ text }) => text).join('');

/** Every word, then a few of the sentences that were just shown. */
function quizItems() {
  const words = lesson.words.map(({ id, word }) => ({
    id, text: word.written, sound: word.meaning, kind: 'vocabulary', furigana: word.furigana,
  }));
  const sentences = new Map(lesson.words
    .filter(({ example }) => example)
    .map(({ example: { meaning, furigana } }) => [meaning, { text: plainText(furigana), sound: meaning, kind: 'sentence', furigana }]));
  return [...words, ...[...sentences.values()].slice(0, MAX_SENTENCES)];
}

const quizView = new QuizView(byId('quiz'), {
  lesson: { quiz: quizItems(), known: lesson.known },
  speak: (text) => canHear && speech.speak(text),
  speakSentence: (text) => canHear && speech.speakSentence(text),
  onPassed: (missed) => {
    progress.markQuizPassed(lesson.slug);
    const ids = (items) => items.filter(({ id }) => id).map(({ id }) => id);
    startReviewing(root.dataset.scheduleUrl, deck, 'vocabulary', ids(quizItems()), ids(missed));
  },
  summaryAction: () => (root.dataset.nextUrl
    ? { note: 'Kata-kata ini akan muncul lagi di Ulangan saat mulai terlupa.', label: 'Lanjut ke kata berikutnya', href: root.dataset.nextUrl }
    : { label: 'Lihat semua kata', href: root.dataset.lessonsUrl }),
});

function render() {
  const { word, example } = lesson.words[index];
  byId('count').textContent = `${index + 1} dari ${lesson.words.length}`;
  byId('word').replaceChildren(...furiganaNodes(word.furigana));
  byId('word').classList.toggle('is-long', isLongWord(word.written));
  byId('meaning').textContent = word.meaning;
  byId('meaning').lang = word.isTranslated ? '' : 'en';
  byId('listen-word').setAttribute('aria-label', `Dengar ${word.reading}`);
  byId('example').hidden = !example;
  if (example) {
    byId('example-text').replaceChildren(...furiganaNodes(example.furigana));
    byId('example-meaning').textContent = example.meaning;
  }
  byId('listen-word').hidden = byId('listen-example').hidden = !canHear;
  byId('previous').hidden = index === 0;
  byId('next').textContent = index + 1 < lesson.words.length ? 'Lanjut' : 'Mulai kuis';
}

function open(next) {
  index = next;
  render();
  byId('word').focus();
  sayWord();
}

function sayWord() {
  if (canHear) speech.speak(lesson.words[index].word.reading);
}

byId('next').addEventListener('click', () => {
  if (index + 1 < lesson.words.length) {
    open(index + 1);
    return;
  }
  byId('card').hidden = true;
  byId('quiz').hidden = false;
  byId('count').textContent = '';
  quizView.start();
});
byId('previous').addEventListener('click', () => open(index - 1));
byId('listen-word').addEventListener('click', sayWord);
byId('listen-example').addEventListener('click', () => speech.speakSentence(plainText(lesson.words[index].example.furigana)));

byId('card').hidden = false;
render();
trackStudyTime(storage);
if (!isSilent) {
  speech.ready().then((isReady) => {
    canHear = isReady;
    render();
  });
}
