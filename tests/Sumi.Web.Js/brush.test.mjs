import { test } from 'node:test';
import assert from 'node:assert/strict';
import { MAX_WIDTH, MIN_WIDTH, brushPath, strokeWidths } from '../../src/Sumi.Web/wwwroot/js/writing/brush.js';

const line = (step, dt, n = 40) => Array.from({ length: n }, (_, i) => ({ x: i * step, y: 0, t: i * dt }));

test('gives one width per point', () => {
  assert.equal(strokeWidths(line(1, 8)).length, 40);
  assert.deepEqual(strokeWidths([]), []);
});

test('a fast hand leaves a thinner line than a slow hand', () => {
  const slow = strokeWidths(line(0.3, 16)).at(-1);
  const fast = strokeWidths(line(4, 8)).at(-1);
  assert.ok(fast < slow, `${fast} should be thinner than ${slow}`);
});

test('width stays within the brush limits and changes gradually', () => {
  const jerky = [...line(0.1, 16, 10), ...line(30, 1, 10)].map((p, i) => ({ ...p, t: i * 8 }));
  const widths = strokeWidths(jerky);
  widths.forEach((w, i) => {
    assert.ok(w >= MIN_WIDTH && w <= MAX_WIDTH);
    if (i > 0) assert.ok(Math.abs(w - widths[i - 1]) <= (MAX_WIDTH - MIN_WIDTH) / 3);
  });
});

test('points sharing a timestamp never give an invalid width', () => {
  for (const w of strokeWidths(line(2, 0))) assert.ok(Number.isFinite(w));
});

test('the painted line has no visible steps in width, even from sparse input', () => {
  const path = brushPath(line(8, 16, 12));
  for (let i = 1; i < path.length; i++) {
    assert.ok(Math.abs(path[i].width - path[i - 1].width) < 0.15);
    assert.ok(Math.hypot(path[i].x - path[i - 1].x, path[i].y - path[i - 1].y) <= 1);
  }
});

test('the painted line runs from the first point to the last', () => {
  const points = [{ x: 10, y: 20, t: 0 }, { x: 40, y: 25, t: 50 }, { x: 60, y: 70, t: 100 }];
  const path = brushPath(points);
  assert.deepEqual([path[0].x, path[0].y], [10, 20]);
  assert.deepEqual([path.at(-1).x, path.at(-1).y], [60, 70]);
});
