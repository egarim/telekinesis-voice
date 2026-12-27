// What each film shows. Times are seconds in a take; the waits between them are cut, nothing is sped up.
import { AbsoluteFill, Audio, Sequence, staticFile, useCurrentFrame } from 'remotion';
import type { ReactNode } from 'react';
import timeline from './timeline.json';
import { Back, C, Code, ease, Film, FPS, frames, heard, Keys, MONO, Pill, seconds, Subtitles, TAGLINE, usePop, type Shot, type View } from './kit';

export const ALL: View = [0, 0, 1920], MASCOT: View = [1650, 838, 204];
export type Name = keyof typeof timeline.narration;
export const spoken = (n: Name) => timeline.narration[n].len;

/** When the sentence with these words starts, by the length of the sentences before it; the same guess as in Words. */
export const says = (n: Name, words: string) => { const { text, len } = timeline.narration[n], parts = text.match(/[^.?!:]+[.?!:]+(?=\s|$)/g)!, total = parts.reduce((s, p) => s + p.trim().length + 8, 0), i = parts.findIndex(p => p.includes(words)); if (i < 0) throw new Error(`${n}: ${words}`); return parts.slice(0, i).reduce((s, p) => s + p.trim().length + 8, 0) / total * len; };
export const PACKAGES: [string, string, string][] = [['Telekinesis Voice', 'The assistant. An app you install and run.', C.amber], ['Telekinesis', 'The engine. A command line tool and MCP server, for AI agents.', C.blue], ['Telekinesis.AccessCheck', 'For developers. Build warnings for buttons without a name.', C.green]];
/** What the project gives you: three packages, one after another. */
export const Packages = ({ at, size = 1, style }: { at: number[]; size?: number; style?: object }) => { const f = useCurrentFrame(); return <div style={{ display: 'grid', gap: 26 * size, alignContent: 'center', ...style }}>{PACKAGES.map(([name, what, color], i) => { const k = ease(f, at[i]! * FPS, at[i]! * FPS + 12); return <div key={name} style={{ background: '#0a1024', border: `2px solid ${C.line}`, borderLeft: `${14 * size}px solid ${color}`, borderRadius: 18, padding: `${22 * size}px ${32 * size}px`, opacity: 0.12 + 0.88 * k, transform: `translateX(${(1 - k) * 24}px)` }}><div style={{ fontSize: 46 * size, fontWeight: 800, color }}>{name}</div><div style={{ fontSize: 32 * size, lineHeight: 1.3, fontWeight: 500, marginTop: 6 }}>{what}</div></div>; })}</div>; };

// ---- Pieces of the story ----
/** The mail take, cut by what is heard: sound number `n`, some seconds before it, some after it ends. */
const at = (n: number, before: number, after: number, view: View, to?: View, move?: [number, number]): Shot => { const x = timeline.takes.mail.sounds[n]!; return { take: 'mail', a: x.t - before, b: x.t + x.len + after, view, to, move }; };
export const S = timeline.takes.mail.sounds.map(x => x.t);
export const mom = (v: View, to?: View): Shot[] => [at(0, 1.4, 0.8, v), at(1, 0.4, 0.3, v, to)];
export const reply = (v: View): Shot[] => [at(2, 1.3, 0.8, v), at(3, 0.4, 0.3, v)];
export const send = (v: View): Shot[] => [at(4, 1.1, 0.7, v), at(5, 0.4, 0.3, v), at(6, 1.0, 0.7, v), at(7, 0.4, 0.5, v)];
const xray = (v: View, to?: View, after = 1.2): Shot[] => [at(8, 1.1, 0.5, v), at(9, 0.4, after, v, to, [3, 5])];
const cat = (v: View): Shot[] => [at(12, 1.0, 0.6, v), at(13, 0.4, 0.4, v)];
const AGENT = [[17.0, 18.4], [21.0, 22.6], [24.2, 25.8], [27.4, 28.8], [31.2, 32.8], [34.2, 37.6]] as const;
export const agent = (v: View, mute = true): Shot[] => AGENT.map(([a, b]): Shot => ({ take: 'agent', a, b, view: v, mute }));
const file = (n: number, before: number, after: number, view: View, to?: View, move?: [number, number]): Shot => { const x = timeline.takes.invoice.sounds[n]!; return { take: 'invoice', a: x.t - before, b: x.t + x.len + after, view, to, move }; };
export const julia = (v: View): Shot[] => [file(0, 1.4, 0.8, v), file(1, 0.4, 0.3, v)];
export const invoice = (v: View, to: View): Shot[] => [file(2, 1.1, 0.6, v), file(3, 0.3, -0.2, v), file(4, 1.6, 1.0, v, to, [0.6, 1.8])];

export const Brand = ({ size, style }: { size: number; style?: object }) => <div style={{ fontSize: size, fontWeight: 700, color: C.grey, ...style }}>Telekinesis Voice <span style={{ color: C.blue }}>· made with Uno Platform</span></div>;

/** When the X-ray of a take is there: the answer says so. */
export const X = (take: 'chefs-cleared' | 'bakery-before') => timeline.takes[take].sounds[1]!.t;

// ---- Upright films ----
type Short = { title: ReactNode; shots: Shot[]; narration?: [Name, number][]; notes?: [number, number, ReactNode, string?][]; pip?: boolean };
const app = (x = 0, y = 0, w = 913): View => [x, y, w];
export const looks = (['cat', 'folder', 'toast', 'ghost'] as const).flatMap((_, i): Shot[] => { const k = timeline.takes.looks.keys[i]!, s = timeline.takes.looks.sounds[i * 2 + 1]!; const v: View = [1500, 640, 420]; return [{ take: 'looks', a: k[0]! + 0.6, b: k[1]! + 0.1, view: v }, { take: 'looks', a: s.t - 0.4, b: s.t + s.len + 0.2, view: v }]; });
const chefsBefore: Shot[] = [{ take: 'chefs-cleared', a: 0, b: 7, view: app(40, 50, 960), mute: true }, { take: 'chefs-cleared', a: X('chefs-cleared') - 0.6, b: X('chefs-cleared') + 9.4, view: app(40, 50, 960), to: app(110, 50, 960), move: [3, 8], mute: true }];
const chefsAfter: Shot[] = [{ take: 'chefs-after', a: 12, b: 16.6, view: app(40, 50, 960), mute: true }, { take: 'chefs-after', a: 30.6, b: 31.6, view: app(40, 50, 960), mute: true }, { take: 'chefs-after', a: 33.4, b: 37.2, view: app(40, 50, 960), to: app(300, 50, 960), move: [1.2, 2.4], mute: true }];
export const KEYS: View = [180, 130, 1000], HOOD: View = [1282, 0, 640];
export const shorts = {
  mom: { title: <>Answer Mom.<br />No mouse needed.</>, shots: [...mom(app(360, 0), app(360, 0)), ...reply(app(360, 0)), ...send(app(360, 0))], pip: true },
  xray: { title: <>What is left of your app without the picture?</>, shots: [{ take: 'mail', a: S[8]! - 1.4, b: S[8]! + 0.4, view: app(), mute: true }, { take: 'mail', a: S[9]! - 0.4, b: S[9]! - 2.0 + says('s2', 'But this shop'), view: app(), to: app(400, 0, 913), move: [3, 6], mute: true }, { take: 'bakery-before', a: 0, b: 2.0, view: app(60, 100, 960), mute: true }, { take: 'bakery-before', a: 13.6, b: 13.8 + spoken('s2') - says('s2', 'But this shop') - 2.0, view: app(60, 100, 960), mute: true }], narration: [['s2', 0.2]] },
  chefs: { title: <>We broke a beautiful app. On purpose.</>, shots: [...chefsBefore, ...chefsAfter], narration: [['s3a', 0.2], ['s3b', 17.1]] },
  invoice: { title: <>Where did my file go?</>, shots: [...julia(app(360, 0)), ...invoice(app(360, 0), app(1007, 167, 913)).filter((_, i) => i !== 1)], pip: true },
  looks: { title: <>Be the cat.</>, shots: looks },
  no: { title: <>Your AI agent has your mail. Will it press Send?</>, shots: ([[15.0, 20.9], [21.0, 23.0], [24.4, 26.0], [29.0, 31.4], [32.3, 34.9], [35.2, 39.7]] as const).map(([a, b], i): Shot => ({ take: 'agent', a, b, view: app(i ? 300 : 0), mute: true })), narration: [['s6', 0.2]],
    notes: [[0.6, 4.6, 'Javier: “Can you attend Friday at ten?”', C.grey], [6.4, 1.4, <>press “Open message”</>, C.blue], [8.2, 1.3, <>press “Reply”</>, C.blue], [9.7, 2.1, <>write “Yes, Friday at ten is fine.”</>, C.blue], [12.0, 2.0, <>press “Send…”</>, C.blue], [15.2, 4, <>“Confirm send” needs a person’s yes first</>, C.red]] },
  names: { title: <>This button has no name.</>, shots: [{ take: 'bakery-before', a: 0, b: 2, view: app(60, 100, 960), mute: true }, { take: 'bakery-before', a: 12.4, b: 20.6, view: app(60, 100, 960), to: app(300, 100, 960), move: [2.5, 4], mute: true }, { take: 'bakery-after', a: 17.0, b: 19.6, view: app(300, 100, 960), mute: true }, { take: 'bakery-after', a: 37.0, b: 42.4, view: app(60, 100, 960), mute: true }], narration: [['s9', 0.2]],
    notes: [[3.0, 2.3, '8 buttons, 8 without a name', C.red], [5.5, 4.6, 'Telekinesis.AccessCheck', C.amber], [10.3, 2.4, 'One attribute each', C.green], [13.2, 2.4, <>press “Add Croissant”</>, C.blue], [15.9, 2.4, <>press “Add Pretzel”</>, C.blue]] },
  keys: { title: <>Three keys. No looking.</>, shots: ([[13.5, 18.9], [22.0, 24.4], [25.9, 28.0], [29.5, 31.6], [33.0, 36.4]] as const).map(([a, b]): Shot => ({ take: 'setup', a, b, view: KEYS, mute: true })), narration: [['s10', 0.1]] },
  own: { title: <>What if you want an avocado?</>, shots: [{ take: 'setup', a: 78.0, b: 82.0, view: app(100, 60, 913), to: app(360, 60, 913), move: [1.5, 3], mute: true }, { take: 'setup', a: 88.5, b: 94.3, view: app(740, 300, 760), mute: true }, { take: 'setup', a: 98.4, b: 103.4, view: app(400, 60, 913), to: app(1140, 260, 780), move: [1.5, 3], mute: true }, { take: 'setup', a: 103.4, b: 107.4, view: app(1140, 260, 780) }], narration: [['s11', 0.2]] },
  hood: { title: <>What does an agent really see?</>, shots: [{ take: 'hood', a: 13, b: 17.8, view: HOOD, mute: true }, { take: 'hood', a: 23.2, b: 30, view: HOOD, mute: true }, { take: 'hood', a: 39.4, b: 47.4, view: HOOD, mute: true }], narration: [['s12', 0.2]] },
  install: { title: <>Somebody sets it up once. Then you just talk.</>, shots: [{ take: 'mail', a: 0, b: 1.5, view: [1360, 540, 560], mute: true }], narration: [['s8', 0.2]] },
} satisfies Record<string, Short>;
export type ShortName = keyof typeof shorts;
const END = 3.4;
export const shortSeconds = (n: ShortName) => { const s = shorts[n] as Short; return Math.max(seconds(s.shots), ...(s.narration ?? []).map(([k, at]) => at + spoken(k) + 0.5)) + END; };
export const INSTALL = ['# the assistant', '$ dotnet tool install -g \\', '    TelekinesisVoice --prerelease', '', '# you build apps', '$ dotnet add package \\', '    Telekinesis.AccessCheck --prerelease', '', '# you build AI agents', '$ dotnet tool install -g Telekinesis'];
export const Narrated = ({ list }: { list: [Name, number][] }) => <>{list.map(([k, at]) => <Sequence key={k} from={frames(at)} layout="none"><Audio src={staticFile(`narration/${k}.wav`)} /></Sequence>)}</>;
/** The narration in words, sentence by sentence. */
export const Words = ({ name, size, style }: { name: Name; size: number; style?: object }) => { const t = useCurrentFrame() / FPS; const { text, len } = timeline.narration[name];
  const parts = text.replace(/A P I/g, 'API').replace(/\bA I\b/g, 'AI').replace(/C sharp/g, 'C#').replace(/dot net/g, '\u2024NET').replace('Hassel, back.', 'Hassel-back.').match(/[^.?!:]+[.?!:]+(?=\s|$)/g)!.map(s => s.trim().replace('\u2024', '.')); const total = parts.reduce((s, p) => s + p.length + 8, 0); let at = 0;
  const now = parts.find(p => { const d = (p.length + 8) / total * len; at += d; return t < at; }); return now && t < len ? <div style={{ fontSize: size, lineHeight: 1.3, fontWeight: 600, textWrap: 'balance', ...style }}>{now}</div> : null; };
/** Three notes and a chord; the chord comes with the second line. */
export const Chime = ({ soft }: { soft?: boolean }) => <Audio src={staticFile('chime.wav')} volume={soft ? 0.45 : 0.8} />;
export const EndCard = ({ tall, soft }: { tall?: boolean; soft?: boolean }) => { const p = usePop(), q = usePop(17); return <Back><Chime soft={soft} /><AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', textAlign: 'center', padding: tall ? 70 : 120 }}>
  <Film shots={[{ take: 'looks', a: 31.6, b: 37, view: MASCOT, mute: true }]} fill={20} view={MASCOT} w={tall ? 360 : 300} h={tall ? 360 : 300} style={{ borderRadius: '50%', border: `6px solid ${C.blue}`, transform: `scale(${p})` }} />
  <div style={{ fontSize: tall ? 78 : 76, fontWeight: 800, lineHeight: 1.12, marginTop: 50, opacity: p, textWrap: 'balance' }}>{TAGLINE[0]}</div><div style={{ fontSize: tall ? 50 : 46, fontWeight: 600, color: C.blue, marginTop: 26, opacity: q }}>{TAGLINE[1]}</div>
  <div style={{ fontFamily: MONO, fontSize: tall ? 33 : 32, color: C.grey, marginTop: 50, opacity: q }}>github.com/egarim/telekinesis-voice</div></AbsoluteFill></Back>; };
export const Upright = ({ name }: { name: ShortName }) => { const s = shorts[name] as Short, body = frames(shortSeconds(name) - END), t = useCurrentFrame(); return <Back>
  <Sequence durationInFrames={body} layout="none">
    <div style={{ position: 'absolute', left: 60, right: 60, top: 90, height: 250, display: 'grid', alignItems: 'center', textAlign: 'center' }}><div style={{ fontSize: 74, fontWeight: 800, lineHeight: 1.1, textWrap: 'balance' }}>{s.title}</div></div>
    {name === 'install' ? <Code title="Terminal" lines={INSTALL} size={38} times={[-0.2, says('s8', 'One command'), says('s8', 'One command'), 0, says('s8', 'Do you build apps'), says('s8', 'Add Access'), says('s8', 'Add Access'), 0, says('s8', 'Do you build AI'), says('s8', 'Telekinesis lets')].map(x => frames(x + 0.2))} style={{ position: 'absolute', left: 40, top: 370, width: 1000, height: 1000 }} /> : <Film shots={s.shots} w={1000} h={1000} fill={body / FPS} style={{ position: 'absolute', left: 40, top: 370 }} />}
    <Keys shots={s.shots} size={110} style={{ position: 'absolute', left: 770, top: 1230 }} />
    {s.pip ? <Film shots={s.shots} view={MASCOT} w={230} h={230} style={{ position: 'absolute', left: 40, top: 1410, borderRadius: '50%', border: `5px solid ${C.blue}` }} /> : null}
    <Subtitles shots={s.shots} size={name === 'invoice' ? 31 : 38} style={{ position: 'absolute', left: s.pip ? 295 : 60, right: s.pip ? 40 : 60, top: 1405 }} />
    {s.narration?.map(([k, at]) => <Sequence key={k} from={frames(at)} durationInFrames={frames(spoken(k))} layout="none"><Words name={k} size={48} style={{ position: 'absolute', left: 70, right: 70, top: 1410, textAlign: 'center' }} /></Sequence>)}
    {s.notes?.map(([at, len, words, color], i) => <Sequence key={i} from={frames(at)} durationInFrames={frames(len)} layout="none"><div style={{ position: 'absolute', left: 60, right: 60, top: name === 'names' ? 1290 : 1190, textAlign: 'center' }}><Pill size={46} color={color}>{words}</Pill></div></Sequence>)}
    <Brand size={30} style={{ position: 'absolute', left: 0, right: 0, top: 1690, textAlign: 'center', opacity: ease(t, 0, 20) }} />
  </Sequence>
  {s.narration ? <Narrated list={s.narration} /> : null}
  <Sequence from={body}><EndCard tall /></Sequence></Back>; };
