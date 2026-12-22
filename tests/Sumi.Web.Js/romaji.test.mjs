import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { toHiragana } from '../../src/Sumi.Web/wwwroot/js/typing/romaji.js';

const seed = new URL('../../src/Sumi.Infrastructure/Data/Seed/hiragana-lessons.json', import.meta.url);
const readings = JSON.parse(readFileSync(seed, 'utf8')).lessons.flatMap((lesson) => lesson.quiz);

test('types every syllable taught in the lessons', () => {
  const sameSound = { ぢ: 'di', づ: 'du', ん: 'nn' }; // their Latin reading types something else
  for (const { text, sound } of readings) assert.equal(toHiragana(sameSound[text] ?? sound), text);
});

test('accepts the other common spellings', () => {
  const spellings = { si: 'し', ti: 'ち', tu: 'つ', hu: 'ふ', zi: 'じ', sya: 'しゃ', tya: 'ちゃ', jya: 'じゃ', zyu: 'じゅ' };
  for (const [latin, kana] of Object.entries(spellings)) assert.equal(toHiragana(latin), kana);
});

test('types words, double consonants and n', () => {
  const words = { sushi: 'すし', onigiri: 'おにぎり', kitte: 'きって', konna: 'こんな', hon: 'ほn', honn: 'ほん', "kin'enn": 'きんえん', sanpo: 'さんぽ', matcha: 'まっちゃ' };
  for (const [latin, kana] of Object.entries(words)) assert.equal(toHiragana(latin), kana);
});

test('leaves unfinished syllables and kana alone', () => {
  assert.equal(toHiragana('ky'), 'ky');
  assert.equal(toHiragana('かk'), 'かk');
  assert.equal(toHiragana('KA'), 'か');
});

test('can close a final n when the word is finished', () => {
  assert.equal(toHiragana('hon', { isFinished: true }), 'ほん');
});
