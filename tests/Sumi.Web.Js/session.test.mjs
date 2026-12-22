import { test } from 'node:test';
import assert from 'node:assert/strict';
import { PracticeSession } from '../../src/Sumi.Web/wwwroot/js/writing/session.js';

const ok = (isComplete = false) => ({ status: 'correct', message: null, isComplete });
const wrong = (message = 'salah') => ({ status: 'shapeMismatch', message, isComplete: false });

/** Grader whose answers are released by hand, so tests control the timing. */
function manualGrader() {
  const calls = [];
  const check = (previous, stroke) => new Promise((resolve, reject) => {
    calls.push({ previous: [...previous], stroke, resolve, reject });
  });
  return { calls, check };
}

const settle = () => new Promise((resolve) => setImmediate(resolve));

test('keeps a correct stroke and moves on to the next', async () => {
  const session = new PracticeSession({ check: async () => ok() });
  await session.submit('s1');
  assert.deepEqual(session.accepted, ['s1']);
  assert.equal(session.outcome.kind, 'correct');
});

test('takes a wrong stroke off the accepted ones but keeps it visible as rejected', async () => {
  const session = new PracticeSession({ check: async () => wrong('Goresan ke-1 terlalu pendek.') });
  await session.submit('s1');
  assert.deepEqual(session.accepted, []);
  assert.equal(session.rejected.stroke, 's1');
  assert.equal(session.outcome.message, 'Goresan ke-1 terlalu pendek.');

  session.clearRejected();
  assert.equal(session.rejected, null);
  assert.equal(session.outcome.message, 'Goresan ke-1 terlalu pendek.');
});

test('strokes written while an earlier one is being checked are checked in order', async () => {
  const { calls, check } = manualGrader();
  const session = new PracticeSession({ check });
  session.submit('s1');
  session.submit('s2');
  assert.equal(calls.length, 1);
  assert.deepEqual(session.visible, ['s1', 's2']);

  calls[0].resolve(ok());
  await settle();
  assert.deepEqual(calls[1].previous, ['s1']);
  assert.equal(calls[1].stroke, 's2');
  calls[1].resolve(ok());
  await settle();
  assert.deepEqual(session.accepted, ['s1', 's2']);
});

test('strokes written after a wrong one are dropped', async () => {
  const { calls, check } = manualGrader();
  const session = new PracticeSession({ check });
  session.submit('s1');
  session.submit('s2');
  calls[0].resolve(wrong());
  await settle();
  assert.equal(calls.length, 1);
  assert.deepEqual(session.visible, []);
});

test('undo removes the newest stroke, even one still being checked', async () => {
  const { calls, check } = manualGrader();
  const session = new PracticeSession({ check });
  session.submit('s1');
  calls[0].resolve(ok());
  await settle();
  session.submit('s2');
  session.undo();
  calls[1].resolve(ok());
  await settle();
  assert.deepEqual(session.accepted, ['s1']);

  session.undo();
  assert.deepEqual(session.accepted, []);
  assert.equal(session.canUndo, false);
});

test('undoing a waiting stroke leaves the one being checked alone', async () => {
  const { calls, check } = manualGrader();
  const session = new PracticeSession({ check });
  session.submit('s1');
  session.submit('s2');
  session.undo();
  calls[0].resolve(ok());
  await settle();
  assert.deepEqual(session.accepted, ['s1']);
  assert.equal(calls.length, 1);
});

test('restart ignores answers for strokes from before it', async () => {
  const { calls, check } = manualGrader();
  const session = new PracticeSession({ check });
  session.submit('s1');
  session.restart();
  session.submit('n1');
  calls[0].resolve(wrong());
  await settle();
  assert.equal(session.rejected, null);
  calls[1].resolve(ok());
  await settle();
  assert.deepEqual(session.accepted, ['n1']);
});

test('a finished character takes no more strokes until undo or restart', async () => {
  const session = new PracticeSession({ check: async () => ok(true) });
  await session.submit('s1');
  assert.equal(session.isComplete, true);
  await session.submit('s2');
  assert.deepEqual(session.accepted, ['s1']);
  session.restart();
  assert.equal(session.isComplete, false);
});

test('a failed request removes the stroke and says so instead of judging it', async () => {
  const session = new PracticeSession({ check: async () => { throw new Error('offline'); } });
  await session.submit('s1');
  assert.deepEqual(session.visible, []);
  assert.equal(session.rejected, null);
  assert.equal(session.outcome.kind, 'failed');
});
