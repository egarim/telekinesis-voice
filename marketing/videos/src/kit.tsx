// Shared parts: the look, real footage with its own sound, subtitles, keys, code panels.
import type { CSSProperties, ReactNode } from 'react';
import { AbsoluteFill, Audio, Easing, Freeze, interpolate, OffthreadVideo, Sequence, spring, staticFile, useCurrentFrame, useVideoConfig } from 'remotion';
import timeline from './timeline.json';

export const FPS = 30;
export const C = { bg: '#0d1530', panel: '#141f42', line: '#2b3a6b', text: '#f3f6ff', grey: '#a9b5da', blue: '#7fa4ff', green: '#a5e3a8', red: '#ff8d86', amber: '#ffc861', purple: '#c9b3ff' };
export const SANS = 'Inter, "Noto Sans", sans-serif', MONO = '"Ubuntu Sans Mono", "DejaVu Sans Mono", monospace';
export const TAGLINE = ['Apps you can use with your eyes closed.', 'Made with Uno. By sight, by voice, or by agent.'] as const;
const clamp = { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' } as const;
export const ease = (f: number, a: number, b: number) => interpolate(f, [a, b], [0, 1], { ...clamp, easing: Easing.inOut(Easing.cubic) });
export const usePop = (delay = 0) => { const f = useCurrentFrame(); const { fps } = useVideoConfig(); return spring({ frame: f - delay, fps, config: { damping: 16, stiffness: 160 } }); };
export const Back = ({ children }: { children: ReactNode }) => <AbsoluteFill style={{ background: `radial-gradient(120% 90% at 20% 0%, #1f3277 0%, ${C.bg} 60%)`, color: C.text, fontFamily: SANS }}>{children}</AbsoluteFill>;

/** Left, top and width of the part of the 1920x1080 film to show; the height follows the box. */
export type View = [x: number, y: number, w: number];
export type Take = keyof typeof timeline.takes;
/** Seconds a to b of a take. `to` moves the view during `move` seconds (from the start of the shot). */
export type Shot = { take: Take; a: number; b: number; view: View; to?: View; move?: [number, number]; mute?: boolean };
export const seconds = (shots: Shot[]) => shots.reduce((s, x) => s + x.b - x.a, 0);
export const frames = (s: number) => Math.round(s * FPS);

type Heard = { at: number; len: number; who: string; text: string; file: string };
/** Everything heard in these shots, in seconds from the first one. */
export const heard = (shots: Shot[]): Heard[] => { let start = 0; const out: Heard[] = [];
  for (const s of shots) { if (!s.mute) for (const x of timeline.takes[s.take].sounds) if (x.t >= s.a - 0.05 && x.t < s.b) out.push({ at: start + x.t - s.a, len: Math.min(x.len, s.b - x.t), who: x.who, text: x.text, file: x.file }); start += s.b - s.a; }
  return out; };

const Piece = ({ shot, w, h, view }: { shot: Shot; w: number; h: number; view?: View }) => {
  const f = useCurrentFrame(); const [m0, m1] = shot.move ?? [0.3, 1.5]; const k = shot.to ? ease(f, m0 * FPS, m1 * FPS) : 0; const end = shot.to ?? shot.view;
  const [x, y, vw] = view ?? (shot.view.map((v, i) => v + (end[i]! - v) * k) as View); const s = w / vw;
  return <div style={{ position: 'absolute', inset: 0, overflow: 'hidden', width: w, height: h }}>
    <OffthreadVideo muted src={staticFile(`${shot.take}/film.mp4`)} startFrom={frames(shot.a)} style={{ position: 'absolute', width: 1920 * s, height: 1080 * s, left: -x * s, top: -y * s, maxWidth: 'none' }} />
  </div>;
};

/** Runs until a frame, and then stands still on it. */
const Still = ({ at, children }: { at: number; children: ReactNode }) => <Freeze frame={at} active={f => f > at}>{children}</Freeze>;

/** The shots one after another in a box, with their real sound. A fixed `view` follows one place, silently. */
export const Film = ({ shots, w, h, view, style, fill = 0 }: { shots: Shot[]; w: number; h: number; view?: View; style?: CSSProperties; /** Seconds to fill: the last picture stands still until then. */ fill?: number }) => {
  let at = 0; const rest = Math.max(0, fill - seconds(shots));
  return <div style={{ position: 'relative', width: w, height: h, overflow: 'hidden', borderRadius: 18, background: '#0b1026', ...style }}>
    {shots.map((s, i) => { const from = frames(at); at += s.b - s.a; const len = frames(at) - from, more = i === shots.length - 1 ? frames(rest) : 0, piece = <Piece shot={s} w={w} h={h} view={view} />; return <Sequence key={i} from={from} durationInFrames={len + more} layout="none">{more ? <Still at={len - 1}>{piece}</Still> : piece}</Sequence>; })}
    {view ? null : heard(shots).map((x, i) => <Sequence key={`s${i}`} from={frames(x.at)} durationInFrames={Math.max(1, frames(x.len))} layout="none"><Audio src={staticFile(x.file)} /></Sequence>)}
  </div>;
};

/** What is being said, by whom. */
export const Subtitles = ({ shots, size, style }: { shots: Shot[]; size: number; style?: CSSProperties }) => {
  const t = useCurrentFrame() / FPS; const all = heard(shots); const now = [...all].reverse().find(x => t >= x.at - 0.05 && t < x.at + x.len + 0.35);
  if (!now) return null; const person = now.who === 'person';
  return <div style={{ fontSize: size, lineHeight: 1.3, fontWeight: 600, background: person ? '#ffffff' : '#1d2c60', color: person ? '#141c38' : C.text, border: `3px solid ${person ? '#fff' : C.blue}`, borderRadius: size * 0.6, padding: `${size * 0.42}px ${size * 0.7}px`, textWrap: 'balance', ...style }}>
    <span style={{ fontSize: size * 0.62, fontWeight: 700, color: person ? '#4c5a8a' : C.blue, display: 'block' }}>{person ? 'Person' : now.who === 'reader' ? 'Orca, a screen reader: its real words' : 'Assistant'}</span>{now.text}</div>;
};

/** The two keys, while they are held. */
export const Keys = ({ shots, size, style }: { shots: Shot[]; size: number; style?: CSSProperties }) => {
  const t = useCurrentFrame() / FPS; let start = 0, down = false;
  for (const s of shots) { const at = s.a + t - start; if (t >= start && t < start + s.b - s.a) down = !s.mute && timeline.takes[s.take].keys.some(([a, b]) => at >= a! && at < b!); start += s.b - s.a; }
  if (!down) return null;
  return <div style={{ display: 'flex', gap: size * 0.25, alignItems: 'center', ...style }}>{['F', 'J'].map(k => <div key={k} style={{ width: size, height: size, borderRadius: size * 0.2, background: C.amber, color: '#2a1d00', fontSize: size * 0.5, fontWeight: 800, display: 'grid', placeItems: 'center', position: 'relative' }}>{k}<div style={{ position: 'absolute', bottom: size * 0.14, width: size * 0.26, height: size * 0.06, borderRadius: 9, background: '#2a1d00' }} /></div>)}</div>;
};

export const Pill = ({ children, size, color = C.amber, style }: { children: ReactNode; size: number; color?: string; style?: CSSProperties }) => {
  const p = usePop(); return <div style={{ display: 'inline-block', fontSize: size, fontWeight: 700, lineHeight: 1.25, color: '#10182f', background: color, borderRadius: size * 0.5, padding: `${size * 0.32}px ${size * 0.65}px`, transform: `scale(${0.85 + 0.15 * p})`, opacity: Math.min(1, p), textWrap: 'balance', ...style }}>{children}</div>; };

/** Real code or real output. A leading "+ " or "- " colours the line; `~` marks a line to point at. */
export const Code = ({ title, lines, size, style, slow = 3, times }: { title: string; lines: string[]; size: number; style?: CSSProperties; slow?: number; times?: number[] }) => {
  const f = useCurrentFrame();
  return <div style={{ background: '#0a1024', border: `2px solid ${C.line}`, borderRadius: 18, overflow: 'hidden', boxSizing: 'border-box', ...style }}>
    <div style={{ padding: `${size * 0.5}px ${size}px`, background: C.panel, color: C.grey, fontFamily: MONO, fontSize: size * 0.85 }}>{title}</div>
    <div style={{ padding: `${size * 0.8}px 0`, fontFamily: MONO, fontSize: size, lineHeight: 1.5, whiteSpace: 'pre-wrap' }}>{lines.map((l, i) => { const m = l[0] === '+' ? C.green : l[0] === '-' ? C.red : l[0] === '~' ? C.amber : l[0] === '$' ? C.blue : C.text;
      return <div key={i} style={{ padding: `0 ${size}px`, minHeight: '1.5em', color: m, background: '+-~'.includes(l[0] ?? ' ') && l ? `${m}1f` : undefined, opacity: ease(f, times?.[i] ?? 6 + i * slow, (times?.[i] ?? 6 + i * slow) + 6) }}>{l[0] === '~' ? l.slice(1) : l}</div>; })}</div></div>;
};
