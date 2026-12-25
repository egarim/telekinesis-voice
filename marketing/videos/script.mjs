// Writes script.md (the words of the four longer films) and prints their chapters for YouTube, from the films themselves.
import { build } from 'esbuild'; import { writeFileSync } from 'node:fs';
const r = await build({ entryPoints: [new URL('src/Stories.tsx', import.meta.url).pathname], bundle: true, write: false, format: 'esm', platform: 'node', packages: 'external', jsx: 'automatic', loader: { '.json': 'json' } });
const file = new URL('.films.mjs', import.meta.url); writeFileSync(file, r.outputFiles[0].text);
const { stories, times, storySeconds, narrationText } = await import(file.href);
const { movie: scenes } = await (async () => { const m = await build({ entryPoints: [new URL('src/Movie.tsx', import.meta.url).pathname], bundle: true, write: false, format: 'esm', platform: 'node', packages: 'external', jsx: 'automatic', loader: { '.json': 'json' } }); writeFileSync(file, m.outputFiles[0].text); return (await import(file.href + '?movie')).films; })();
const at = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
const titles = { long: 'The long film (long.mp4, long-camera.mp4, long-own-voice.mp4)', names: 'Names, please (names.mp4)', keys: 'Three keys (keys.mp4)', built: 'Under the hood (built.mp4)' };
let out = `# The words of the longer films

\`long-own-voice.mp4\` has the app's own sound and no narrator, for your voice: these are the words, say them your own way.
Your camera goes into the empty box of the two camera versions: left 1216, top 689, 624x351, in a 1920x1080 picture.
`;
out += `\n## The movie (movie.mp4)\n\n| Time | Say |\n| --- | --- |\n`;
let t0 = 0; for (const s of scenes) { out += `| ${at(t0)} | ${s.say ? narrationText(s.say) : '*(let the film talk)*'} |\n`; t0 += s.len; }
const starts = k => { let t = 0; for (const s of scenes) { if (s.say === k) return at(t); t += s.len; } };
console.log('\nmovie'); for (const [k, title] of Object.entries({ m1: 'Close your eyes', m3: 'What a screen reader says', m5: 'The repair', m7: 'Telekinesis Voice', m9: 'Answering Mom', m11: 'How it finds its way', m12: 'By agent', m13: 'Somebody else’s app', m14: 'What comes next' })) console.log(starts(k), title);
for (const [name, s] of Object.entries(stories)) {
  const t = times(s), last = t.at(-1)[0] + t.at(-1)[1];
  out += `\n## ${titles[name]}, ${at(storySeconds(name))}\n\n| Time | Chapter | Say |\n| --- | --- | --- |\n${s.chapters.map((c, i) => `| ${at(t[i][0])} | ${c.title} | ${c.say ? narrationText(c.say) : '*(let the film talk)*'} |`).join('\n')}\n| ${at(last)} | The end | ${narrationText(s.end)} |\n`;
  let before; console.log(`\n${name}`); s.chapters.forEach((c, i) => { if (c.title !== before) console.log(`${at(t[i][0])} ${c.title}`); before = c.title; });
}
writeFileSync(new URL('script.md', import.meta.url), out);
