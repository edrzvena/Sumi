const CHOICES = 4;

/** Reading quiz: shows Japanese text and asks for its sound. Missed items come back at the end. */
export class Quiz {
  current = null; // { text, sound, choices }
  missed = [];
  doneCount = 0;

  #items;
  #knownSounds;
  #queue;
  #answered = false;

  constructor({ items, knownSounds }) {
    this.#items = items;
    this.#knownSounds = knownSounds;
    this.#queue = shuffle(items);
    this.#ask();
  }

  get isFinished() {
    return this.current === null;
  }

  get total() {
    return this.#items.length;
  }

  /** Returns whether the sound is right. Only the first answer to a question counts. */
  answer(sound) {
    const isRight = sound === this.current.sound;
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
    this.#ask();
  }

  #ask() {
    this.#answered = false;
    const item = this.#queue[0];
    this.current = item ? { ...item, choices: this.#choicesFor(item.sound) } : null;
  }

  /** Prefers sounds from this lesson, then fills up with earlier ones. */
  #choicesFor(sound) {
    const own = shuffle(this.#items.map((i) => i.sound));
    const others = new Set([...own, ...shuffle(this.#knownSounds)]);
    others.delete(sound);
    return shuffle([sound, ...[...others].slice(0, CHOICES - 1)]);
  }
}

function shuffle(values) {
  const result = [...values];
  for (let i = result.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [result[i], result[j]] = [result[j], result[i]];
  }
  return result;
}
