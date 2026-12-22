import { test } from 'node:test';
import assert from 'node:assert/strict';
import { StudyLog } from '../../src/Sumi.Web/wwwroot/js/today/study-log.js';

function memoryStorage(initial = {}) {
  const data = { ...initial };
  return { getItem: (k) => data[k] ?? null, setItem: (k, v) => { data[k] = v; } };
}
const at = (day, hour = 12, minute = 0, second = 0) => new Date(2026, 0, day, hour, minute, second);

/** Studies for the given number of minutes with something happening every ten seconds. */
function study(log, day, minutes) {
  for (let s = 0; s <= minutes * 60; s += 10) log.touch(at(day, 12, 0, s));
}

test('counts the time between actions and caps long pauses', () => {
  const log = new StudyLog(memoryStorage());
  log.touch(at(1, 12, 0, 0));
  log.touch(at(1, 12, 0, 10));
  log.touch(at(1, 13, 0, 0));
  assert.equal(log.secondsOn(at(1)), 40);
});

test('time is kept between pages, per day', () => {
  const storage = memoryStorage();
  study(new StudyLog(storage), 1, 2);
  study(new StudyLog(storage), 2, 3);
  const log = new StudyLog(storage);
  assert.deepEqual([log.secondsOn(at(1)), log.secondsOn(at(2)), log.secondsOn(at(3))], [120, 180, 0]);
});

test('streak counts days in a row and survives until today is over', () => {
  const log = new StudyLog(memoryStorage());
  for (const day of [1, 3, 4, 5]) study(log, day, 1);
  assert.equal(log.streak(at(5)), 3);
  assert.equal(log.streak(at(6)), 3);
  assert.equal(log.streak(at(7)), 0);
});

test('a glance is not a study day', () => {
  const log = new StudyLog(memoryStorage());
  study(log, 1, 0.5);
  assert.equal(log.streak(at(1)), 0);
});

test('streak crosses months and clock changes', () => {
  const log = new StudyLog(memoryStorage({
    'sumi.study-days.v1': JSON.stringify({ '2026-02-28': 60, '2026-03-01': 60, '2026-03-29': 60, '2026-03-30': 60 }),
  }));
  assert.equal(log.streak(new Date(2026, 2, 1, 0, 30)), 2);
  assert.equal(log.streak(new Date(2026, 2, 30, 23, 30)), 2);
});

test('damaged or blocked storage never breaks the page', () => {
  for (const bad of ['{oops', 'null', '[]', '{"2026-01-01":"x"}']) {
    const log = new StudyLog(memoryStorage({ 'sumi.study-days.v1': bad }));
    study(log, 1, 1);
    assert.equal(log.streak(at(1)), 1);
  }
  const blocked = new StudyLog({ getItem() { throw new Error(); }, setItem() { throw new Error(); } });
  study(blocked, 1, 1);
  assert.equal(blocked.secondsOn(at(1)), 60);
});
