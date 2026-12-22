import { schedule } from './schedule.js';

/** Hands what was just learnt to the spaced repetition. Repeating a lesson only affects missed items. */
export function startReviewing(url, deck, kind, items, missed = []) {
  const added = deck.add(items.map((item) => ({ item, kind })));
  const isNew = ({ item }) => added.some((a) => a.item === item);
  deck.makeDue(missed.map((item) => ({ item, kind })).filter((entry) => !isNew(entry)));
  if (added.length === 0) return;

  const results = added.map(({ item }) => ({
    item, kind, memory: null, passed: true, hadMistake: missed.includes(item), seconds: null,
  }));
  schedule(url, deck, results).catch(() => {
    // Without a schedule the items simply stay due.
  });
}
