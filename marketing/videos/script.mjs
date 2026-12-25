// Writes script.md, the talking script for long-camera.mp4, and the chapter list for YouTube, from the film itself.
// npx tsx is not needed: Node reads the bundle that esbuild (part of Remotion) makes. node script.mjs
import { build } from 'esbuild'; import { writeFileSync } from 'node:fs';
const r = await build({ entryPoints: [new URL('src/Films.tsx', import.meta.url).pathname], bundle: true, write: false, format: 'esm', platform: 'node', packages: 'external', jsx: 'automatic', loader: { '.json': 'json' } });
const file = new URL('.films.mjs', import.meta.url); writeFileSync(file, r.outputFiles[0].text);
const { chapters, chapterTimes, longSeconds, narrationText } = await import(file.href);
const at = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`; const last = chapterTimes.at(-1)[0] + chapterTimes.at(-1)[1];
const rows = chapters.map((c, i) => `| ${at(chapterTimes[i][0])} | ${c.title} | ${c.say ? narrationText(c.say) : '*(let the film talk)*'} |`);
writeFileSync(new URL('script.md', import.meta.url), `# Talking script for the long film

For \`long-camera.mp4\` (${at(longSeconds)}). It has the app's own sound and no narrator. The camera goes in the empty box: left 1216,
top 689, 624x351, in a 1920x1080 picture. These are the narrator's words from \`long.mp4\`; say them your own way.

| Time | Chapter | Say |
| --- | --- | --- |
${rows.join('\n')}
| ${at(last)} | The end | ${narrationText('n12')} |
`);
const seen = new Set(); console.log(chapters.map((c, i) => seen.has(c.title) ? null : (seen.add(c.title), `${at(chapterTimes[i][0])} ${c.title}`)).filter(Boolean).join('\n'));
