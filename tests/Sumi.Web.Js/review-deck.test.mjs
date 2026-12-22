import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ReviewDeck } from '../../src/Sumi.Web/wwwroot/js/reviews/review-deck.js';

function memoryStorage(initial = {}) {
  const data = { ...initial };
  return { getItem: (k) => data[k] ?? null, setItem: (k, v) => { data[k] = v; } };
}
const memory = { stability: 2, difficulty: 5, reviewedAt: '2026-01-01T00:00:00Z' };
const at = (day, hour = 12) => new Date(2026, 0, day, hour);
const scheduled = (item, day, hour) => ({ item, kind: 'write', memory, dueAt: at(day, hour).toISOString() });
const items = (entries) => entries.map(({ item }) => item);

test('a new item is due at once and is kept between visits', () => {
  const storage = memoryStorage();
  new ReviewDeck(storage).add([{ item: 'あ', kind: 'write' }], at(1));

  const [entry] = new ReviewDeck(storage).due(at(1));
  assert.deepEqual([entry.item, entry.kind, entry.memory, entry.source], ['あ', 'write', null, 'curriculum']);
});

test('adding an item again keeps its schedule', () => {
  const deck = new ReviewDeck(memoryStorage());
  deck.apply([scheduled('あ', 9)]);
  assert.deepEqual(deck.add([{ item: 'あ', kind: 'write' }], at(1)), []);
  assert.equal(deck.due(at(1)).length, 0);
});

test('an item is due from the start of its day, most overdue first', () => {
  const deck = new ReviewDeck(memoryStorage());
  deck.apply([scheduled('い', 5, 23), scheduled('あ', 3), scheduled('う', 6)]);
  assert.deepEqual(items(deck.due(at(5, 1))), ['あ', 'い']);
  assert.deepEqual(items(deck.upcoming(at(5, 1))), ['う']);
});

test('writing and reading the same letter are separate items', () => {
  const deck = new ReviewDeck(memoryStorage());
  deck.add([{ item: 'あ', kind: 'write' }, { item: 'あ', kind: 'read' }], at(1));
  assert.equal(deck.due(at(1)).length, 2);
});

test('a missed item becomes due today without losing its memory', () => {
  const deck = new ReviewDeck(memoryStorage());
  deck.apply([scheduled('あ', 9)]);
  deck.makeDue([{ item: 'あ', kind: 'write' }], at(2));
  assert.deepEqual(deck.due(at(2))[0].memory, memory);
});

test('two open tabs do not erase each other', () => {
  const storage = memoryStorage();
  const one = new ReviewDeck(storage);
  const two = new ReviewDeck(storage);
  one.add([{ item: 'あ', kind: 'write' }], at(1));
  two.add([{ item: 'い', kind: 'write' }], at(1));
  assert.equal(new ReviewDeck(storage).due(at(1)).length, 2);
});

test('damaged or blocked storage never breaks the page', () => {
  for (const bad of ['{oops', 'null', '[]', '{"items":3}', '{"items":[null,{"item":1}]}']) {
    const deck = new ReviewDeck(memoryStorage({ 'sumi.reviews.v1': bad }));
    deck.add([{ item: 'あ', kind: 'write' }], at(1));
    assert.equal(deck.due(at(1)).length, 1);
  }
  const blocked = new ReviewDeck({ getItem() { throw new Error(); }, setItem() { throw new Error(); } });
  blocked.add([{ item: 'あ', kind: 'write' }], at(1));
  assert.equal(blocked.due(at(1)).length, 1);
});

test('items that need sound are left out in silence but stay due', () => {
  const deck = new ReviewDeck(memoryStorage());
  deck.add([{ item: 'あ', kind: 'read' }, { item: 'あ', kind: 'listen' }], at(1));
  assert.deepEqual(deck.due(at(1), { canHear: false }).map(({ kind }) => kind), ['read']);
  assert.equal(deck.due(at(1)).length, 2);
});

test('personal items keep their source and can be taken out again', () => {
  const storage = memoryStorage();
  const deck = new ReviewDeck(storage);
  deck.add([{ item: '森', kind: 'write' }], at(1), 'personal');
  assert.equal(new ReviewDeck(storage).sourceOf('森'), 'personal');
  deck.remove([{ item: '森', kind: 'write' }]);
  assert.equal(new ReviewDeck(storage).sourceOf('森'), null);
});
