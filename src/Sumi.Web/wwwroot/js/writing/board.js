import { drawStroke } from './brush.js';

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
  #scene = { strokes: [], rejected: null };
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
    };

    canvas.addEventListener('pointerdown', (e) => this.#start(e));
    canvas.addEventListener('pointermove', (e) => this.#move(e));
    canvas.addEventListener('pointerup', (e) => this.#finish(e));
    canvas.addEventListener('pointercancel', (e) => this.#cancel(e));
    canvas.addEventListener('contextmenu', (e) => e.preventDefault());

    new ResizeObserver(() => this.#resize()).observe(canvas);
  }

  /** @param scene `{ strokes, rejected }`, where each stroke has `points` and rejected is `{ stroke, status }`. */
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
    if (length(points) >= MIN_STROKE_LENGTH) this.#onStroke({ points, device });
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

    for (const stroke of this.#scene.strokes) drawStroke(context, stroke.points, this.#colors.ink);
    if (this.#scene.rejected) this.#paintRejected(this.#scene.rejected);
    if (this.#current) drawStroke(context, this.#current.points, this.#colors.ink);
  }

  #paintRejected({ stroke, status }) {
    drawStroke(this.#context, stroke.points, this.#colors.wrong);
    if (status === 'reversedDirection') this.#paintDirection(stroke.points);
  }

  /** Marks where the stroke started (dot) and ended (arrow head). */
  #paintDirection(points) {
    const context = this.#context;
    const start = points[0];
    const end = points.at(-1);
    const before = points.findLast((p) => Math.hypot(end.x - p.x, end.y - p.y) > 4) ?? start;
    const angle = Math.atan2(end.y - before.y, end.x - before.x);

    context.fillStyle = this.#colors.wrong;
    context.beginPath();
    context.arc(start.x, start.y, 3.6, 0, Math.PI * 2);
    context.fill();

    context.lineWidth = 1.8;
    context.beginPath();
    const tip = { x: end.x + Math.cos(angle) * 4, y: end.y + Math.sin(angle) * 4 };
    for (const side of [-1, 1]) {
      const wing = angle + Math.PI + side * 0.6;
      context.moveTo(tip.x, tip.y);
      context.lineTo(tip.x + Math.cos(wing) * 9, tip.y + Math.sin(wing) * 9);
    }
    context.stroke();
  }
}

function length(points) {
  let total = 0;
  for (let i = 1; i < points.length; i++) {
    total += Math.hypot(points[i].x - points[i - 1].x, points[i].y - points[i - 1].y);
  }
  return total;
}
