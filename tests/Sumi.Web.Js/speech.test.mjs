import { test } from 'node:test';
import assert from 'node:assert/strict';
import { Speech, toKatakana } from '../../src/Sumi.Web/wwwroot/js/speech.js';

class FakeSynth extends EventTarget {
  voices = [];
  spoken = [];
  getVoices() { return this.voices; }
  cancel() {}
  speak(utterance) { this.spoken.push(utterance); }
}
const japanese = { lang: 'ja-JP' };
const speechWith = (synth) => new Speech({ synth, createUtterance: (text) => ({ text }), waitMs: 20 });

test('speaks with a Japanese voice, kana as katakana', async () => {
  const synth = new FakeSynth();
  synth.voices = [{ lang: 'id-ID' }, japanese];
  const speech = speechWith(synth);
  assert.equal(await speech.ready(), true);
  speech.speak('はし');
  assert.deepEqual(synth.spoken, [{ text: 'ハシ', voice: japanese, lang: 'ja-JP', rate: 0.8 }]);
});

test('waits for voices that load late', async () => {
  const synth = new FakeSynth();
  const ready = speechWith(synth).ready();
  synth.voices = [{ lang: 'ja_JP' }]; // Android writes it with an underscore
  synth.dispatchEvent(new Event('voiceschanged'));
  assert.equal(await ready, true);
});

test('is unavailable without a Japanese voice or without speech at all', async () => {
  const synth = new FakeSynth();
  synth.voices = [{ lang: 'en-US' }];
  assert.equal(await speechWith(synth).ready(), false);
  assert.equal(await new Speech({ synth: undefined }).ready(), false);
  speechWith(synth).speak('あ');
  assert.equal(synth.spoken.length, 0);
});

test('katakana conversion keeps everything else', () => {
  assert.equal(toKatakana('きゃア手'), 'キャア手');
});
