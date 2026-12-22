const KATAKANA_OFFSET = 'ア'.charCodeAt(0) - 'あ'.charCodeAt(0);

/** Reads Japanese aloud with the browser's own voices, when it has a Japanese one. */
export class Speech {
  #synth;
  #createUtterance;
  #waitMs;
  #voice = null;

  constructor({
    synth = globalThis.speechSynthesis,
    createUtterance = (text) => new SpeechSynthesisUtterance(text),
    waitMs = 1000,
  } = {}) {
    this.#synth = synth;
    this.#createUtterance = createUtterance;
    this.#waitMs = waitMs;
    this.#findVoice();
  }

  /** Resolves to whether there is a Japanese voice. Some browsers only list their voices after a while. */
  ready() {
    if (this.#voice || !this.#synth) return Promise.resolve(this.#voice !== null);
    return new Promise((resolve) => {
      const finish = () => {
        this.#findVoice();
        if (this.#voice || timer === null) {
          clearTimeout(timer);
          this.#synth.removeEventListener('voiceschanged', finish);
          resolve(this.#voice !== null);
        }
      };
      let timer = setTimeout(() => {
        timer = null;
        finish();
      }, this.#waitMs);
      this.#synth.addEventListener('voiceschanged', finish);
    });
  }

  /** Reads letters or a word. Does nothing without a Japanese voice. */
  speak(text) {
    this.#say(endsWithParticle(text) ? text : toKatakana(text));
  }

  /** Reads a sentence, where は and へ are particles. */
  speakSentence(text) {
    this.#say(text.replaceAll(' ', ''));
  }

  #say(text) {
    if (!this.#voice) return;
    this.#synth.cancel();
    this.#synth.speak(Object.assign(this.#createUtterance(text), {
      voice: this.#voice,
      lang: 'ja-JP',
      rate: 0.8,
    }));
  }

  #findVoice() {
    this.#voice ??= this.#synth?.getVoices().find(({ lang }) => /^ja\b|^ja_/i.test(lang)) ?? null;
  }
}

/** Voices read は and へ as particles (wa, e); in katakana they keep their own sound. */
export function toKatakana(text) {
  return text.replace(/[ぁ-ゖ]/g, (c) => String.fromCharCode(c.charCodeAt(0) + KATAKANA_OFFSET));
}

/** Set phrases such as こんにちは and では still end in the particle は. */
function endsWithParticle(text) {
  return /[^は]は$/.test(text);
}

/** Small ya, yu, yo and tsu have no sound on their own. */
export function hasOwnSound(text) {
  return !/^[ゃゅょっャュョッ]$/.test(text);
}
