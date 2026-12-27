// Makes src-es/, the films in Spanish: src/ with the texts of es.texts and the voices of artifacts/takes/narration-es.  node es.mjs
import { cpSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
const here = f => new URL(f, import.meta.url).pathname, read = f => readFileSync(here(f), 'utf8');
rmSync(here('src-es'), { recursive: true, force: true }); cpSync(here('src'), here('src-es'), { recursive: true });
const files = Object.fromEntries(readdirSync(here('src-es')).filter(f => f.endsWith('.tsx')).map(f => [f, read(`src-es/${f}`)]));
const swap = (a, b) => { let n = 0; for (const f in files) { n += files[f].split(a).length - 1; files[f] = files[f].split(a).join(b); } if (!n) throw new Error(`not found: ${a}`); };
const heard = new Map(), pairs = [];
for (const l of read('es.texts').split('\n')) { if (!l || l.startsWith('# ')) continue; const cut = l.includes(' ==> ') ? ' ==> ' : ' => ', i = l.indexOf(cut), a = l.slice(0, i), b = l.slice(i + cut.length); a[0] === '@' ? heard.set(a.slice(1), b) : pairs.push([a, b]); }
for (const [a, b] of pairs) swap(a, b);
// The code asks when an English sentence starts: find it in the English text, measure it in the Spanish one.
swap('i = parts.findIndex(p => p.includes(words))', "i = timeline.narration[n].en.match(/[^.?!:]+[.?!:]+(?=\\s|$)/g)!.findIndex(p => p.includes(words))");
swap('`narration/${k}.wav`', '`narration-es/${k}.wav`');
for (const f in files) writeFileSync(here(`src-es/${f}`), files[f]);
const time = JSON.parse(read('src/timeline.json')), said = Object.fromEntries(read('narration.es.lines').trim().split('\n').map(l => l.split('|')));
for (const [k, v] of Object.entries(time.narration)) { v.en = v.text; v.text = said[k]; v.len = Number(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', here(`../../artifacts/takes/narration-es/${k}.wav`)])); }
for (const [take, t] of Object.entries(time.takes)) if (!take.startsWith('orca')) for (const s of t.sounds) s.text = heard.get(s.text) ?? s.text;
writeFileSync(here('src-es/timeline.json'), JSON.stringify(time, null, 1));
console.log(pairs.length, 'texts and', heard.size, 'subtitles in Spanish');
