// Shows how a character is written: the reference strokes, point by point, with stroke numbers.
// Everything is in units of the 109 × 109 reference box.

const SPEED = 0.06; // units per millisecond: calm enough to follow with the eye
const PAUSE = 350; // rest between strokes
const NUMBER_DISTANCE = 7;
const NUMBER_MARGIN = 5;
const BOX = 109;

export function strokeLength(points) {
  let total = 0;
  for (let i = 1; i < points.length; i++) total += distance(points[i - 1], points[i]);
  return total;
}

/** The first part of a stroke, up to `fraction` of its length. */
export function partialStroke(points, fraction) {
  if (fraction >= 1) return points;

  let left = strokeLength(points) * Math.max(fraction, 0);
  const part = [points[0]];
  for (let i = 1; i < points.length && left > 0; i++) {
    const [from, to] = [points[i - 1], points[i]];
    const step = distance(from, to);
    if (step <= left) {
      part.push(to);
    } else {
      const t = left / step;
      part.push({ x: from.x + (to.x - from.x) * t, y: from.y + (to.y - from.y) * t });
    }
    left -= step;
  }
  return part;
}

/** What the example looks like `elapsed` milliseconds after it started. */
export function exampleFrame(strokes, elapsed) {
  const shown = [];
  let time = elapsed;
  for (const stroke of strokes) {
    const duration = strokeLength(stroke) / SPEED;
    shown.push(partialStroke(stroke, time / duration));
    if (time < duration + PAUSE) {
      const isLast = shown.length === strokes.length;
      return { strokes: shown, finished: isLast && time >= duration };
    }
    time -= duration + PAUSE;
  }
  return { strokes: shown, finished: true };
}

/** Where to put a stroke's number: just before its start, opposite to the writing direction. */
export function numberPosition(points) {
  const start = points[0];
  const ahead = points.find((p) => distance(start, p) > 3) ?? points.at(-1);
  const length = distance(start, ahead) || 1;
  const place = (from, to) => clamp(from - ((to - from) / length) * NUMBER_DISTANCE);
  return { x: place(start.x, ahead.x), y: place(start.y, ahead.y) };
}

function clamp(value) {
  return Math.min(Math.max(value, NUMBER_MARGIN), BOX - NUMBER_MARGIN);
}

function distance(a, b) {
  return Math.hypot(b.x - a.x, b.y - a.y);
}
