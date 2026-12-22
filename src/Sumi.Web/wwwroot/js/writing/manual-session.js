/**
 * Progress of writing one whole character that is only judged when the writer asks for it.
 * Knows nothing about the page. `grade(strokes)` resolves to `{ passed, strokes, messages }`.
 */
export class ManualSession {
  visible = [];
  outcome = null; // { kind: 'complete' | 'wrong' | 'failed', messages }
  wrong = []; // indexes of strokes that were not correct

  #grade;
  #onChange;
  #ticket = null; // identifies the running request; replaced or cleared to ignore its answer

  constructor({ grade, onChange = () => {} }) {
    this.#grade = grade;
    this.#onChange = onChange;
  }

  get isComplete() {
    return this.outcome?.kind === 'complete';
  }

  get isGrading() {
    return this.#ticket !== null;
  }

  get canUndo() {
    return this.visible.length > 0;
  }

  /** False once the character has been judged; undo or restart to write again. */
  get canWrite() {
    return !this.isGrading && (this.outcome === null || this.outcome.kind === 'failed');
  }

  get canFinish() {
    return this.canUndo && this.canWrite;
  }

  submit(stroke) {
    if (!this.canWrite) return;
    this.visible = [...this.visible, stroke];
    this.outcome = null;
    this.#onChange();
  }

  undo() {
    this.#reset(this.visible.slice(0, -1));
  }

  restart() {
    this.#reset([]);
  }

  async finish() {
    if (!this.canFinish) return;
    const ticket = Symbol('grade');
    this.#ticket = ticket;
    this.#onChange();

    let result = null;
    try {
      result = await this.#grade(this.visible);
    } catch {
      // Reported below as a failed request.
    }
    if (this.#ticket !== ticket) return;

    this.#ticket = null;
    if (result === null) {
      this.outcome = { kind: 'failed', messages: [] };
    } else {
      this.outcome = { kind: result.passed ? 'complete' : 'wrong', messages: result.messages };
      this.wrong = result.strokes.flatMap((status, i) => (status === 'correct' ? [] : [i]));
    }
    this.#onChange();
  }

  #reset(strokes) {
    this.visible = strokes;
    this.outcome = null;
    this.wrong = [];
    this.#ticket = null;
    this.#onChange();
  }
}
