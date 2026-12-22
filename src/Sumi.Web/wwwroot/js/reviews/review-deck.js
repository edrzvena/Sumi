const KEY = 'sumi.reviews.v1';

const keyOf = ({ item, kind }) => `${kind}:${item}`;

/** Everything the learner has to keep fresh, kept on this device. */
export class ReviewDeck {
  #storage;
  #entries = new Map(); // key → { item, kind, source, memory, dueAt }

  constructor(storage) {
    this.#storage = storage;
    this.#load();
  }

  /**
   * Starts keeping items that are not in the deck yet, due at once. Returns the ones that were new.
   * @param source 'curriculum' for lessons, 'personal' for what the learner picked
   */
  add(items, now = new Date(), source = 'curriculum') {
    this.#load();
    const added = items.filter((item) => !this.#entries.has(keyOf(item)));
    for (const { item, kind } of added) {
      this.#set({ item, kind, source, memory: null, dueAt: now.toISOString() });
    }
    this.#save();
    return added;
  }

  /** Stops keeping items. */
  remove(items) {
    this.#load();
    for (const item of items) this.#entries.delete(keyOf(item));
    this.#save();
  }

  /** Why an item is in the deck, or null when it is not. */
  sourceOf(item) {
    return this.#sorted().find((entry) => entry.item === item && !['word', 'vocabulary'].includes(entry.kind))?.source ?? null;
  }

  /** Takes over what the server scheduled. */
  apply(scheduled) {
    this.#load();
    for (const { item, kind, memory, dueAt } of scheduled) {
      const { source = 'curriculum' } = this.#entries.get(keyOf({ item, kind })) ?? {};
      this.#set({ item, kind, source, memory, dueAt });
    }
    this.#save();
  }

  /** Brings items back today, however far away they were. */
  makeDue(items, now = new Date()) {
    this.#load();
    for (const item of items) {
      const entry = this.#entries.get(keyOf(item));
      if (entry && new Date(entry.dueAt) > now) this.#set({ ...entry, dueAt: now.toISOString() });
    }
    this.#save();
  }

  /** Items due today, most overdue first. Without sound, items that must be heard are left out but stay due. */
  due(now = new Date(), { canHear = true } = {}) {
    const tomorrow = startOfTomorrow(now);
    return this.#sorted().filter(({ dueAt, kind }) => new Date(dueAt) < tomorrow && (canHear || kind !== 'listen'));
  }

  /** Items that are not due yet, soonest first. */
  upcoming(now = new Date(), { canHear = true } = {}) {
    const tomorrow = startOfTomorrow(now);
    return this.#sorted().filter(({ dueAt, kind }) => new Date(dueAt) >= tomorrow && (canHear || kind !== 'listen'));
  }

  #sorted() {
    this.#load();
    return [...this.#entries.values()].sort((a, b) => new Date(a.dueAt) - new Date(b.dueAt));
  }

  #set(entry) {
    this.#entries.set(keyOf(entry), entry);
  }

  /** What is stored wins, since another tab may have saved something since. */
  #load() {
    let stored = null;
    try {
      stored = JSON.parse(this.#storage.getItem(KEY));
    } catch {
      // Unreadable data counts as none.
    }
    if (!Array.isArray(stored?.items)) return;
    for (const entry of stored.items) {
      if (typeof entry?.item === 'string' && entry.kind && !Number.isNaN(Date.parse(entry.dueAt))) this.#set(entry);
    }
  }

  #save() {
    try {
      this.#storage.setItem(KEY, JSON.stringify({ items: [...this.#entries.values()] }));
    } catch {
      // Storage is full or blocked: the deck then lasts until the page is closed.
    }
  }
}

function startOfTomorrow(now) {
  return new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1);
}
