// Brush width follows hand speed: slow is thick, fast is thin.
// Sizes are in units of the 109 × 109 reference box, speed in units per millisecond.

export const MIN_WIDTH = 2.6;
export const MAX_WIDTH = 5.6;

const FULL_SPEED = 0.45;
const RESPONSE = 0.25; // how quickly the brush reacts to a change in speed
const MAX_STEP = 1; // longest straight piece when painting

/** @param {{x: number, y: number, t: number}[]} points */
export function strokeWidths(points) {
  const widths = [];
  let width = MAX_WIDTH * 0.85;
  points.forEach((point, i) => {
    if (i > 0) {
      const previous = points[i - 1];
      const elapsed = Math.max(point.t - previous.t, 1);
      const speed = Math.hypot(point.x - previous.x, point.y - previous.y) / elapsed;
      const target = MAX_WIDTH - (MAX_WIDTH - MIN_WIDTH) * Math.min(speed / FULL_SPEED, 1);
      width += (target - width) * RESPONSE;
    }
    widths.push(width);
  });
  return widths;
}

/**
 * Closely spaced points along the stroke with the brush width at each one.
 * Curves run between the midpoints of neighbouring points, so corners from sparse input are smoothed.
 */
export function brushPath(points) {
  if (points.length === 0) return [];

  const widths = strokeWidths(points);
  const known = points.map(({ x, y }, i) => ({ x, y, width: widths[i] }));
  const path = [known[0]];

  let from = known[0];
  known.forEach((control, i) => {
    const to = i < known.length - 1 ? mix(control, known[i + 1], 0.5) : control;
    const span = Math.hypot(control.x - from.x, control.y - from.y) + Math.hypot(to.x - control.x, to.y - control.y);
    // A quadratic curve moves at most twice its average speed, hence the factor of two.
    const steps = Math.max(1, Math.ceil((span * 2) / MAX_STEP));
    for (let step = 1; step <= steps; step++) {
      const t = step / steps;
      path.push(mix(mix(from, control, t), mix(control, to, t), t));
    }
    from = to;
  });
  return path;
}

/** Draws one stroke on a context whose unit is the 109 × 109 reference box. */
export function drawStroke(context, points, color) {
  const path = brushPath(points);
  context.strokeStyle = color;
  context.lineCap = 'round';
  for (let i = 1; i < path.length; i++) {
    context.lineWidth = path[i].width;
    context.beginPath();
    context.moveTo(path[i - 1].x, path[i - 1].y);
    context.lineTo(path[i].x, path[i].y);
    context.stroke();
  }
}

function mix(a, b, t) {
  return {
    x: a.x + (b.x - a.x) * t,
    y: a.y + (b.y - a.y) * t,
    width: a.width + (b.width - a.width) * t,
  };
}
