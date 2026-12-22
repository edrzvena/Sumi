/**
 * Progress of writing one character with every stroke checked as soon as it is finished.
 * Knows nothing about the page. `check(previousStrokes, stroke)` resolves to
 * `{ status, message, isComplete }`.
 */
export class PracticeSession {
  accepted = [];
  rejected = null; // { stroke, status }
  outcome = null; // { kind: 'correct' | 'wrong' | 'complete' | 'failed', message, strokeNumber }

  #check;
  #onChange;
  #waiting = []; // the first one is being checked
  #ticket = null; // identifies the running check; replaced or cleared to ignore its answer

  constructor({ check, onChange = () => {} }) {
    this.#check = check;
    this.#onChange = onChange;
  }

  get isComplete() {
    return this.outcome?.kind === 'complete';
  }

  /** Accepted strokes plus the ones still waiting for a verdict. */
  get visible() {
    return [...this.accepted, ...this.#waiting];
  }

  get canUndo() {
    return this.visible.length > 0;
  }

  async submit(stroke) {
    if (this.isComplete) return;
    this.rejected = null;
    this.#waiting.push(stroke);
    this.#onChange();
    if (this.#ticket === null) await this.#checkWaiting();
  }

  undo() {
    this.rejected = null;
    this.outcome = null;
    if (this.#waiting.length > 0) {
      this.#waiting.pop();
      if (this.#waiting.length === 0) this.#ticket = null;
    } else {
      this.accepted.pop();
    }
    this.#onChange();
  }

  restart() {
    this.accepted = [];
    this.rejected = null;
    this.outcome = null;
    this.#waiting = [];
    this.#ticket = null;
    this.#onChange();
  }

  clearRejected() {
    if (this.rejected === null) return;
    this.rejected = null;
    this.#onChange();
  }

  async #checkWaiting() {
    const ticket = Symbol('check');
    this.#ticket = ticket;

    while (this.#waiting.length > 0) {
      const stroke = this.#waiting[0];
      const strokeNumber = this.accepted.length + 1;
      let result = null;
      try {
        result = await this.#check(this.accepted, stroke);
      } catch {
        // Reported below as a failed check.
      }
      if (this.#ticket !== ticket) return;

      if (result?.status === 'correct') {
        this.#waiting.shift();
        this.accepted.push(stroke);
        this.outcome = { kind: result.isComplete ? 'complete' : 'correct', message: null, strokeNumber };
        if (result.isComplete) this.#waiting = [];
      } else {
        // Anything written after a stroke that did not count has lost its place in the order.
        this.#waiting = [];
        this.rejected = result === null ? null : { stroke, status: result.status };
        this.outcome = {
          kind: result === null ? 'failed' : 'wrong',
          message: result?.message ?? null,
          strokeNumber,
        };
      }
      this.#onChange();
    }

    this.#ticket = null;
  }
}
