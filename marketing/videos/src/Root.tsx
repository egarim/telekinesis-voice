import { Composition } from 'remotion';
import { Entry, entrySeconds, Long, longSeconds, shorts, shortSeconds, Upright, type ShortName } from './Films';
import { FPS, frames } from './kit';
export const Root = () => <>
  <Composition id="entry" component={Entry} width={1920} height={1080} fps={FPS} durationInFrames={frames(entrySeconds)} />
  <Composition id="long" component={Long} width={1920} height={1080} fps={FPS} durationInFrames={frames(longSeconds)} defaultProps={{ camera: false }} />
  <Composition id="long-camera" component={Long} width={1920} height={1080} fps={FPS} durationInFrames={frames(longSeconds)} defaultProps={{ camera: true }} />
  {(Object.keys(shorts) as ShortName[]).map(name => <Composition key={name} id={`short-${name}`} component={Upright} width={1080} height={1920} fps={FPS} durationInFrames={frames(shortSeconds(name))} defaultProps={{ name }} />)}
</>;
