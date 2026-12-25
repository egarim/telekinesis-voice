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
const answers = {
  mail: ['From Mom. Lunch on Sunday. I am making your favourite soup. Will you come at one?', 'To Mom: I will be there at 1 and I will bring the dessert. Say save as draft, or send.',
    'Send to Mom: I will be there at 1 and I will bring the dessert. Say confirm to send, or cancel.', 'Sent, in this sample only.', see, back,
    'From Carlos. Photos from the trip. I put all the photos in one album. This one from the beach is the best. A file came with it: Beach.png.',
    'One moment. I will show you Beach.png.', 'Here it is: Beach.png, in Downloads.', 'Boo! Only me. How can I help?'],
  looks: ['Meow. I mean, how can I help?', 'Everything in its place. How can I help?', 'Fresh and warm. How can I help?', 'Boo! Only me. How can I help?', 'It is me again. How can I help?'],
  'chefs-before': [see], 'chefs-after': [see, back],
  agent: ['Opened Mom, Lunch on Sunday.', 'Reply to Mom. What should it say?', 'Cancelled. Nothing was sent.', 'Back in Inbox.', 'Opened Javier, Friday meeting.', 'Reply to Javier. What should it say?', 'Send to Javier: Yes, Friday at ten is fine. Say confirm to send, or cancel.'],
};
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
const lines = join(root, 'marketing/videos/narration.lines');
if (existsSync(lines)) for (const l of readFileSync(lines, 'utf8').trim().split('\n')) {
  const [name, text] = l.split('|'), file = join(takes, 'narration', `${name}.wav`);
  out.narration[name] = { text, len: existsSync(file) ? length(file) : text.split(' ').length / 2.6 };
}
writeFileSync(join(root, 'marketing/videos/src/timeline.json'), JSON.stringify(out, null, 1));
for (const [k, v] of Object.entries(out.takes)) console.log(k, v.film.toFixed(1), v.sounds.length, 'sounds');
console.log('narration', Object.values(out.narration).reduce((a, b) => a + b.len, 0).toFixed(1), 's');
