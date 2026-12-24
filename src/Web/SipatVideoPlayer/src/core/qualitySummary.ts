// The report of one playback session, from what the meter knows at this moment.

import type { Delivery, FallbackReason } from './delivery';
import { safeEnvironment } from './playbackEnvironment';
import type { createPlaybackTimes } from './playbackTimes';
import { MAX_DURATION_MS, MAX_QUALITY_SWITCHES, MAX_STALL_COUNT, MAX_STARTUP_MS, clampInt } from './qualityLimits';
import type { PlaybackEnvironment, PlayerQualitySummary, QualityLabel } from './qualityTypes';
import { safeUuid } from './uuid';

interface QualitySession {
  id: string;
  environment: PlaybackEnvironment;
  /** Null before the first play: there is nothing to report. */
  startedAt: string | null;
  startupMs: number | null;
  neverStarted: boolean;
  errorKind: PlayerQualitySummary['errorKind'];
  quality: QualityLabel;
  qualitySwitches: number;
  delivery: Delivery;
  fallbackReason: FallbackReason | null;
}

export function newSession(start: {
  quality: QualityLabel;
  delivery?: Delivery;
  fallbackReason?: FallbackReason | null;
  environment?: PlaybackEnvironment;
}): QualitySession {
  return {
    environment: start.environment ?? safeEnvironment(),
    id: safeUuid(),
    startedAt: null,
    startupMs: null,
    neverStarted: false,
    errorKind: null,
    quality: start.quality,
    qualitySwitches: 0,
    delivery: start.delivery ?? 'storage',
    fallbackReason: start.fallbackReason ?? null,
  };
}

export function errorKindOf(video: HTMLVideoElement): PlayerQualitySummary['errorKind'] {
  switch (video.error?.code) {
    case 2:
      return 'network';
    case 3:
      return 'decode';
    case 4:
      return 'source';
    default:
      return 'unknown';
  }
}

export function summaryOf(session: QualitySession, times: ReturnType<typeof createPlaybackTimes>): PlayerQualitySummary {
  const { watchedMs, stallCount, stallMs } = times.totals();
  const { environment } = session;
  return {
    id: session.id,
    startedAt: session.startedAt ?? new Date().toISOString(),
    timezoneOffsetMinutes: environment.timezoneOffsetMinutes,
    startupMs: session.startupMs === null ? null : clampInt(session.startupMs, MAX_STARTUP_MS),
    neverStarted: session.neverStarted,
    stallCount: clampInt(stallCount, MAX_STALL_COUNT),
    stallMs: clampInt(stallMs, MAX_DURATION_MS),
    watchedMs: clampInt(watchedMs, MAX_DURATION_MS),
    errorKind: session.errorKind,
    quality: session.quality,
    qualitySwitches: clampInt(session.qualitySwitches, MAX_QUALITY_SWITCHES),
    connectionType: environment.connectionType,
    downlinkMbps: environment.downlinkMbps,
    device: environment.device,
    delivery: session.delivery,
    fallbackReason: session.fallbackReason,
  };
}
