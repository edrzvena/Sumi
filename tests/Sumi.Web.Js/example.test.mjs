import { test } from 'node:test';
import assert from 'node:assert/strict';
import { exampleFrame, numberPosition, partialStroke } from '../../src/Sumi.Web/wwwroot/js/writing/example.js';

const across = [{ x: 10, y: 50 }, { x: 40, y: 50 }, { x: 90, y: 50 }];
const down = [{ x: 50, y: 10 }, { x: 50, y: 90 }];

test('a partly written stroke stops at that fraction of its length', () => {
  assert.deepEqual(partialStroke(across, 0.5), [{ x: 10, y: 50 }, { x: 40, y: 50 }, { x: 50, y: 50 }]);
  assert.deepEqual(partialStroke(across, 0), [{ x: 10, y: 50 }]);
  assert.deepEqual(partialStroke(across, 1), across);
});

test('the example writes strokes one after another in order', () => {
  const start = exampleFrame([across, down], 0);
  assert.equal(start.strokes.length, 1);
  assert.equal(start.finished, false);

  const seen = [];
  let frame;
  for (let t = 0; t < 20000; t += 50) {
    frame = exampleFrame([across, down], t);
    seen.push(frame.strokes.length);
    if (frame.strokes.length === 2) assert.deepEqual(frame.strokes[0], across);
    if (frame.finished) break;
  }
  assert.equal(frame.finished, true);
  assert.deepEqual(frame.strokes, [across, down]);
  assert.deepEqual(seen, [...seen].sort());
});

test('stroke numbers sit beside the start, off the line and inside the board', () => {
  const beside = numberPosition(across);
  assert.ok(Math.hypot(beside.x - 10, beside.y - 50) >= 5);
  assert.ok(beside.x < 10);

  const cornered = numberPosition([{ x: 1, y: 1 }, { x: 60, y: 60 }]);
  assert.ok(cornered.x >= 5 && cornered.y >= 5);
});
