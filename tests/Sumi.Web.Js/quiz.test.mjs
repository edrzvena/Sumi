import { test } from 'node:test';
import assert from 'node:assert/strict';
import { Quiz } from '../../src/Sumi.Web/wwwroot/js/lessons/quiz.js';

const items = [{ text: 'わ', sound: 'wa' }, { text: 'を', sound: 'wo' }, { text: 'ん', sound: 'n' }];
const known = [...items, { text: 'あ', sound: 'a' }, { text: 'い', sound: 'i' }, { text: 'う', sound: 'u' }];
const start = () => new Quiz({ items, known });

function answerAll(quiz, pick) {
  const asked = [];
  while (!quiz.isFinished) {
    asked.push(quiz.current.text);
    quiz.answer(pick(quiz.current));
    quiz.next();
    assert.ok(asked.length < 100);
  }
  return asked;
}

test('asks every item once when all answers are right', () => {
  const quiz = start();
  assert.deepEqual(answerAll(quiz, (q) => q.sound).sort(), items.map((i) => i.text).sort());
  assert.deepEqual(quiz.missed, []);
});

test('offers four different sounds including the right one', () => {
  for (let i = 0; i < 50; i++) {
    const { choices, sound } = start().current;
    assert.equal(choices.length, 4);
    assert.equal(new Set(choices).size, 4);
    assert.ok(choices.includes(sound));
  }
});

test('a missed item comes back until it is answered right', () => {
  const quiz = start();
  let failed = false;
  const asked = answerAll(quiz, (q) => {
    if (q.text === 'を' && !failed) { failed = true; return 'a'; }
    return q.sound;
  });
  assert.equal(asked.filter((t) => t === 'を').length, 2);
  assert.deepEqual(quiz.missed, [items[1]]);
});

test('only the first answer to a question counts', () => {
  const quiz = start();
  const right = quiz.current.sound;
  assert.equal(quiz.answer('a'), false);
  quiz.answer(right);
  assert.equal(quiz.missed.length, 1);
});

test('progress counts items answered right', () => {
  const quiz = start();
  assert.equal(quiz.doneCount, 0);
  quiz.answer(quiz.current.sound);
  assert.equal(quiz.doneCount, 1);
});

test('listening asks for the letter and never offers two that sound the same', () => {
  const readings = [
    { text: 'じ', sound: 'ji' }, { text: 'ぢ', sound: 'ji' }, { text: 'か', sound: 'ka' }, { text: 'き', sound: 'ki' }, { text: 'く', sound: 'ku' },
  ];
  for (let i = 0; i < 50; i++) {
    const quiz = new Quiz({ items: [readings[0]], known: readings, ask: 'text' });
    const { choices } = quiz.current;
    assert.equal(choices.length, 4);
    assert.ok(choices.includes('じ') && !choices.includes('ぢ'));
    assert.equal(quiz.answer('か'), false);
  }
  const quiz = new Quiz({ items: [readings[0]], known: readings, ask: 'text' });
  assert.equal(quiz.answer('じ'), true);
});

test('kanji meanings and word readings are never offered as each other\'s choices', () => {
  const meanings = ['satu', 'dua', 'tiga', 'empat'].map((sound, i) => ({ text: '一二三四'[i], sound, kind: 'meaning' }));
  const words = ['いち', 'に', 'さん', 'よん'].map((sound, i) => ({ text: '一二三四'[i], sound, kind: 'word' }));
  const quiz = new Quiz({ items: [...meanings, ...words], known: [...meanings, ...words] });
  while (!quiz.isFinished) {
    const own = quiz.current.kind === 'word' ? words : meanings;
    assert.deepEqual([...quiz.current.choices].sort(), own.map(({ sound }) => sound).sort());
    quiz.answer(quiz.rightAnswer);
    quiz.next();
  }
  assert.equal(quiz.doneCount, 8);
});

test('never offers two answers that share a meaning', () => {
  const item = { text: '去年', sound: 'tahun lalu', kind: 'vocabulary' };
  const known = [
    item,
    { text: '昨年', sound: 'tahun lalu, tahun kemarin', kind: 'vocabulary' },
    ...['besok', 'kemarin', 'hari ini'].map((sound) => ({ text: sound, sound, kind: 'vocabulary' })),
  ];
  for (let i = 0; i < 30; i++) {
    assert.deepEqual([...new Quiz({ items: [item], known }).current.choices].sort(), ['besok', 'hari ini', 'kemarin', 'tahun lalu']);
  }
});

test('sentences may share words between commas', () => {
  const sentences = ['Kemarin, saya libur.', 'Kemarin, saya tidur.', 'Ayah guru.', 'Ibu dokter.']
    .map((sound, i) => ({ text: `${i}`, sound, kind: 'sentence' }));
  assert.equal(new Quiz({ items: sentences, known: [] }).current.choices.length, 4);
});
