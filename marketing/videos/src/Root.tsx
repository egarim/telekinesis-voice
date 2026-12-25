import { Composition } from 'remotion';
import { Entry, entrySeconds, shorts, shortSeconds, Upright, type ShortName } from './Films';
import { stories, storySeconds, Tale, type StoryName } from './Stories';
import { FPS, frames } from './kit';
const tale = (id: string, name: StoryName, camera: boolean, voice: boolean) => <Composition key={id} id={id} component={Tale} width={1920} height={1080} fps={FPS} durationInFrames={frames(storySeconds(name))} defaultProps={{ name, camera, voice }} />;
export const Root = () => <>
  <Composition id="entry" component={Entry} width={1920} height={1080} fps={FPS} durationInFrames={frames(entrySeconds)} />
  {(Object.keys(stories) as StoryName[]).map(n => tale(n, n, false, true))}
  {tale('long-camera', 'long', true, true)}{tale('long-own-voice', 'long', true, false)}
  {(Object.keys(shorts) as ShortName[]).map(name => <Composition key={name} id={`short-${name}`} component={Upright} width={1080} height={1920} fps={FPS} durationInFrames={frames(shortSeconds(name))} defaultProps={{ name }} />)}
</>;
