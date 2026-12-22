const KEY = 'sumi.settings.v1';
const DAILY_TARGETS = [5, 10, 20];

/** The learner's choices, kept on this device. */
export class Settings {
  #storage;
  #data = { dailyTargetMinutes: null, isSilent: false };

  constructor(storage) {
    this.#storage = storage;
    let stored = null;
    try {
      stored = JSON.parse(storage.getItem(KEY));
    } catch {
      // Unreadable choices count as none.
    }
    if (DAILY_TARGETS.includes(stored?.dailyTargetMinutes)) this.#data.dailyTargetMinutes = stored.dailyTargetMinutes;
    if (typeof stored?.isSilent === 'boolean') this.#data.isSilent = stored.isSilent;
  }

  /** Minutes per day, or null when the learner has not chosen yet. */
  get dailyTargetMinutes() {
    return this.#data.dailyTargetMinutes;
  }

  set dailyTargetMinutes(minutes) {
    this.#set({ dailyTargetMinutes: minutes });
  }

  get isSilent() {
    return this.#data.isSilent;
  }

  set isSilent(isSilent) {
    this.#set({ isSilent });
  }

  #set(change) {
    Object.assign(this.#data, change);
    try {
      this.#storage.setItem(KEY, JSON.stringify(this.#data));
    } catch {
      // The choice then only lasts until the page is closed.
    }
  }
}
