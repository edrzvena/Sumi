const KEY = 'sumi.study-days.v1';
const MAX_PAUSE_SECONDS = 30;
const MIN_SECONDS_PER_DAY = 60;

/** Active study time per calendar day, kept on this device. */
export class StudyLog {
  #storage;
  #days = {}; // 'YYYY-MM-DD' → seconds
  #lastTouch = null;

  constructor(storage) {
    this.#storage = storage;
    this.#load();
  }

  /** Call whenever the learner does something; the time since the previous call counts as studying. */
  touch(now = new Date()) {
    if (this.#lastTouch !== null) {
      const seconds = Math.min(Math.max((now - this.#lastTouch) / 1000, 0), MAX_PAUSE_SECONDS);
      this.#load(); // another tab may have saved something since
      const day = keyOf(now);
      this.#days[day] = (this.#days[day] ?? 0) + seconds;
      this.#save();
    }
    this.#lastTouch = now;
  }

  secondsOn(date) {
    return Math.round(this.#days[keyOf(date)] ?? 0);
  }

  /** Study days in a row up to today, or up to yesterday when today has not counted yet. */
  streak(now = new Date()) {
    const day = new Date(now.getFullYear(), now.getMonth(), now.getDate());
    if (!this.#counts(day)) day.setDate(day.getDate() - 1);
    let length = 0;
    for (; this.#counts(day); day.setDate(day.getDate() - 1)) length++;
    return length;
  }

  #counts(date) {
    return this.secondsOn(date) >= MIN_SECONDS_PER_DAY;
  }

  #load() {
    let stored = null;
    try {
      stored = JSON.parse(this.#storage.getItem(KEY));
    } catch {
      // Unreadable data counts as none.
    }
    for (const [day, seconds] of Object.entries(stored ?? {})) {
      if (Number.isFinite(seconds)) this.#days[day] = Math.max(seconds, this.#days[day] ?? 0);
    }
  }

  #save() {
    try {
      this.#storage.setItem(KEY, JSON.stringify(this.#days));
    } catch {
      // Storage is full or blocked: the time then lasts until the page is closed.
    }
  }
}

/** Counts time on this page as study time, for as long as the learner keeps doing things. */
export function trackStudyTime(storage) {
  const log = new StudyLog(storage);
  for (const event of ['pointerdown', 'pointerup', 'keydown']) {
    document.addEventListener(event, () => log.touch(), { capture: true, passive: true });
  }
}

function keyOf(date) {
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
