import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ManualSession } from '../../src/Sumi.Web/wwwroot/js/writing/manual-session.js';

const verdict = (strokes, messages = []) => ({ passed: messages.length === 0, strokes, messages });

test('strokes are not judged until the writer finishes', async () => {
  let graded = 0;
  const session = new ManualSession({ grade: async () => { graded++; return verdict(['correct', 'correct']); } });
  session.submit('s1');
  session.submit('s2');
  assert.equal(graded, 0);
  assert.deepEqual(session.visible, ['s1', 's2']);

  await session.finish();
  assert.equal(graded, 1);
  assert.equal(session.isComplete, true);
});

test('every wrong stroke and message is shown at once', async () => {
  const session = new ManualSession({
    grade: async () => verdict(['correct', 'wrongOrder', 'shapeMismatch'], ['m1', 'm2']),
  });
  ['s1', 's2', 's3'].forEach((s) => session.submit(s));
  await session.finish();
  assert.equal(session.isComplete, false);
  assert.deepEqual(session.wrong, [1, 2]);
  assert.deepEqual(session.outcome.messages, ['m1', 'm2']);
});

test('no strokes are added to a graded character until undo or restart', async () => {
  const session = new ManualSession({ grade: async () => verdict(['shapeMismatch'], ['m']) });
  session.submit('s1');
  await session.finish();
  session.submit('s2');
  assert.deepEqual(session.visible, ['s1']);

  session.undo();
  assert.equal(session.outcome, null);
  assert.deepEqual(session.wrong, []);
  session.submit('s2');
  assert.deepEqual(session.visible, ['s2']);
});

test('restarting while being graded ignores the answer', async () => {
  let release;
  const session = new ManualSession({ grade: () => new Promise((resolve) => { release = resolve; }) });
  session.submit('s1');
  const done = session.finish();
  session.restart();
  release(verdict(['correct']));
  await done;
  assert.equal(session.outcome, null);
  assert.equal(session.isGrading, false);
});

test('a failed request keeps the writing so it can be sent again', async () => {
  const session = new ManualSession({ grade: async () => { throw new Error('offline'); } });
  session.submit('s1');
  await session.finish();
  assert.deepEqual(session.visible, ['s1']);
  assert.equal(session.outcome.kind, 'failed');
  assert.equal(session.canFinish, true);
});

test('there is nothing to finish before the first stroke', () => {
  const session = new ManualSession({ grade: async () => verdict([]) });
  assert.equal(session.canFinish, false);
});
