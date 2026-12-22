import { deviceStorage } from '../lessons/device-storage.js';
import { ReviewDeck } from '../reviews/review-deck.js';
import { Speech } from '../speech.js';
import { Settings } from '../today/settings.js';
import { listenToWords, showListenButtons } from '../words.js';
import { ExamplePlayer } from '../writing/example-player.js';
import { showReference } from '../writing/reference-glyph.js';

const byId = (id) => document.getElementById(id);
const root = byId('kanji');
const { character } = root.dataset;
const strokes = JSON.parse(byId('strokes').textContent);
const storage = deviceStorage();
const deck = new ReviewDeck(storage);

// Stroke order

if (strokes.length > 0) {
  const player = new ExamplePlayer();
  const showAll = () => showReference(byId('glyph'), strokes, { numbered: true });
  showAll();
  byId('play').addEventListener('click', () => {
    player.stop();
    player.play(strokes, { onFrame: (shown) => showReference(byId('glyph'), shown), onEnd: showAll });
  });
}

// Personal reviews

const reviews = ['read', ...(strokes.length > 0 ? ['write'] : [])].map((kind) => ({ item: character, kind }));

function renderAdd() {
  const source = deck.sourceOf(character);
  byId('add').textContent = source === 'personal' ? 'Keluarkan dari latihanku' : 'Tambah ke latihanku';
  byId('add').hidden = source === 'curriculum';
  byId('add-note').textContent = {
    personal: 'Kanji ini ikut di ulanganmu.',
    curriculum: 'Kanji ini sudah ikut di ulanganmu dari pelajaran.',
  }[source] ?? '';
}

byId('add')?.addEventListener('click', () => {
  if (deck.sourceOf(character) === 'personal') deck.remove(reviews);
  else deck.add(reviews, new Date(), 'personal');
  renderAdd();
});
// Also runs when the browser restores this page with the back button.
if (byId('add')) window.addEventListener('pageshow', renderAdd);

// Listening

if (!new Settings(storage).isSilent) {
  const speech = new Speech();
  listenToWords(root, (text) => speech.speak(text));
  speech.ready().then((canHear) => showListenButtons(root, canHear));
}
