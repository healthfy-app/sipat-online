import type { SourceQuality, VideoSource } from '@sipat/video-player';

/** Which versions of a library video were made, as the library tells them. */
export interface MadeVersions { hasFhd1080?: boolean; hasSd480?: boolean }

const withQuery = (address: string, pair: string) => `${address}${address.includes('?') ? '&' : '?'}${pair}`;

/**
 * The versions of a library video for the player, best first, as the server lists them for a participant's lesson:
 * the 1080p and the 480p when they were made, the 720p (the file itself) always. The player starts on the one the
 * connection carries and offers the others in its menu, so a preview shows the video as the participant gets it.
 *
 * Our own address answers with a link to the storage; with `via=server` the server hands the file over itself. Each
 * version carries that as its other way, which the player takes by itself on a network that does not reach the storage.
 */
export function videoVersions(fileUrl: string, made: MadeVersions = {}): VideoSource[] {
  const ours = fileUrl.startsWith('/api/');
  const version = (src: string, quality?: SourceQuality): VideoSource =>
    ours ? { src, quality, fallback: withQuery(src, 'via=server') } : { src, quality };
  const several = !!made.hasFhd1080 || !!made.hasSd480;
  return [
    ...(made.hasFhd1080 ? [version(withQuery(fileUrl, 'quality=1080p'), '1080p')] : []),
    version(fileUrl, several ? '720p' : undefined),
    ...(made.hasSd480 ? [version(withQuery(fileUrl, 'quality=480p'), '480p')] : []),
  ];
}
