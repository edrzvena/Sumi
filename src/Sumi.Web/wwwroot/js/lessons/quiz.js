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
    const isUsable = (other) => other.kind === item.kind && !meansTheSame(other, item)
      && (this.#ask === 'sound' || isKatakana(other.text) === isKatakana(item.text));
    const others = [];
    for (const other of [...shuffle(this.#items), ...shuffle(this.#known)]) {
      if (others.length === CHOICES - 1) break;
      if (isUsable(other) && !others.some((chosen) => meansTheSame(chosen, other))) others.push(other);
    }
    return shuffle([item, ...others].map((reading) => reading[this.#ask]));
  }
}

/** Two answers clash when they are equal, or are lists of meanings that have one in common. */
function meansTheSame(a, b) {
  if (a.sound === b.sound) return true;
  if (a.kind !== 'meaning' && a.kind !== 'vocabulary') return false;
  const meanings = a.sound.split(', ');
  return b.sound.split(', ').some((meaning) => meanings.includes(meaning));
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
