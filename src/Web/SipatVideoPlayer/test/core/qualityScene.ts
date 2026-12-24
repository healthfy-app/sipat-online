import { trackPlaybackQuality, type FlushReason, type PlaybackEnvironment, type PlayerQualitySummary } from '../../src/core/quality';

export const env: PlaybackEnvironment = {
  connectionType: '4g',
  downlinkMbps: 10,
  device: 'desktop',
  timezoneOffsetMinutes: -180,
};

export function setup() {
  const video = document.createElement('video');
  const reports: Array<{ s: PlayerQualitySummary; reason: FlushReason }> = [];
  const tracker = trackPlaybackQuality(video, {
    quality: '720p',
    environment: env,
    onReport: (s, reason) => reports.push({ s, reason }),
  });
  const fire = (name: string) => video.dispatchEvent(new Event(name));
  const last = () => reports[reports.length - 1];
  return { video, reports, tracker, fire, last };
}
