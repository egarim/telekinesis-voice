// What each film shows. Times are seconds in a take; the waits between them are cut, nothing is sped up.
import { AbsoluteFill, Audio, Sequence, staticFile, useCurrentFrame } from 'remotion';
import type { ReactNode } from 'react';
import timeline from './timeline.json';
import { Back, C, Code, ease, Film, FPS, frames, heard, Keys, MONO, Pill, seconds, Subtitles, TAGLINE, usePop, type Shot, type View } from './kit';

const ALL: View = [0, 0, 1920], MASCOT: View = [1650, 838, 204];
type Name = keyof typeof timeline.narration;
const spoken = (n: Name) => timeline.narration[n].len;

// ---- Pieces of the story ----
const mom = (v: View, to?: View): Shot[] => [{ take: 'mail', a: 1.4, b: 6.2, view: v }, { take: 'mail', a: 11.2, b: 19.2, view: v, to }];
const reply = (v: View): Shot[] => [{ take: 'mail', a: 20.0, b: 26.7, view: v }, { take: 'mail', a: 29.1, b: 36.2, view: v }];
const send = (v: View): Shot[] => [{ take: 'mail', a: 37.2, b: 40.8, view: v }, { take: 'mail', a: 43.9, b: 51.4, view: v }, { take: 'mail', a: 52.3, b: 54.9, view: v }, { take: 'mail', a: 56.0, b: 59.0, view: v }];
const xray = (v: View, to?: View, end = 78.6): Shot[] => [{ take: 'mail', a: 60.0, b: 63.6, view: v }, { take: 'mail', a: 71.6, b: end, view: v, to, move: [3, 5] }];
const agent = (v: View, mute = true): Shot[] => [{ take: 'agent', a: 18.0, b: 19.8, view: v, mute }, { take: 'agent', a: 22.2, b: 23.8, view: v, mute }, { take: 'agent', a: 26.4, b: 28.0, view: v, mute }, { take: 'agent', a: 31.6, b: 33.6, view: v, mute }, { take: 'agent', a: 37.6, b: 41.5, view: v, mute }];
const photo = (v: View, to: View): Shot[] => [{ take: 'mail', a: 111.3, b: 115.0, view: v }, { take: 'mail', a: 117.2, b: 121.1, view: v }, { take: 'mail', a: 124.6, b: 132.9, view: v, to, move: [1.5, 3] }];

const Brand = ({ size, style }: { size: number; style?: object }) => <div style={{ fontSize: size, fontWeight: 700, color: C.grey, ...style }}>Telekinesis Voice <span style={{ color: C.blue }}>· made with Uno Platform</span></div>;

// ---- The entry: only the app, under 90 seconds ----
const E = { mom: mom(ALL), reply: reply(ALL), send: send(ALL), agent: agent(ALL), xray: xray(ALL), photo: photo(ALL, ALL), end: [{ take: 'mail', a: 135.7, b: 138.8, view: ALL }, { take: 'mail', a: 141.0, b: 144.9, view: ALL }] as Shot[] };
const entry: Shot[] = Object.values(E).flat();
export const entrySeconds = seconds(entry);
const starts = (() => { let at = 0; return Object.fromEntries(Object.entries(E).map(([k, s]) => { const v = [at, seconds(s)] as const; at += v[1]; return [k, v]; })) as Record<keyof typeof E, readonly [number, number]>; })();
export const Entry = () => {
  const note = (k: keyof typeof E, words: ReactNode, after = 0, len?: number) => <Sequence from={frames(starts[k][0] + after)} durationInFrames={frames(len ?? starts[k][1] - after)} layout="none"><div style={{ position: 'absolute', right: 26, top: 44, width: 506, textAlign: 'center' }}><Pill size={33}>{words}</Pill></div></Sequence>;
  return <Back><Film shots={entry} w={1920} h={1080} style={{ borderRadius: 0 }} />
    <Keys shots={entry} size={92} style={{ position: 'absolute', left: 1390, top: 580 }} />
    <Subtitles shots={entry} size={36} style={{ position: 'absolute', left: 36, bottom: 22, maxWidth: 1230 }} />
    {note('mom', 'Hold two keys and talk')}{note('reply', 'It writes, then reads it back')}{note('send', 'It never sends without a yes')}
    {note('agent', <>An agent does the same, by the names on the screen</>, 0, 7)}{note('agent', <>It may not press “Confirm”. That needs a person.</>, 7)}
    {note('xray', 'X-ray: what a screen reader or an agent gets')}{note('photo', 'From the mail to the file explorer')}{note('end', <>Build it once with Uno.<br />Everyone can use it.<br />By sight, by voice,<br />or by agent.</>)}
    <div style={{ position: 'absolute', right: 14, top: 8, fontSize: 18, color: C.grey }}>Sample mail · computer voices · waits cut, nothing sped up</div>
  </Back>;
};

// ---- Upright films ----
type Short = { title: ReactNode; shots: Shot[]; narration?: [Name, number][]; notes?: [number, number, ReactNode, string?][]; extra?: ReactNode; pip?: boolean };
const app = (x = 0, y = 0, w = 913): View => [x, y, w];
const looks = (['cat', 'folder', 'toast', 'ghost'] as const).flatMap((_, i): Shot[] => { const k = timeline.takes.looks.keys[i]!, s = timeline.takes.looks.sounds[i * 2 + 1]!; const v: View = [1500, 640, 420]; return [{ take: 'looks', a: k[0]! + 0.6, b: k[1]! + 0.1, view: v }, { take: 'looks', a: s.t - 0.4, b: s.t + s.len + 0.2, view: v }]; });
const chefsBefore: Shot[] = [{ take: 'chefs-before', a: 0, b: 2, view: app(40, 50, 960), mute: true }, { take: 'chefs-before', a: 11, b: 20.2, view: app(40, 50, 960), to: app(110, 50, 960), move: [2, 7], mute: true }];
const chefsAfter: Shot[] = [{ take: 'chefs-after', a: 10.2, b: 17, view: app(40, 50, 960), mute: true }, { take: 'chefs-after', a: 30.6, b: 31.6, view: app(40, 50, 960), mute: true }, { take: 'chefs-after', a: 33.4, b: 37.2, view: app(40, 50, 960), to: app(300, 50, 960), move: [1.2, 2.4], mute: true }];
export const shorts = {
  mom: { title: <>Answer Mom.<br />No mouse needed.</>, shots: [...mom(app(360, 0), app(360, 0)), ...reply(app(360, 0)), ...send(app(360, 0))], pip: true },
  xray: { title: <>What does your app look like without a picture?</>, shots: [{ take: 'mail', a: 57, b: 60, view: app(), mute: true }, { take: 'mail', a: 70.4, b: 83, view: app(), to: app(400, 0, 913), move: [6, 9], mute: true }], narration: [['s2', 0.3]] },
  chefs: { title: <>We X-rayed a beautiful app.</>, shots: [...chefsBefore, ...chefsAfter], narration: [['s3a', 0.2], ['s3b', 11.4]], notes: [[2.5, 8.6, '6 of 11 controls have a name', C.red], [11.4, 6.4, '35 of 35', C.green], [18.1, 4, '“Hasselback Potatoes”', C.green]] },
  photo: { title: <>“Save the photo and show it to me.”</>, shots: photo(app(360, 0), app(1007, 167, 913)), pip: true },
  looks: { title: <>Be the cat.</>, shots: looks },
  no: { title: <>We let an agent use our mail. It got told no.</>, shots: ([[16.2, 21.8], [22, 23.4], [25.8, 27.2], [31.4, 33.4], [37.4, 44.3]] as const).map(([a, b]): Shot => ({ take: 'agent', a, b, view: app(300), mute: true })), narration: [['s6', 0.2]],
    notes: [[5.3, 1.6, <>press “Open message”</>, C.blue], [7.0, 1.5, <>press “Reply”</>, C.blue], [8.6, 1.8, <>write “Yes, Friday at ten is fine.”</>, C.blue], [11.2, 6, <>“Confirm send” needs a person’s yes first</>, C.red]] },
  potatoes: { title: <>We asked for “Back”.<br />We got potatoes.</>, shots: [{ take: 'chefs-after', a: 27.8, b: 31.6, view: app(300, 50, 960), to: app(120, 50, 960), move: [0.5, 3], mute: true }, { take: 'chefs-after', a: 33.4, b: 41.3, view: app(80, 50, 960), mute: true }], narration: [['s7', 0.2]], notes: [[0.3, 4, 'Replayed for the camera', C.grey], [5.6, 3.2, <>Hassel<span style={{ background: '#10182f', color: C.amber, padding: '0 8px', borderRadius: 8 }}>back</span> Potatoes</>, C.amber], [8.9, 5, 'Never the middle of a word', C.green]] },
  install: { title: <>One command to try it.</>, shots: [{ take: 'mail', a: 0, b: 2, view: [1360, 540, 560], mute: true }], narration: [['s8', 0.2]] },
} satisfies Record<string, Short>;
export type ShortName = keyof typeof shorts;
const END = 3;
export const shortSeconds = (n: ShortName) => { const s = shorts[n] as Short; return Math.max(seconds(s.shots), ...(s.narration ?? []).map(([k, at]) => at + spoken(k) + 0.5)) + END; };
const DOCTOR = ['$ dotnet tool install -g TelekinesisVoice --prerelease', '', '$ telekinesis-voice doctor', 'ok       Linux', 'ok       a desktop to show windows on', 'ok       the apps and the engine', 'ok       desktop accessibility', 'ok       a microphone', '~without  a speech service: type instead of talking', '', '$ telekinesis-voice', 'Started. Hold F and J to talk, or type.'];
const Narrated = ({ list }: { list: [Name, number][] }) => <>{list.map(([k, at]) => <Sequence key={k} from={frames(at)} layout="none"><Audio src={staticFile(`narration/${k}.wav`)} /></Sequence>)}</>;
/** The narration in words, sentence by sentence. */
const Words = ({ name, size, style }: { name: Name; size: number; style?: object }) => { const t = useCurrentFrame() / FPS; const { text, len } = timeline.narration[name];
  const parts = text.replace(/A P I/g, 'API').replace(/dot net/g, '\u2024NET').replace('Hassel, back.', 'Hassel-back.').match(/[^.?!:]+[.?!:]+(?=\s|$)/g)!.map(s => s.trim().replace('\u2024', '.')); const total = parts.reduce((s, p) => s + p.length + 8, 0); let at = 0;
  const now = parts.find(p => { const d = (p.length + 8) / total * len; at += d; return t < at; }); return now && t < len ? <div style={{ fontSize: size, lineHeight: 1.3, fontWeight: 600, textWrap: 'balance', ...style }}>{now}</div> : null; };
export const EndCard = ({ tall }: { tall?: boolean }) => { const p = usePop(), q = usePop(12); return <Back><AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', textAlign: 'center', padding: tall ? 70 : 120 }}>
  <Film shots={[{ take: 'looks', a: 28.2, b: 40, view: MASCOT, mute: true }]} view={MASCOT} w={tall ? 360 : 300} h={tall ? 360 : 300} style={{ borderRadius: '50%', border: `6px solid ${C.blue}`, transform: `scale(${p})` }} />
  <div style={{ fontSize: tall ? 78 : 76, fontWeight: 800, lineHeight: 1.12, marginTop: 50, opacity: p, textWrap: 'balance' }}>{TAGLINE[0]}</div><div style={{ fontSize: tall ? 50 : 46, fontWeight: 600, color: C.blue, marginTop: 26, opacity: q }}>{TAGLINE[1]}</div>
  <div style={{ fontFamily: MONO, fontSize: tall ? 33 : 32, color: C.grey, marginTop: 50, opacity: q }}>github.com/egarim/telekinesis-voice</div></AbsoluteFill></Back>; };
export const Upright = ({ name }: { name: ShortName }) => { const s = shorts[name] as Short, body = frames(shortSeconds(name) - END), t = useCurrentFrame(); return <Back>
  <Sequence durationInFrames={body} layout="none">
    <div style={{ position: 'absolute', left: 60, right: 60, top: 90, height: 250, display: 'grid', alignItems: 'center', textAlign: 'center' }}><div style={{ fontSize: 74, fontWeight: 800, lineHeight: 1.1, textWrap: 'balance' }}>{s.title}</div></div>
    {name === 'install' ? <Code title="Terminal" lines={DOCTOR} size={32} slow={18} style={{ position: 'absolute', left: 40, top: 370, width: 1000, height: 1000 }} /> : <Film shots={s.shots} w={1000} h={1000} style={{ position: 'absolute', left: 40, top: 370 }} />}
    <Keys shots={s.shots} size={110} style={{ position: 'absolute', left: 770, top: 1230 }} />
    {s.pip ? <Film shots={s.shots} view={MASCOT} w={230} h={230} style={{ position: 'absolute', left: 40, top: 1410, borderRadius: '50%', border: `5px solid ${C.blue}` }} /> : null}
    <Subtitles shots={s.shots} size={38} style={{ position: 'absolute', left: s.pip ? 295 : 60, right: s.pip ? 40 : 60, top: 1405 }} />
    {s.narration?.map(([k, at]) => <Sequence key={k} from={frames(at)} durationInFrames={frames(spoken(k))} layout="none"><Words name={k} size={48} style={{ position: 'absolute', left: 70, right: 70, top: 1410, textAlign: 'center' }} /></Sequence>)}
    {s.notes?.map(([at, len, words, color], i) => <Sequence key={i} from={frames(at)} durationInFrames={frames(len)} layout="none"><div style={{ position: 'absolute', left: 60, right: 60, top: 1190, textAlign: 'center' }}><Pill size={46} color={color}>{words}</Pill></div></Sequence>)}
    <Brand size={30} style={{ position: 'absolute', left: 0, right: 0, top: 1690, textAlign: 'center', opacity: ease(t, 0, 20) }} />
  </Sequence>
  {s.narration ? <Narrated list={s.narration} /> : null}
  <Sequence from={body}><EndCard tall /></Sequence></Back>; };

// ---- The long film, with a narrator, or silent with a space for a camera ----
export const CAMERA = { x: 1216, y: 689, width: 624, height: 351 };
type Chapter = { title: string; say?: Name; shots?: Shot[]; main?: ReactNode; side: ReactNode };
const W = 1096, H = 617;
const Points = ({ items }: { items: ReactNode[] }) => { const f = useCurrentFrame(); return <div style={{ display: 'grid', gap: 22 }}>{items.map((x, i) => <div key={i} style={{ fontSize: 36, fontWeight: 600, lineHeight: 1.25, borderLeft: `6px solid ${C.blue}`, paddingLeft: 24, opacity: ease(f, 15 + i * 45, 30 + i * 45) }}>{x}</div>)}</div>; };
const APP: View = [345, 0, 1025];
export const chapters: Chapter[] = [
  { title: 'Who is your app for?', say: 'n1', shots: [{ take: 'mail', a: 100, b: 104, view: APP, mute: true }, { take: 'chefs-after', a: 30.7, b: 31.6, view: [30, 40, 1380], mute: true }, { take: 'chefs-after', a: 33.4, b: 37, view: [30, 40, 1380], mute: true }, { take: 'looks', a: 26.6, b: 32.4, view: [1240, 600, 680], mute: true }], side: <Points items={['By sight', 'By voice', 'By agent']} /> },
  { title: 'Answering Mom', shots: [...mom(APP), ...reply(APP), ...send(APP)], side: <Points items={['Hold F and J, and talk', 'It reads the answer back', 'Sending always asks first']} /> },
  { title: 'The X-ray', say: 'n2', shots: [{ take: 'mail', a: 69.8, b: 83.2, view: [0, 0, 1640], to: [0, 0, 1380], move: [4, 7], mute: true }], side: <Points items={['No secret door into the app', 'Names, kinds and places', 'Read live, each time you ask']} /> },
  { title: 'One line in Uno', say: 'n3', main: <Code title="MainPage.xaml" size={30} style={{ width: W, height: H }} lines={['<Button x:Name="BackButton"', '        Content="Back"', '        Click="OnBack"', '        Style="{StaticResource TextButtonStyle}"', '~        AutomationProperties.Name="Back to inbox" />']} />, side: <Points items={['A screen reader can say it', 'A voice can ask for it', 'An agent can press it']} /> },
  { title: 'By agent', say: 'n4', shots: [{ take: 'agent', a: 17.6, b: 20.6, view: APP, mute: true }, { take: 'agent', a: 22.2, b: 24.6, view: APP, mute: true }, { take: 'agent', a: 26.2, b: 28.2, view: APP, mute: true }, { take: 'agent', a: 31.4, b: 33.8, view: APP, mute: true }, { take: 'agent', a: 37.4, b: 44.2, view: APP, mute: true }], side: <Code title="What the agent gets back" size={25} times={[156, 165, 222, 240, 330, 380, 384]} lines={['press “Reply”', '+ ok', 'write “Yes, Friday at ten is fine.”', '+ ok', 'press “Confirm send”', '- “Confirm send” needs a', '- person’s yes first']} /> },
  { title: 'Somebody else’s app', say: 'n5', shots: [{ take: 'chefs-before', a: 0, b: 4, view: [30, 40, 1380], mute: true }, { take: 'chefs-before', a: 11, b: 23.8, view: [30, 40, 1380], mute: true }], side: <Code title="telekinesis check --app Chefs" size={25} lines={['~6 of 11 controls have a name.', '5 errors, 24 warnings.', '', '- no-name: push button', '- no-name: toggle button near', '-   “Avocado Toast”', '- picture-no-name: picture near', '-   “Fresh Salad Pasta”']} /> },
  { title: 'The repair', say: 'n6', main: <Code title="Uno Chefs · HomePage.xaml" size={27} slow={8} style={{ width: W, height: H }} lines={['  <DataTemplate x:Key="HomeLargeItemTemplate">', '+   <Button Style="{StaticResource CardButtonStyle}"', '+           AutomationProperties.Name="{Binding Name}"', '+           uen:Navigation.Request="RecipeDetails"', '+           uen:Navigation.Data="{Binding}">', '      <utu:CardContentControl …', '', '  <AppBarButton uen:Navigation.Request="!Profile"', '+               AutomationProperties.Name="Profile">']} />, side: <Points items={['Check the running app', 'Warn in the build', 'A skill to repair it', 'The change is reviewed like any other']} /> },
  { title: 'Same app, same look', say: 'n7', shots: [{ take: 'chefs-after', a: 13, b: 17.4, view: [30, 40, 1380], mute: true }, { take: 'chefs-after', a: 30.6, b: 31.6, view: [30, 40, 1380], mute: true }, { take: 'chefs-after', a: 33.4, b: 36.8, view: [30, 40, 1380], mute: true }], side: <Code title="telekinesis check --app Chefs" size={25} lines={['+ 35 of 35 controls have a name.', '+ 0 errors, 4 warnings.']} /> },
  { title: 'The potato incident', say: 'n8', shots: [{ take: 'chefs-after', a: 28.4, b: 31.6, view: [30, 40, 1380], mute: true }, { take: 'chefs-after', a: 33.4, b: 41.4, view: [30, 40, 1380], mute: true }], side: <Points items={['We asked for “Back”', <>It found: Hassel<span style={{ color: C.amber }}>back</span></>, 'Now: never the middle of a word, never a page you cannot see']} /> },
  { title: 'From one app to another', say: 'n9', shots: [{ take: 'mail', a: 99, b: 111.2, view: APP, mute: true }], side: <Points items={['Save', 'Open the explorer', 'Paste the path, press Go', 'Check that it is there']} /> },
  { title: 'From one app to another', shots: photo(APP, [730, 287, 1190]), side: <Points items={['Both apps are made with Uno', 'They share no code for this: only the screen']} /> },
  { title: 'Allowed to be fun', say: 'n10', shots: [{ take: 'looks', a: 0, b: 2, view: [1240, 600, 680], mute: true }, { take: 'looks', a: 12, b: 15.4, view: [1240, 600, 680], mute: true }], side: <Points items={['Cursor, cat, ghost, folder and toast']} /> },
  { title: 'Allowed to be fun', shots: looks.map(s => ({ ...s, view: [1240, 640, 680] as View })), side: <Points items={['“Be the cat.”']} /> },
  { title: 'Try it', say: 'n11', main: <Code title="Terminal" size={27} slow={22} style={{ width: W, height: H }} lines={DOCTOR} />, side: <Points items={['Preview, Linux with X11', 'Sample mail, nothing is sent', 'Not yet tested with a screen reader', 'Talking needs your own speech key; typing does not']} /> },
];
const chapterSeconds = (c: Chapter) => Math.max(c.shots ? seconds(c.shots) : 0, c.say ? spoken(c.say) + 0.7 : 0);
export const chapterTimes = (() => { let at = 0; return chapters.map(c => { const v = [at, chapterSeconds(c)] as const; at += v[1]; return v; }); })();
const lastAt = chapterTimes.at(-1)![0] + chapterTimes.at(-1)![1];
export const longSeconds = lastAt + spoken('n12') + 2;
export const Long = ({ camera }: { camera: boolean }) => <Back>
  {chapters.map((c, i) => { const [at, len] = chapterTimes[i]!; const from = frames(at); return <Sequence key={i} from={from} durationInFrames={frames(at + len) - from} layout="none">
    <Brand size={25} style={{ position: 'absolute', left: 80, top: 38 }} />
    <div style={{ position: 'absolute', left: 80, top: 78, fontSize: 64, fontWeight: 800 }}>{c.title}</div>
    <div style={{ position: 'absolute', left: 80, top: 190 }}>{c.shots ? <Film shots={c.shots} w={W} h={H} /> : c.main}</div>
    {c.shots ? <Keys shots={c.shots} size={84} style={{ position: 'absolute', left: 980, top: 850 }} /> : null}
    <div style={{ position: 'absolute', left: 1216, top: 190, width: 624 }}>{c.side}</div>
    {c.say && !camera ? <><Narrated list={[[c.say, 0]]} /><Words name={c.say} size={40} style={{ position: 'absolute', left: 80, top: 850, width: W }} /></> : null}
    {c.shots && heard(c.shots).length ? <Subtitles shots={c.shots} size={36} style={{ position: 'absolute', left: 80, top: 838, maxWidth: 880 }} /> : null}
  </Sequence>; })}
  <Sequence durationInFrames={frames(lastAt)} layout="none">{camera
    ? <div style={{ position: 'absolute', left: CAMERA.x, top: CAMERA.y, width: CAMERA.width, height: CAMERA.height, boxSizing: 'border-box', borderRadius: 14, border: `2px solid ${C.line}`, background: '#0a1024' }} />
    : <Presenter />}</Sequence>
  {chapters.map((c, i) => { if (!c.shots || !heard(c.shots).length || c.shots[0]!.take === 'looks') return null; const [at, len] = chapterTimes[i]!; const from = frames(at); // the real assistant of this take
    return <Sequence key={`p${i}`} from={from} durationInFrames={frames(at + len) - from} layout="none"><Film shots={c.shots} view={MASCOT} w={camera ? 170 : 290} h={camera ? 170 : 290} style={{ position: 'absolute', left: camera ? 1670 : 1383, top: camera ? 495 : 730, borderRadius: '50%', border: `5px solid ${C.blue}` }} /></Sequence>; })}
  <Sequence from={frames(lastAt)}><EndCard />{camera ? null : <Narrated list={[['n12', 0.2]]} />}</Sequence>
</Back>;
/** The assistant itself keeps the narrator company: a loop of it standing by. */
const Presenter = () => <>{Array.from({ length: Math.ceil(lastAt / 1.9) }, (_, i) => <Sequence key={i} from={frames(i * 1.9)} durationInFrames={frames(1.9)} layout="none"><Film shots={[{ take: 'looks', a: 0.1, b: 2.0, view: MASCOT, mute: true }]} view={MASCOT} w={290} h={290} style={{ position: 'absolute', left: 1383, top: 730, borderRadius: '50%', border: `5px solid ${C.blue}` }} /></Sequence>)}</>;
/** The narration as people read it, not as the voice needs it. */
export const narrationText = (n: Name) => timeline.narration[n].text.replace(/A P I/g, 'API').replace(/dot net/g, '.NET').replace('Hassel, back.', 'Hassel-back.');
