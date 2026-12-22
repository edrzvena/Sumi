const VOWELS = ['a', 'i', 'u', 'e', 'o'];

/** Latin spellings that Japanese keyboards accept, mapped to hiragana. */
const SYLLABLES = buildSyllables();
const LONGEST = Math.max(...[...SYLLABLES.keys()].map((key) => key.length));

/**
 * Converts Latin letters the way a Japanese keyboard does. What cannot be converted yet stays as typed.
 * A single n at the end stays too, because it may still become na or ni, unless `isFinished`.
 */
export function toHiragana(typed, { isFinished = false } = {}) {
  const latin = typed.toLowerCase();
  let kana = '';
  let i = 0;
  while (i < latin.length) {
    const rest = latin.slice(i);
    const length = longestMatch(rest);
    if (length > 0) {
      kana += SYLLABLES.get(rest.slice(0, length));
      i += length;
    } else if (/^nn(?![aiueoy])/.test(rest) || rest.startsWith("n'")) {
      kana += 'ん';
      i += 2;
    } else if (/^n[^aiueoy']/.test(rest) || (isFinished && rest === 'n')) {
      kana += 'ん';
      i += 1;
    } else if (/^([bcdfghjkmprstwyz])\1/.test(rest) || rest.startsWith('tch')) {
      kana += 'っ';
      i += 1;
    } else {
      kana += rest[0];
      i += 1;
    }
  }
  return kana;
}

function longestMatch(rest) {
  for (let length = Math.min(LONGEST, rest.length); length > 0; length--) {
    if (SYLLABLES.has(rest.slice(0, length))) return length;
  }
  return 0;
}

function buildSyllables() {
  const syllables = new Map();
  const row = (consonant, kana) => [...kana].forEach((k, i) => {
    if (k !== '-') syllables.set(consonant + VOWELS[i], k);
  });
  row('', 'あいうえお');
  row('k', 'かきくけこ');
  row('s', 'さしすせそ');
  row('t', 'たちつてと');
  row('n', 'なにぬねの');
  row('h', 'はひふへほ');
  row('m', 'まみむめも');
  row('y', 'や-ゆ-よ');
  row('r', 'らりるれろ');
  row('w', 'わ---を');
  row('g', 'がぎぐげご');
  row('z', 'ざじずぜぞ');
  row('d', 'だぢづでど');
  row('b', 'ばびぶべぼ');
  row('p', 'ぱぴぷぺぽ');
  for (const [latin, kana] of [['shi', 'し'], ['chi', 'ち'], ['tsu', 'つ'], ['fu', 'ふ'], ['ji', 'じ']]) syllables.set(latin, kana);

  const combine = (prefix, kana) => [['a', 'ゃ'], ['u', 'ゅ'], ['o', 'ょ']]
    .forEach(([vowel, small]) => syllables.set(prefix + vowel, kana + small));
  for (const c of ['k', 'n', 'h', 'm', 'r', 'g', 'b', 'p']) combine(`${c}y`, syllables.get(`${c}i`));
  for (const prefix of ['sh', 'sy']) combine(prefix, 'し');
  for (const prefix of ['ch', 'ty']) combine(prefix, 'ち');
  for (const prefix of ['j', 'jy', 'zy']) combine(prefix, 'じ');

  for (const prefix of ['x', 'l']) {
    combine(`${prefix}y`, '');
    syllables.set(`${prefix}tu`, 'っ');
    syllables.set(`${prefix}tsu`, 'っ');
  }
  return syllables;
}
