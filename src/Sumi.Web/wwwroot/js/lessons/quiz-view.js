import { Quiz } from './quiz.js';

/** Shows the reading quiz of one lesson: a look at the sounds, the questions, then a summary. */
export class QuizView {
  #root;
  #lesson;
  #onPassed;
  #summaryAction;
  #quiz = null;

  /**
   * @param onPassed called with the items that were missed at least once
   * @param summaryAction returns `{ note, label, href | onClick }` for the summary; without it none is shown
   */
  constructor(root, { lesson, onPassed, summaryAction }) {
    this.#root = root;
    this.#lesson = lesson;
    this.#onPassed = onPassed;
    this.#summaryAction = summaryAction;
  }

  open() {
    const { quiz } = this.#lesson;
    this.#show(
      element('h2', { textContent: 'Ingat bunyinya dulu' }),
      this.#readings(quiz),
      element('button', { type: 'button', className: 'button-primary', textContent: 'Mulai kuis', onclick: () => this.start() }),
    );
  }

  /** Goes straight to the questions. */
  start() {
    this.#quiz = new Quiz({ items: this.#lesson.quiz, knownSounds: this.#lesson.knownSounds });
    this.#question();
  }

  #question() {
    const { current, doneCount, total } = this.#quiz;
    const heading = element('h2', { textContent: 'Bagaimana bunyinya?', tabIndex: -1 });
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

    const choices = current.choices.map((sound) => element('button', {
      type: 'button',
      textContent: sound,
      onclick: (event) => {
        const isRight = this.#quiz.answer(sound);
        for (const choice of choices) {
          choice.disabled = true;
          if (choice.textContent === current.sound) choice.dataset.state = 'right';
        }
        if (!isRight) event.currentTarget.dataset.state = 'wrong';
        result.replaceChildren(
          isRight ? 'Benar.' : 'Belum tepat. ', ...(isRight ? [] : [kana(current.text), ` dibaca ${current.sound}. Nanti muncul lagi.`]),
        );
        next.hidden = false;
        next.focus();
      },
    }));

    this.#show(
      element('p', { className: 'quiz-count', textContent: `${doneCount} dari ${total} benar` }),
      heading,
      element('p', { className: 'quiz-glyph kana', lang: 'ja', textContent: current.text }),
      element('div', { className: 'quiz-choices' }, choices),
      result,
      next,
    );
    heading.focus();
  }

  #summary() {
    const { missed } = this.#quiz;
    this.#onPassed(missed);
    if (!this.#summaryAction) return;
    const { note, label, href, onClick } = this.#summaryAction();
    const heading = element('h2', { textContent: `Kuis ${this.#lesson.title.toLowerCase()} selesai.`, tabIndex: -1 });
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
    return element('ul', { className: 'readings' }, items.map(({ text, sound }) => element('li', {}, [kana(text), sound])));
  }

  #show(...children) {
    this.#root.replaceChildren(...children);
  }
}

function kana(text) {
  return element('span', { className: 'kana', lang: 'ja', textContent: text });
}

function element(tag, properties = {}, children = []) {
  const node = Object.assign(document.createElement(tag), properties);
  node.append(...children);
  return node;
}
