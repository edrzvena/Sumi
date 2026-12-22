import { furiganaNodes } from '../furigana.js';
import { Quiz } from './quiz.js';

const QUESTIONS = {
  sound: 'Bagaimana bunyinya?',
  meaning: 'Apa arti kanji ini?',
  word: 'Bagaimana kata ini dibaca?',
  vocabulary: 'Apa arti kata ini?',
  sentence: 'Apa arti kalimat ini?',
};

const SIZES = { word: 'is-word', vocabulary: 'is-word', sentence: 'is-sentence' };

const LONG_WORD = 5;

/** Whether a word needs smaller letters to fit on one line. */
export function isLongWord(text) {
  return text.length > LONG_WORD;
}

/** Shows a quiz: a look at the answers, the questions, then a summary. */
export class QuizView {
  #root;
  #lesson;
  #onPassed;
  #summaryAction;
  #ask;
  #speak;
  #speakSentence;
  #quiz = null;

  /**
   * @param onPassed called with the items that were missed at least once
   * @param summaryAction returns `{ note, label, href | onClick }` for the summary; without it none is shown
   * @param ask 'sound' to read, 'text' to listen
   * @param speakSentence like speak, for whole sentences
   * @param speak plays Japanese text; without it the quiz is silent
   */
  constructor(root, { lesson, onPassed, summaryAction, ask = 'sound', speak = () => {}, speakSentence = () => {} }) {
    this.#root = root;
    this.#lesson = lesson;
    this.#onPassed = onPassed;
    this.#summaryAction = summaryAction;
    this.#ask = ask;
    this.#speak = speak;
    this.#speakSentence = speakSentence;
  }

  open() {
    const { quiz } = this.#lesson;
    this.#show(
      element('h2', { textContent: 'Ingat dulu yang ini' }),
      this.#readings(quiz),
      element('button', { type: 'button', className: 'button-primary', textContent: 'Mulai kuis', onclick: () => this.start() }),
    );
  }

  /** Goes straight to the questions. */
  start() {
    this.#quiz = new Quiz({ items: this.#lesson.quiz, known: this.#lesson.known, ask: this.#ask });
    this.#question();
  }

  #question() {
    const { current, doneCount, total, rightAnswer } = this.#quiz;
    const isListening = this.#ask === 'text';
    const heading = element('h2', { textContent: isListening ? 'Huruf mana yang kamu dengar?' : QUESTIONS[current.kind], tabIndex: -1 });
    const result = element('p', { className: 'quiz-result' });
    result.setAttribute('role', 'status');
    const next = element('button', {
      type: 'button',
      className: 'button-primary',
      textContent: 'Lanjut',
      hidden: true,
      onclick: () => {
        this.#quiz.next();
        if (this.#quiz.isFinished) this.#summary();
        else this.#question();
      },
    });

    const choices = current.choices.map((option) => element('button', {
      type: 'button',
      textContent: option,
      ...(isListening ? { className: 'kana', lang: 'ja' } : current.kind === 'word' ? { lang: 'ja' } : {}),
      onclick: (event) => {
        const isRight = this.#quiz.answer(option);
        for (const choice of choices) {
          choice.disabled = true;
          if (choice.textContent === rightAnswer) choice.dataset.state = 'right';
        }
        if (!isRight) event.currentTarget.dataset.state = 'wrong';
        result.replaceChildren(
          isRight ? 'Benar. ' : 'Belum tepat. ',
          ...(isRight && !['word', 'sentence'].includes(current.kind) ? [] : explain(current)),
          isRight ? '' : ' Nanti muncul lagi.',
        );
        if (!isListening) this.#say(current);
        next.hidden = false;
        next.focus();
      },
    }));

    this.#show(
      element('p', { className: 'quiz-count', textContent: `${doneCount} dari ${total} benar` }),
      heading,
      isListening
        ? element('button', { type: 'button', className: 'quiz-glyph quiz-play', textContent: 'Putar lagi', onclick: () => this.#speak(current.text) })
        : element('p', { className: `quiz-glyph kana ${SIZES[current.kind] ?? ''} ${isLongWord(current.text) ? 'is-long' : ''}`, lang: 'ja' }, [element('span', {}, shown(current))]),
      element('div', { className: `quiz-choices ${current.kind === 'sentence' ? 'is-long' : ''}` }, choices),
      result,
      next,
    );
    heading.focus();
    if (isListening) this.#speak(current.text);
  }

  #summary() {
    const { missed } = this.#quiz;
    this.#onPassed(missed);
    if (!this.#summaryAction) return;
    const { note, label, href, onClick } = this.#summaryAction();
    const heading = element('h2', { textContent: 'Kuis selesai.', tabIndex: -1 });
    this.#show(
      heading,
      element('p', {
        textContent: missed.length === 0 ? 'Semuanya langsung benar.' : 'Yang ini perlu kamu latih lagi:',
      }),
      ...(missed.length > 0 ? [this.#readings(missed)] : []),
      ...(note ? [element('p', { textContent: note })] : []),
      href
        ? element('a', { className: 'button-primary', href, textContent: label })
        : element('button', { type: 'button', className: 'button-primary', textContent: label, onclick: onClick }),
    );
    heading.focus();
  }

  #readings(items) {
    return element('ul', { className: 'readings' }, items.map(({ text, sound, kind, meaning, furigana }) => (
      element('li', { className: SIZES[kind] ?? '' }, [kana(text, furigana), element('span', { textContent: meaning ? `${sound}, ${meaning}` : sound })])
    )));
  }

  /** A kanji on its own has no fixed sound, so only kana and whole words are spoken. */
  #say({ text, sound, kind, furigana }) {
    if (kind === 'sound') this.#speak(text);
    if (kind === 'word') this.#speak(sound);
    if (kind === 'vocabulary') this.#speak(furigana.map((part) => part.ruby ?? part.text).join(''));
    if (kind === 'sentence') this.#speakSentence(text);
  }

  #show(...children) {
    this.#root.replaceChildren(...children);
  }
}

function explain({ text, sound, kind, meaning }) {
  if (kind === 'sentence') return [`Artinya: ${sound}`];
  if (kind === 'meaning' || kind === 'vocabulary') return [kana(text), ` artinya ${sound}.`];
  return [kana(text), ` dibaca ${sound}${meaning ? `, artinya ${meaning}` : ''}.`];
}

function kana(text, furigana) {
  return element('span', { className: 'kana', lang: 'ja' }, shown({ text, furigana }));
}

function shown({ text, furigana }) {
  return furigana ? furiganaNodes(furigana) : [text];
}

function element(tag, properties = {}, children = []) {
  const node = Object.assign(document.createElement(tag), properties);
  node.append(...children);
  return node;
}
