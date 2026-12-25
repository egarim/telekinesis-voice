// Two soft pieces of music for the films, made of sine waves: node music.mjs <folder>. No recording and no sample is used.
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
const R = 32000, hz = n => 440 * 2 ** ((n - 69) / 12);
const add = (out, f, at, length, attack, v, bright, decay = 0) => { const a = Math.floor(at * R), n = Math.floor(length * R);
  for (let i = 0; i < n && a + i < out.length; i++) { const t = i / R, env = Math.min(1, t / attack) * Math.min(1, (length - t) / (length * 0.45)) * (decay ? Math.exp(-decay * t) : 1); let s = 0;
    for (let k = 1; k <= 3; k++) for (const d of [-0.0015, 0.0015]) s += Math.sin(2 * Math.PI * f * k * (1 + d) * t) * bright ** (k - 1); out[a + i] += s * env * v; } };
const piece = (chords, each, pluck, seconds) => { const out = new Float64Array(seconds * R); let at = 0, i = 0;
  while (at < seconds) { const c = chords[i % chords.length]; for (const n of c) add(out, hz(n), at, each + 2.5, 1.6, 0.1, 0.18);
    if (pluck) for (let k = 0; k < each * 2; k++) add(out, hz(c[(k * 2 + i) % c.length] + 12), at + k * 0.5, 1.6, 0.012, 0.07, 0.3, 3); at += each; i++; }
  for (const [d, v] of [[0.11, 0.3], [0.23, 0.2], [0.41, 0.13]]) for (let k = Math.floor(d * R), j = out.length - 1; j >= k; j--) out[j] += out[j - k] * v; // a small room
  return out; };
const save = (file, x) => { const max = x.reduce((m, v) => Math.max(m, Math.abs(v)), 0), b = Buffer.alloc(44 + x.length * 2); b.write('RIFF', 0); b.writeUInt32LE(36 + x.length * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22); b.writeUInt32LE(R, 24); b.writeUInt32LE(R * 2, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(x.length * 2, 40); x.forEach((v, i) => b.writeInt16LE(Math.round(v / max * 0.7 * 32767), 44 + i * 2)); writeFileSync(file, b); };
const to = process.argv[2];
save(join(to, 'music-dark.wav'), piece([[45, 52, 57, 60], [41, 48, 57, 60], [38, 50, 57, 65], [40, 52, 56, 59]], 6, false, 80));
save(join(to, 'music-warm.wav'), piece([[41, 53, 57, 60, 65], [48, 52, 55, 60, 67], [43, 55, 59, 62, 67], [45, 52, 57, 60, 64]], 4, true, 230));
