import { test } from 'node:test';
import assert from 'node:assert/strict';
import { Progress } from '../../src/Sumi.Web/wwwroot/js/lessons/progress.js';

function memoryStorage(initial = {}) {
  const data = { ...initial };
  return { data, getItem: (k) => data[k] ?? null, setItem: (k, v) => { data[k] = v; } };
}
const lesson = { slug: 'a', letters: ['あ', 'い'] };

test('remembers written letters and passed quizzes between visits', () => {
  const storage = memoryStorage();
  const first = new Progress(storage);
  first.markWritten('あ');
  first.markQuizPassed('a');

  const later = new Progress(storage);
  assert.equal(later.isWritten('あ'), true);
  assert.equal(later.isWritten('い'), false);
  assert.equal(later.isQuizPassed('a'), true);
});

test('a lesson is finished once all letters are written and the quiz is passed', () => {
  const progress = new Progress(memoryStorage());
  progress.markQuizPassed('a');
  progress.markWritten('あ');
  assert.equal(progress.isLessonFinished(lesson), false);
  progress.markWritten('い');
  assert.equal(progress.isLessonFinished(lesson), true);
});

test('two open tabs do not erase each other', () => {
  const storage = memoryStorage();
  const one = new Progress(storage);
  const two = new Progress(storage);
  one.markWritten('あ');
  two.markWritten('い');
  assert.equal(new Progress(storage).isWritten('あ'), true);
});

test('damaged or blocked storage never breaks the page', () => {
  for (const bad of ['{oops', 'null', '[]', '{"written":3}']) {
    const progress = new Progress(memoryStorage({ 'sumi.progress.v1': bad }));
    progress.markWritten('あ');
    assert.equal(progress.isWritten('あ'), true);
  }
  const blocked = new Progress({ getItem() { throw new Error(); }, setItem() { throw new Error(); } });
  blocked.markWritten('あ');
  assert.equal(blocked.isWritten('あ'), true);
});

test('remembers guides that were read', () => {
  const storage = memoryStorage({ 'sumi.progress.v1': '{"written":["あ"],"quizzes":[]}' });
  new Progress(storage).markGuideFinished('intro');
  const later = new Progress(storage);
  assert.deepEqual([later.isGuideFinished('intro'), later.isGuideFinished('typing'), later.isWritten('あ')], [true, false, true]);
});
