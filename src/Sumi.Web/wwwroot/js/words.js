/** Fills a copy of the `_Word` template. */
export function wordRow(template, { reading, meaning, isTranslated, furigana }) {
  const row = template.content.cloneNode(true);
  row.querySelector('.word-text').replaceChildren(...furigana.map(({ text, ruby }) => {
    if (!ruby) return text;
    const node = document.createElement('ruby');
    const above = document.createElement('rt');
    above.textContent = ruby;
    node.append(text, above);
    return node;
  }));
  const shown = row.querySelector('.word-meaning');
  shown.textContent = meaning;
  if (!isTranslated) shown.lang = 'en';
  const listen = row.querySelector('button');
  listen.dataset.speak = reading;
  listen.setAttribute('aria-label', `Dengar ${reading}`);
  return row;
}

/** Shows or hides the listen buttons of all words inside an element. */
export function showListenButtons(root, canHear) {
  for (const button of root.querySelectorAll('[data-speak]')) button.hidden = !canHear;
}

/** Reads a word aloud when its listen button is pressed. */
export function listenToWords(root, speak) {
  root.addEventListener('click', ({ target }) => {
    const button = target.closest('[data-speak]');
    if (button) speak(button.dataset.speak);
  });
}
