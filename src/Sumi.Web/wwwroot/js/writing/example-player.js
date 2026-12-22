import { exampleFrame } from './example.js';

const HOLD_MS = 900;

/** Plays reference strokes on the screen's own rhythm, then keeps the result visible for a moment. */
export class ExamplePlayer {
  #request = 0;

  /**
   * @param onFrame called with the strokes to show
   * @param onEnd called once the example has finished, not when it is stopped
   */
  play(strokes, { onFrame, onEnd }) {
    this.stop();
    let startedAt = null;
    let finishedAt = null;

    const step = (now) => {
      startedAt ??= now;
      const frame = exampleFrame(strokes, now - startedAt);
      if (frame.finished) finishedAt ??= now;
      if (finishedAt !== null && now - finishedAt > HOLD_MS) {
        onEnd();
        return;
      }
      onFrame(frame.strokes);
      this.#request = requestAnimationFrame(step);
    };
    this.#request = requestAnimationFrame(step);
  }

  stop() {
    cancelAnimationFrame(this.#request);
  }
}
