const CHOICES = 4;

/**
 * Multiple choice over readings `{ text, sound, kind }`. By default it shows Japanese text and asks for its
 * sound; with `ask: 'text'` it is the other way around. Missed items come back at the end.
 */
export class Quiz {
  current = null; // { text, sound, choices }
  missed = [];
  doneCount = 0;

  #items;
  #known;
  #ask;
  #queue;
  #answered = false;

  /** @param known readings that wrong choices may be taken from, if they are of the same kind */
  constructor({ items, known, ask = 'sound' }) {
    this.#items = items;
    this.#known = known;
    this.#ask = ask;
    this.#queue = shuffle(items);
    this.#showNext();
  }

  get isFinished() {
    return this.current === null;
  }

  get total() {
    return this.#items.length;
  }

  /** What the right choice is. */
  get rightAnswer() {
    return this.current[this.#ask];
  }

  /** Returns whether the choice is right. Only the first answer to a question counts. */
  answer(choice) {
    const isRight = choice === this.rightAnswer;
    if (this.#answered) return isRight;
    this.#answered = true;

    const item = this.#queue.shift();
    if (isRight) {
      this.doneCount++;
    } else {
      this.#queue.push(item);
      if (!this.missed.includes(item)) this.missed.push(item);
    }
    return isRight;
  }

  next() {
    this.#showNext();
  }

  #showNext() {
    this.#answered = false;
    const item = this.#queue[0];
    this.current = item ? { ...item, choices: this.#choicesFor(item) } : null;
  }

  /** Prefers the items of this quiz, then fills up with other known ones. */
  #choicesFor(item) {
    const isUsable = (other) => other.sound !== item.sound && other.kind === item.kind
      && (this.#ask === 'sound' || isKatakana(other.text) === isKatakana(item.text));
    const others = new Set([...shuffle(this.#items), ...shuffle(this.#known)].filter(isUsable).map((r) => r[this.#ask]));
    return shuffle([item[this.#ask], ...[...others].slice(0, CHOICES - 1)]);
  }
}

function isKatakana(text) {
  return /[ァ-ヺ]/.test(text);
}

function shuffle(values) {
  const result = [...values];
  for (let i = result.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [result[i], result[j]] = [result[j], result[i]];
  }
  return result;
}
