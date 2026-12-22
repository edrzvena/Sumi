const KEY = 'sumi.progress.v1';

/** Learning progress kept on this device. */
export class Progress {
  #storage;
  #data = { written: [], quizzes: [], guides: [] };

  constructor(storage) {
    this.#storage = storage;
    this.#load();
  }

  isWritten(character) {
    return this.#data.written.includes(character);
  }

  isQuizPassed(slug) {
    return this.#data.quizzes.includes(slug);
  }

  /** @param name 'intro' or 'typing' */
  isGuideFinished(name) {
    return this.#data.guides.includes(name);
  }

  /** @param {{slug: string, letters: string[]}} lesson */
  isLessonFinished({ slug, letters }) {
    return this.isQuizPassed(slug) && letters.every((letter) => this.isWritten(letter));
  }

  get isEmpty() {
    return Object.values(this.#data).every((list) => list.length === 0);
  }

  markWritten(character) {
    this.#add('written', character);
  }

  markQuizPassed(slug) {
    this.#add('quizzes', slug);
  }

  markGuideFinished(name) {
    this.#add('guides', name);
  }

  #add(list, value) {
    this.#load(); // another tab may have saved something since
    if (this.#data[list].includes(value)) return;
    this.#data[list].push(value);
    try {
      this.#storage.setItem(KEY, JSON.stringify(this.#data));
    } catch {
      // Storage is full or blocked: progress then lasts until the page is closed.
    }
  }

  /** Merges what is stored into what is already known. */
  #load() {
    let stored = null;
    try {
      stored = JSON.parse(this.#storage.getItem(KEY));
    } catch {
      // Unreadable progress counts as none.
    }
    for (const list of Object.keys(this.#data)) {
      const values = Array.isArray(stored?.[list]) ? stored[list] : [];
      this.#data[list] = [...new Set([...this.#data[list], ...values])];
    }
  }
}
