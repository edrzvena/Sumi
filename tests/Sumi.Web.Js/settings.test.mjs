import { test } from 'node:test';
import assert from 'node:assert/strict';
import { Settings } from '../../src/Sumi.Web/wwwroot/js/today/settings.js';

function memoryStorage(initial = {}) {
  const data = { ...initial };
  return { getItem: (k) => data[k] ?? null, setItem: (k, v) => { data[k] = v; } };
}

test('starts without a target and with sound', () => {
  const settings = new Settings(memoryStorage());
  assert.deepEqual([settings.dailyTargetMinutes, settings.isSilent], [null, false]);
});

test('remembers choices between visits', () => {
  const storage = memoryStorage();
  const settings = new Settings(storage);
  settings.dailyTargetMinutes = 10;
  settings.isSilent = true;
  const later = new Settings(storage);
  assert.deepEqual([later.dailyTargetMinutes, later.isSilent], [10, true]);
});

test('ignores damaged values and blocked storage', () => {
  for (const bad of ['{oops', 'null', '{"dailyTargetMinutes":7,"isSilent":"yes"}']) {
    const settings = new Settings(memoryStorage({ 'sumi.settings.v1': bad }));
    assert.deepEqual([settings.dailyTargetMinutes, settings.isSilent], [null, false]);
  }
  const blocked = new Settings({ getItem() { throw new Error(); }, setItem() { throw new Error(); } });
  blocked.isSilent = true;
  assert.equal(blocked.isSilent, true);
});
