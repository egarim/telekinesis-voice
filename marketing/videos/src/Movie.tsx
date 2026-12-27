// The film to start with: the problem, the repair, the product. And the contest film, the same story in 90 seconds.
import { AbsoluteFill, Audio, Sequence, staticFile, useCurrentFrame } from 'remotion';
import type { CSSProperties, ReactNode } from 'react';
import timeline from './timeline.json';
import { ALL, agent, Chime, EndCard, MASCOT, mom, Narrated, invoice, reply, S, send, spoken, Words, says, type Name, X } from './Films';
import { Hands } from './Stories';
import { Back, C, Code, ease, Film, FPS, frames, heard, Keys, Pill, seconds, Subtitles, type Shot, type View } from './kit';

type Scene = { len: number; node: ReactNode; say?: Name; after?: number; big?: boolean };
const SHOP: View = [20, 60, 1720], CHEFS: View = [30, 40, 1380];
const Fill = ({ children, style }: { children?: ReactNode; style?: CSSProperties }) => <AbsoluteFill style={style}>{children}</AbsoluteFill>;
const Full = ({ shots, len, style }: { shots: Shot[]; len?: number; style?: CSSProperties }) => <Film shots={shots} w={1920} h={1080} fill={len ?? 0} style={{ borderRadius: 0, ...style }} />;
const useT = () => useCurrentFrame() / FPS;
const at = (t: number, a: number, len = 0.5) => ease(t, a, a + len);
const Right = ({ children, top = 200 }: { children: ReactNode; top?: number }) => <div style={{ position: 'absolute', right: 40, top, width: 460, display: 'grid', gap: 26, justifyItems: 'start' }}>{children}</div>;
const Line = ({ from, children, color, size = 46 }: { from: number; children: ReactNode; color?: string; size?: number }) => { const k = at(useT(), from); return <div style={{ fontSize: size, fontWeight: 800, lineHeight: 1.18, color, opacity: k, transform: `translateY(${(1 - k) * 16}px)`, textWrap: 'balance' }}>{children}</div>; };

/** Hard to see: `amount` 1 is almost nothing, 0 is the normal picture. One way that it can look, not the only one. */
const Haze = ({ amount, children }: { amount: number; children: ReactNode }) => <Fill style={{ background: '#05070f' }}><Fill style={{ filter: amount > 0.01 ? `blur(${amount * 30}px) brightness(${1 - amount * 0.6}) contrast(${1 - amount * 0.35})` : undefined }}>{children}</Fill></Fill>;

/** What the screen reader says, one line under the other, in its own voice. */
const Reader = ({ shots, color, top }: { shots: Shot[]; color: string; top?: number }) => { const t = useT(); return <Right top={top}><div style={{ fontSize: 27, fontWeight: 700, color: C.grey, lineHeight: 1.3 }}>Orca, a real screen reader. These are its words.</div>{heard(shots).filter(x => t >= x.at).map((x, i) => <div key={i} style={{ fontSize: 40, fontWeight: 800, lineHeight: 1.15, color: '#10182f', background: color, borderRadius: 14, padding: '10px 20px' }}>{x.text.replace(' push button', ', push button')}</div>)}</Right>; };

const Unnamed: Shot[] = [{ take: 'orca-before', a: 4.2, b: 10.0, view: SHOP }];
const Named: Shot[] = [{ take: 'orca-after', a: 2.9, b: 10.1, view: SHOP }];
const Shop = ({ shots, color }: { shots: Shot[]; color: string }) => <Fill><Full shots={shots} /><Reader shots={shots} color={color} /></Fill>;

const Few = ({ len }: { len: number }) => { const t = useT(); return <Fill><Haze amount={1}><Full shots={[{ take: 'mail', a: 0.2, b: 1.6, view: ALL, mute: true }]} len={len} /></Haze>
  <Fill style={{ background: '#05070f', opacity: at(t, 7.0, 1) }} />
  <Fill style={{ alignItems: 'center', justifyContent: 'center', textAlign: 'center', opacity: at(t, 0.4) * (1 - at(t, 4.0, 0.7)) }}><div style={{ fontSize: 190, fontWeight: 800, letterSpacing: -4 }}>2.2 billion people</div><div style={{ fontSize: 44, fontWeight: 600 }}>live with a vision impairment</div></Fill>
  <div style={{ position: 'absolute', left: 40, top: 30, fontSize: 22, color: '#c9d2ec', opacity: 1 - at(t, 7.0, 1) }}>World Health Organization: at least 2.2 billion, near or distance. The blurred screen is one way it can look.</div></Fill>; };
const Closed = () => { const t = useT(); return <Fill><Full shots={[{ take: 'orca-before', a: 6.3, b: 9.4, view: SHOP, to: [930, 90, 380], move: [0.6, 2.0], mute: true }, { take: 'bakery-before', a: 13.8, b: 21.5, view: SHOP, mute: true }]} len={10} /><div style={{ opacity: at(t, 3.0, 0.2) }}><div style={{ position: 'absolute', left: 1418, right: 0, top: 0, bottom: 0, background: '#14214f' }} /><Right top={230}><Line from={3.5} color={C.red}>8 buttons.<br />8 without a name.</Line><Line from={5.6}>For some people, this shop is closed.</Line></Right></div></Fill>; };
const Repair = () => <Fill style={{ alignItems: 'center', justifyContent: 'center' }}><div style={{ display: 'grid', gap: 44, width: 1400, marginTop: -90 }}><Code title="MainPage.xaml" size={48} times={[6, 66, 80]} lines={['<Button Click="OnCart"', '+       AutomationProperties.Name="Cart">']} />
  <div style={{ display: 'flex', gap: 24, justifyContent: 'space-between' }}>{([['Your line', 2.0, C.amber], ['Uno', 3.4, C.blue], ['The desktop', 4.2, C.blue], ['A screen reader', 5.0, C.green]] as const).map(([w, a, c]) => <Step key={w} from={a} color={c}>{w}</Step>)}</div></div></Fill>;
const Step = ({ from, color, children }: { from: number; color: string; children: ReactNode }) => { const k = at(useT(), from); return <div style={{ flex: 1, textAlign: 'center', fontSize: 36, fontWeight: 800, color: '#10182f', background: color, borderRadius: 16, padding: '20px 0', opacity: 0.15 + 0.85 * k, transform: `translateY(${(1 - k) * 12}px)` }}>{children}</div>; };
const Face = ({ from, size, style }: { from: number; size: number; style?: CSSProperties }) => <>{Array.from({ length: 9 }, (_, i) => <Sequence key={i} from={frames(i * 1.9)} durationInFrames={frames(1.9)} layout="none"><Film shots={[{ take: 'looks', a: from, b: from + 1.9, view: MASCOT, mute: true }]} view={MASCOT} w={size} h={size} style={{ borderRadius: '50%', border: `6px solid ${C.blue}`, ...style }} /></Sequence>)}</>;
const Product = () => { const t = useT(); return <Fill><Chime soft /><div style={{ position: 'absolute', left: 130, top: 230 }}><Face from={0.2} size={520} style={{ position: 'absolute' }} /></div>
  <div style={{ position: 'absolute', left: 750, top: 215, width: 1080, display: 'grid', gap: 26 }}><div style={{ fontSize: 104, fontWeight: 800, letterSpacing: -2, opacity: at(t, 0.1) }}>Telekinesis Voice</div><Line from={2.6} color={C.grey} size={42}>An assistant for people who</Line>
    <Line from={3.6} size={54}>cannot see the screen well</Line><Line from={4.7} size={54}>cannot see it at all</Line><Line from={5.9} size={54}>cannot use a mouse</Line><Line from={11} size={54} color={C.amber}>You say it. It does it.</Line></div></Fill>; };

const talk: Shot[] = [...mom(ALL), ...reply(ALL), ...send(ALL)], yes = heard(talk).at(-1)!.at;
/** The conversation, hard to see until the message is sent. The voices, the words and the face stay clear. */
const Eyes = ({ shots = talk, open = yes, size = 52 }: { shots?: Shot[]; open?: number; size?: number }) => { const t = useT(), haze = 1 - at(t, open, 1.6); return <Fill><Haze amount={haze}><Full shots={shots} /></Haze>
  <div style={{ opacity: haze }}><Film shots={shots} view={MASCOT} w={330} h={330} style={{ position: 'absolute', right: 90, top: 210, borderRadius: '50%', border: `6px solid ${C.blue}` }} /></div>
  <Keys shots={shots} size={120} style={{ position: 'absolute', left: 1432, top: 560 }} /><Subtitles shots={shots} size={size} style={{ position: 'absolute', left: 60, bottom: 46, maxWidth: 1500 }} /></Fill>; };
const Ghost = ({ len, no, shots = agent(ALL) }: { len: number; no: number; shots?: Shot[] }) => <Fill><Full shots={shots} len={len} /><Sequence from={frames(no)} layout="none"><div style={{ position: 'absolute', right: 40, top: 250, width: 500, textAlign: 'center' }}><Pill size={44} color={C.red}>“Confirm send” needs a person’s yes first</Pill></div></Sequence><div style={{ position: 'absolute', right: 40, top: 70, width: 500, textAlign: 'center' }}><Pill size={36} color={C.blue}>An AI agent. No secret door.</Pill></div></Fill>;
const Count = ({ from, turn }: { from: number; turn: number }) => { const t = useT(), k = t >= turn; return t < from ? <Right top={330}><div style={{ fontSize: 46, fontWeight: 800, lineHeight: 1.2 }}>An experiment, with our own copy</div></Right> : <Right top={300}><div style={{ fontSize: 104, whiteSpace: 'nowrap', fontWeight: 800, lineHeight: 1, color: k ? C.green : C.red }}>{k ? '35 of 35' : '6 of 35'}</div><div style={{ fontSize: 40, fontWeight: 700 }}>controls have a name</div>{k ? <div style={{ fontSize: 34, color: C.grey }}>Same look. Only the markup changed.</div> : null}</Right>; };
const BACK = says('m13', 'Then we');
const Chefs = () => <Fill><Film shots={[{ take: 'chefs-cleared', a: 0, b: 6, view: CHEFS, mute: true }, { take: 'chefs-cleared', a: X('chefs-cleared') + 0.4, b: X('chefs-cleared') + 0.4 + BACK - 6, view: CHEFS, mute: true }, { take: 'chefs-after', a: 10.6, b: 13.8, view: CHEFS, mute: true }, { take: 'chefs-after', a: 29.6, b: 31.6, view: CHEFS, mute: true }]} w={1330} h={748} fill={16} style={{ position: 'absolute', left: 40, top: 110 }} /><Count from={6.4} turn={BACK} /></Fill>;
/** The X-ray, then the same thing as a live list of names. */
const Way = () => { const turn = says('m11', 'You talk'); return <Fill><Full shots={[{ take: 'mail', a: S[9]! - 0.4, b: S[9]! - 0.4 + turn, view: ALL, mute: true }, { take: 'hood', a: 22.8, b: 26.8, view: [1282, 190, 638], mute: true }, { take: 'hood', a: 39.4, b: 46, view: [1282, 190, 638], mute: true }]} len={20} /></Fill>; };
const Open = () => <Fill><div style={{ position: 'absolute', left: 130, top: 200 }}><Face from={0.2} size={520} style={{ position: 'absolute' }} /></div>
  <div style={{ position: 'absolute', left: 750, top: 160, width: 1080, display: 'grid', gap: 28 }}><Line from={0.6} size={76}>A prototype</Line><Line from={says('m14', 'It is an app')} size={76} color={C.blue}>An open source app</Line><Line from={says('m14', 'So organ')} size={56} color={C.amber}>Free for organizations who need it</Line><Line from={says('m14', 'Somebody')} size={56}>Somebody sets it up, once</Line><Line from={says('m14', 'After')} size={56}>Then you just talk</Line><Line from={says('m14', 'It starts')} size={34} color={C.grey}>Runs on Linux. github.com/egarim/telekinesis-voice</Line></div></Fill>;

const L = (k: Name, more = 0.7) => spoken(k) + more;
const movie: Scene[] = [
  { say: 'm1', after: 1.0, big: true, len: L('m1', 2.2), node: <Fill style={{ background: '#000' }} /> },
  { say: 'm2', after: 0.2, len: L('m2', 1.2), node: <Few len={L('m2', 1.2)} /> },
  { say: 'm3', len: L('m3', 0.3), node: <Fill><Full shots={[{ take: 'orca-before', a: 0, b: 4.2, view: SHOP, mute: true }]} len={11} /><Right top={230}><Line from={3.6}>A screen reader speaks.<br />This is a real one.</Line></Right></Fill> },
  { len: seconds(Unnamed), node: <Shop shots={Unnamed} color={C.red} /> },
  { say: 'm4', len: L('m4'), node: <Closed /> },
  { say: 'm5', len: L('m5', 0.3), node: <Repair /> },
  { len: seconds(Named), node: <Shop shots={Named} color={C.green} /> },
  { say: 'm6', len: L('m6'), node: <Full shots={[{ take: 'orca-after', a: 10.1, b: 17, view: SHOP, mute: true }]} len={7} /> },
  { say: 'm7', after: 0.4, len: L('m7', 1.2), node: <Product /> },
  { say: 'm8', len: L('m8'), node: <Fill style={{ alignItems: 'center', justifyContent: 'center' }}><div style={{ transform: 'scale(1.45)', marginTop: -110 }}><Hands at={[[3.0, 'F'], [3.6, 'FJ'], [4.8, ''], [5.4, 'FJ'], [7.6, '']]} /></div></Fill> },
  { say: 'm9', after: 0.5, big: true, len: L('m9', 1.2), node: <Fill style={{ background: '#000' }} /> },
  { len: seconds(talk), node: <Eyes /> },
  { say: 'm10', len: L('m10'), node: <Full shots={[{ take: 'mail', a: S[7]! + 3.0, b: S[8]! - 1.4, view: ALL, mute: true }]} len={6} /> },
  { say: 'm11', len: L('m11', 0.9), node: <Way /> },
  { say: 'm12', len: L('m12', 1.4), node: <Ghost len={12} no={7.9} /> },
  { say: 'm13', len: L('m13', 0.9), node: <Chefs /> },
  { say: 'm14', len: L('m14', 0.9), node: <Open /> },
  { say: 'm15', after: 0.4, big: true, len: L('m15', 0.9), node: <Fill style={{ background: '#000' }} /> },
  { say: 'm16', after: 1.0, len: L('m16', 3.4), node: <EndCard soft /> },
];

/** The contest film has 90 seconds: the person starts to talk 0.7 seconds after a cut. */
const brisk = (shots: Shot[]): Shot[] => shots.map(x => { const lead = timeline.takes[x.take as 'mail' | 'invoice' | 'agent'].sounds.find(y => y.who === 'person' && y.t > x.a && y.t < x.b); return lead ? { ...x, a: Math.max(x.a, lead.t - 0.7) } : x; });
const quick = brisk(talk);
const show = brisk(invoice(ALL, ALL).filter((_, i) => i !== 1)).map((x, i) => i ? { ...x, a: x.a + 1.2 } : x); // without “One moment”: 90 seconds are short
const xray: Shot[] = [{ take: 'mail', a: S[9]! - 0.6, b: S[9]! + 4.6, view: ALL, mute: true }];
const contestReader: Shot[] = [{ take: 'orca-before', a: 4.2, b: 8.4, view: SHOP }];
const contest: Scene[] = [
  { say: 'c1', after: 0.3, big: true, len: L('c1', 0.6), node: <Haze amount={1}><Full shots={[{ take: 'mail', a: 0.2, b: 1.6, view: ALL, mute: true }]} len={6} /></Haze> },
  { say: 'c2', len: L('c2', 0.1), node: <Full shots={[{ take: 'orca-before', a: 0, b: 4.2, view: SHOP, mute: true }]} len={7} /> },
  { len: seconds(contestReader), node: <Shop shots={contestReader} color={C.red} /> },
  { say: 'c3', len: L('c3', 0.2), node: <Fill><Full shots={[{ take: 'mail', a: 0, b: 1.7, view: ALL, mute: true }]} len={7} /><div style={{ position: 'absolute', right: 30, top: 120, width: 520, textAlign: 'center' }}><Pill size={46}>Telekinesis Voice: an open source app, made with Uno</Pill></div></Fill> },
  { len: seconds(quick), node: <Eyes shots={quick} open={heard(quick)[1]!.at + 1.2} size={42} /> },
  { say: 'c4', len: L('c4', 0.2), node: <Full shots={xray} len={6} /> },
  { say: 'c5', len: L('c5', 0.3), node: <Ghost len={6} no={2.6} shots={agent(ALL).slice(4)} /> },
  { len: seconds(show), node: <Fill><Full shots={show} /><Keys shots={show} size={92} style={{ position: 'absolute', left: 1390, top: 580 }} /><Subtitles shots={show} size={40} style={{ position: 'absolute', left: 36, bottom: 22, maxWidth: 1230 }} /></Fill> },
  { say: 'c6', after: 0.4, big: true, len: L('c6', 0.9), node: <Fill style={{ background: '#000' }} /> },
  { say: 'c7', after: 1.0, len: L('c7', 2.0), node: <EndCard soft /> },
];

export const films = { movie, contest };
export type MovieName = keyof typeof films;
export const movieSeconds = (n: MovieName) => films[n].reduce((s, x) => s + x.len, 0);
/** The dark music until the product appears, then the warm one; quieter while the app itself speaks. */
const Music = ({ name }: { name: MovieName }) => { const scenes = films[name], turn = scenes.slice(0, name === 'movie' ? 5 : 3).reduce((s, x) => s + x.len, 0), total = movieSeconds(name); let t = 0; const quiet = scenes.flatMap(x => { const v = [t, t + x.len] as const; t += x.len; return x.say ? [] : [v]; });
  const low = (s: number) => quiet.some(([a, b]) => s > a - 0.3 && s < b) ? 0.45 : 1, edge = (s: number, len: number) => Math.min(1, s / 2, Math.max(0, (len - s) / 2.5));
  return <><Sequence durationInFrames={frames(turn + 1)} layout="none"><Audio src={staticFile('music-dark.wav')} volume={f => 0.15 * edge(f / FPS, turn + 1) * low(f / FPS)} /></Sequence><Sequence from={frames(turn)} layout="none"><Audio src={staticFile('music-warm.wav')} volume={f => 0.11 * edge(f / FPS, total - turn) * low(f / FPS + turn)} /></Sequence></>; };
export const Movie = ({ name }: { name: MovieName }) => { let t = 0; return <Back>{films[name].map((s, i) => { const from = frames(t); t += s.len; const card = s.say === 'm16' || s.say === 'c7';
  return <Sequence key={i} from={from} durationInFrames={frames(t) - from}>{s.node}{s.say ? <><Narrated list={[[s.say, s.after ?? 0]]} />{card ? null : <Sequence from={frames(s.after ?? 0)} layout="none">
    {s.big ? <Fill style={{ alignItems: 'center', justifyContent: 'center', textAlign: 'center' }}><Words name={s.say} size={104} style={{ fontWeight: 800, maxWidth: 1500 }} /></Fill> : <div style={{ position: 'absolute', left: 0, right: 0, bottom: 40, display: 'flex', justifyContent: 'center' }}><Words name={s.say} size={46} style={{ maxWidth: 1560, textAlign: 'center', padding: '16px 34px', borderRadius: 20, background: 'rgba(8, 12, 28, .88)' }} /></div>}</Sequence>}</> : null}</Sequence>; })}
  <Music name={name} />{name === 'contest' ? <div style={{ position: 'absolute', right: 14, top: 8, fontSize: 18, color: '#b9c4e6' }}>Sample mail · computer voices · waits cut, nothing sped up</div> : null}</Back>; };
