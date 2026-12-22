import { drawStroke } from './brush.js';
import { numberPosition, strokeLength } from './example.js';

const BOX = 109; // reference box used by the grader
const MIN_STROKE_LENGTH = 2; // shorter than this is an accidental tap

const DEVICES = { mouse: 'mouse', pen: 'stylus', touch: 'touch' };

/** Captures strokes from finger, stylus or mouse and paints them with a brush. */
export class WritingBoard {
  #canvas;
  #context;
  #onStart;
  #onStroke;
  #current = null; // { pointerId, device, rect, points }
  #scene = { strokes: [] };
  #frame = 0;
  #colors;

  /** Set to false to ignore new strokes. */
  enabled = true;

  constructor(canvas, { onStart = () => {}, onStroke }) {
    this.#canvas = canvas;
    this.#context = canvas.getContext('2d');
    this.#onStart = onStart;
    this.#onStroke = onStroke;

    const style = getComputedStyle(canvas);
    this.#colors = {
      ink: style.getPropertyValue('--color-ink-stroke').trim(),
      wrong: style.getPropertyValue('--color-seal-red').trim(),
      ghost: style.getPropertyValue('--color-board-ghost').trim(),
      hint: style.getPropertyValue('--color-text-secondary').trim(),
      onInk: style.getPropertyValue('--color-on-dark').trim(),
      font: style.getPropertyValue('--font-ui').trim(),
    };

    canvas.addEventListener('pointerdown', (e) => this.#start(e));
    canvas.addEventListener('pointermove', (e) => this.#move(e));
    canvas.addEventListener('pointerup', (e) => this.#finish(e));
    canvas.addEventListener('pointercancel', (e) => this.#cancel(e));
    canvas.addEventListener('contextmenu', (e) => e.preventDefault());

    new ResizeObserver(() => this.#resize()).observe(canvas);
  }

  /**
   * Everything is optional except `strokes`.
   * - `ghost`: reference strokes to trace, as lists of points
   * - `strokes`: written strokes, `{ points, isWrong }`
   * - `rejected`: `{ stroke, status }`
   * - `hint`: `{ points, number }`, the reference stroke to write next
   * - `example`: `{ strokes, firstNumber }`, reference strokes being demonstrated
   */
  show(scene) {
    this.#scene = scene;
    this.#requestPaint();
  }

  /** Forgets the stroke being written right now, if any. */
  abandonStroke() {
    this.#current = null;
    this.#requestPaint();
  }

  #start(event) {
    // One stroke at a time: a palm or second finger must not disturb it.
    if (!this.enabled || this.#current || event.button !== 0) return;
    event.preventDefault();
    this.#canvas.setPointerCapture(event.pointerId);
    this.#current = {
      pointerId: event.pointerId,
      device: DEVICES[event.pointerType] ?? 'touch',
      rect: this.#canvas.getBoundingClientRect(),
      points: [],
    };
    this.#onStart(this.#current.device);
    this.#add([event]);
  }

  #move(event) {
    if (event.pointerId !== this.#current?.pointerId) return;
    // Browsers merge fast movement into one event; the coalesced list has every point.
    const merged = event.getCoalescedEvents?.() ?? [];
    this.#add(merged.length > 0 ? merged : [event]);
  }

  #finish(event) {
    if (event.pointerId !== this.#current?.pointerId) return;
    this.#add([event]);
    const { points, device } = this.#current;
    this.#current = null;
    this.#requestPaint();
    if (strokeLength(points) >= MIN_STROKE_LENGTH) this.#onStroke({ points, device });
  }

  #cancel(event) {
    if (event.pointerId === this.#current?.pointerId) this.abandonStroke();
  }

  #add(events) {
    const { rect, points } = this.#current;
    for (const event of events) {
      const point = {
        x: ((event.clientX - rect.left) / rect.width) * BOX,
        y: ((event.clientY - rect.top) / rect.height) * BOX,
        t: event.timeStamp,
      };
      const last = points.at(-1);
      if (last?.x !== point.x || last?.y !== point.y) points.push(point);
    }
    this.#requestPaint();
  }

  #resize() {
    const ratio = window.devicePixelRatio || 1;
    this.#canvas.width = Math.round(this.#canvas.clientWidth * ratio);
    this.#canvas.height = Math.round(this.#canvas.clientHeight * ratio);
    this.#paint();
  }

  #requestPaint() {
    this.#frame ||= requestAnimationFrame(() => this.#paint());
  }

  #paint() {
    cancelAnimationFrame(this.#frame);
    this.#frame = 0;
    const context = this.#context;
    context.setTransform(1, 0, 0, 1, 0, 0);
    context.clearRect(0, 0, this.#canvas.width, this.#canvas.height);
    context.scale(this.#canvas.width / BOX, this.#canvas.height / BOX);

    const { ghost, strokes, rejected, hint, example } = this.#scene;
    for (const points of ghost ?? []) this.#line(points, this.#colors.ghost, 7);
    for (const { points, isWrong } of strokes) {
      drawStroke(context, points, isWrong ? this.#colors.wrong : this.#colors.ink);
    }
    if (rejected) this.#paintRejected(rejected);
    if (hint && !this.#current) this.#paintHint(hint);
    if (example) this.#paintExample(example);
    if (this.#current) drawStroke(context, this.#current.points, this.#colors.ink);
  }

  #paintHint({ points, number }) {
    const context = this.#context;
    context.setLineDash([2.4, 2]);
    this.#line(points, this.#colors.hint, 1.1);
    context.setLineDash([]);
    this.#arrowHead(points, this.#colors.hint, 1.3, 6);
    this.#dot(points[0], 2.2, this.#colors.ink);

    const badge = numberPosition(points);
    this.#dot(badge, 3.9, this.#colors.ink);
    this.#number(number, badge, this.#colors.onInk);
  }

  #paintExample({ strokes, firstNumber }) {
    for (const points of strokes) this.#line(points, this.#colors.ink, 4.2);
    strokes.forEach((points, i) => this.#number(firstNumber + i, numberPosition(points), this.#colors.wrong));
  }

  #paintRejected({ stroke, status }) {
    drawStroke(this.#context, stroke.points, this.#colors.wrong);
    if (status === 'reversedDirection') {
      // Show which way the hand went: a dot where it started, an arrow where it ended.
      this.#dot(stroke.points[0], 3.6, this.#colors.wrong);
      this.#arrowHead(stroke.points, this.#colors.wrong, 1.8, 9, 4);
    }
  }

  #line(points, color, width) {
    const context = this.#context;
    context.strokeStyle = color;
    context.lineWidth = width;
    context.lineCap = 'round';
    context.lineJoin = 'round';
    context.beginPath();
    context.moveTo(points[0].x, points[0].y);
    // Curving through the midpoints hides the corners between reference points.
    points.slice(1, -1).forEach((point, i) => {
      const following = points[i + 2];
      context.quadraticCurveTo(point.x, point.y, (point.x + following.x) / 2, (point.y + following.y) / 2);
    });
    context.lineTo(points.at(-1).x, points.at(-1).y);
    context.stroke();
  }

  #dot({ x, y }, radius, color) {
    this.#context.fillStyle = color;
    this.#context.beginPath();
    this.#context.arc(x, y, radius, 0, Math.PI * 2);
    this.#context.fill();
  }

  #number(value, { x, y }, color) {
    const context = this.#context;
    context.fillStyle = color;
    context.font = `700 5.2px ${this.#colors.font}`;
    context.textAlign = 'center';
    context.textBaseline = 'middle';
    context.fillText(String(value), x, y + 0.3);
  }

  /** @param overshoot how far past the last point the tip sits */
  #arrowHead(points, color, width, size, overshoot = 0) {
    const end = points.at(-1);
    const before = points.findLast((p) => Math.hypot(end.x - p.x, end.y - p.y) > 4) ?? points[0];
    const angle = Math.atan2(end.y - before.y, end.x - before.x);
    const tip = { x: end.x + Math.cos(angle) * overshoot, y: end.y + Math.sin(angle) * overshoot };
    const wing = (side) => ({
      x: tip.x + Math.cos(angle + Math.PI + side * 0.6) * size,
      y: tip.y + Math.sin(angle + Math.PI + side * 0.6) * size,
    });
    this.#line([wing(-1), tip], color, width);
    this.#line([wing(1), tip], color, width);
  }
}
