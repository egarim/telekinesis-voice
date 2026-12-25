// Writes script.md (the words of the four longer films) and prints their chapters for YouTube, from the films themselves.
import { build } from 'esbuild'; import { writeFileSync } from 'node:fs';
const r = await build({ entryPoints: [new URL('src/Stories.tsx', import.meta.url).pathname], bundle: true, write: false, format: 'esm', platform: 'node', packages: 'external', jsx: 'automatic', loader: { '.json': 'json' } });
const file = new URL('.films.mjs', import.meta.url); writeFileSync(file, r.outputFiles[0].text);
const { stories, times, storySeconds, narrationText } = await import(file.href);
const at = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
const titles = { long: 'The long film (long.mp4, long-camera.mp4, long-own-voice.mp4)', names: 'Names, please (names.mp4)', keys: 'Three keys (keys.mp4)', built: 'Under the hood (built.mp4)' };
let out = `# The words of the longer films

\`long-own-voice.mp4\` has the app's own sound and no narrator, for your voice: these are the words, say them your own way.
Your camera goes into the empty box of the two camera versions: left 1216, top 689, 624x351, in a 1920x1080 picture.
`;
for (const [name, s] of Object.entries(stories)) {
  const t = times(s), last = t.at(-1)[0] + t.at(-1)[1];
  out += `\n## ${titles[name]}, ${at(storySeconds(name))}\n\n| Time | Chapter | Say |\n| --- | --- | --- |\n${s.chapters.map((c, i) => `| ${at(t[i][0])} | ${c.title} | ${c.say ? narrationText(c.say) : '*(let the film talk)*'} |`).join('\n')}\n| ${at(last)} | The end | ${narrationText(s.end)} |\n`;
  let before; console.log(`\n${name}`); s.chapters.forEach((c, i) => { if (c.title !== before) console.log(`${at(t[i][0])} ${c.title}`); before = c.title; });
}
writeFileSync(new URL('script.md', import.meta.url), out);
