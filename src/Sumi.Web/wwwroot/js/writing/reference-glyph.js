import { numberPosition } from './example.js';

const SVG = 'http://www.w3.org/2000/svg';
const DENSE_STROKE_COUNT = 9; // from here on numbers of the usual size run into each other

/** Fills an SVG with a 109 × 109 view box with the handwritten form, optionally with stroke numbers. */
export function showReference(svg, strokes, { numbered = false } = {}) {
  const lines = strokes.map((points) => {
    const line = document.createElementNS(SVG, 'polyline');
    line.setAttribute('points', points.map(({ x, y }) => `${x},${y}`).join(' '));
    return line;
  });
  const numbers = !numbered ? [] : strokes.map((points, i) => {
    const text = document.createElementNS(SVG, 'text');
    const { x, y } = numberPosition(points);
    text.setAttribute('x', x);
    text.setAttribute('y', y);
    text.textContent = i + 1;
    return text;
  });
  svg.classList.toggle('is-dense', strokes.length >= DENSE_STROKE_COUNT);
  svg.replaceChildren(...lines, ...numbers);
}
