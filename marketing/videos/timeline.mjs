// Reads the takes (artifacts/takes) and the narration into src/timeline.json: what is heard when. node timeline.mjs
import { execFileSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
const root = new URL('../../', import.meta.url).pathname, takes = join(root, 'artifacts/takes');
const length = file => Number(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file]));
const said = Object.fromEntries(readdirSync(join(root, 'marketing/film/scenes')).filter(f => f.endsWith('.lines'))
  .flatMap(f => readFileSync(join(root, 'marketing/film/scenes', f), 'utf8').trim().split('\n').map(l => l.split('|'))));
// What the assistant wrote on screen while it said this, in order.
const see = 'This is what I see: names and places, no picture. A screen reader gets the same.', back = 'Back to the normal screen.';
// Takes made since the app writes its own captions have a file; these two are older.
const answers = { 'chefs-before': [see], 'chefs-after': [see, back] };
for (const take of readdirSync(takes)) if (existsSync(join(takes, take, 'captions')) && existsSync(join(takes, take, 'film.mp4'))) answers[take] = readFileSync(join(takes, take, 'captions'), 'utf8').trim().split('\n');
const out = { takes: {}, narration: {} };
for (const take of Object.keys(answers)) {
  const dir = join(takes, take), film = length(join(dir, 'film.mp4')), zero = Number(readFileSync(join(dir, 'end'), 'utf8')) - film;
  const read = f => existsSync(join(dir, f)) ? readFileSync(join(dir, f), 'utf8').trim().split('\n').map(l => { const [t, ...rest] = l.split(' '); return [Number(t) - zero, rest.join(' ')]; }) : [];
  const marks = read('marks'), sounds = []; let n = 0;
  for (const [t, what] of read('sounds')) {
    const person = what.startsWith('person'), name = person ? marks.filter(m => m[0] < t && m[1].startsWith('keys down')).at(-1)[1].slice(10) : what.split('/').at(-1).replace('.wav', '');
    const file = person ? `${take}/lines/${name}.wav` : `${take}/${name}.wav`;
    sounds.push({ t, who: person ? 'person' : 'assistant', file, len: length(join(takes, file)), text: person ? said[name] : answers[take][n++] });
  }
  if (n !== answers[take].length) throw new Error(`${take}: ${n} answers, ${answers[take].length} texts`);
  const keys = marks.filter(m => m[1].startsWith('keys down')).map(m => [m[0], marks.find(u => u[0] > m[0] && u[1].startsWith('keys up'))[0]]);
  out.takes[take] = { film, sounds, keys };
}
// The screen reader's own log: what it really said, and when.
for (const take of readdirSync(takes)) if (existsSync(join(takes, take, 'orca.txt'))) {
  const dir = join(takes, take), film = length(join(dir, 'film.mp4')), zero = Number(readFileSync(join(dir, 'end'), 'utf8')) - film;
  const sounds = readFileSync(join(dir, 'orca.txt'), 'utf8').trim().split('\n').map(l => { const i = l.indexOf(' '), text = l.slice(i + 1), file = `${take}/${text.toLowerCase().replaceAll(' ', '-').replace(/\.$/, '')}.wav`; return { t: Number(l.slice(0, i)) - zero, who: 'reader', file, len: length(join(takes, file)), text }; }).filter(x => x.t > 0 && x.t < film);
  out.takes[take] = { film, sounds, keys: [] };
}
const lines = join(root, 'marketing/videos/narration.lines');
if (existsSync(lines)) for (const l of readFileSync(lines, 'utf8').trim().split('\n')) {
  const [name, text] = l.split('|'), file = join(takes, 'narration', `${name}.wav`);
  out.narration[name] = { text, len: existsSync(file) ? length(file) : text.split(' ').length / 2.6 };
}
writeFileSync(join(root, 'marketing/videos/src/timeline.json'), JSON.stringify(out, null, 1));
for (const [k, v] of Object.entries(out.takes)) console.log(k, v.film.toFixed(1), v.sounds.length, 'sounds');
console.log('narration', Object.values(out.narration).reduce((a, b) => a + b.len, 0).toFixed(1), 's');
