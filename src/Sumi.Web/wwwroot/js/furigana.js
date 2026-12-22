/** Shows text parts `{ text, ruby }`, with the small hiragana above where there is any. */
export function furiganaNodes(parts) {
  return parts.map(({ text, ruby }) => {
    if (!ruby) return text;
    const node = document.createElement('ruby');
    const above = document.createElement('rt');
    above.textContent = ruby;
    node.append(text, above);
    return node;
  });
}
