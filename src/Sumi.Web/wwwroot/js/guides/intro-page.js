import { deviceStorage } from '../lessons/device-storage.js';
import { Progress } from '../lessons/progress.js';
import { trackStudyTime } from '../today/study-log.js';
import { showReference } from '../writing/reference-glyph.js';

const storage = deviceStorage();
trackStudyTime(storage);

document.getElementById('finish').addEventListener('click', () => new Progress(storage).markGuideFinished('intro'));

const glyph = document.getElementById('stroke-example');
const { strokes } = JSON.parse(document.getElementById('stroke-data').textContent);
showReference(glyph, strokes, { numbered: true });
