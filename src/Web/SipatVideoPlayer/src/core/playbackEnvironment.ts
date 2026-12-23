// The device and the connection a playback happens on.

import type { PlaybackDevice, PlaybackEnvironment } from './qualityTypes';

const MAX_DOWNLINK = 10_000;
const MAX_TZ = 840;
const CONNECTION_TYPES = ['slow-2g', '2g', '3g', '4g'] as const;

export function detectDevice(
  screenWidth: number,
  screenHeight: number,
  touch: boolean,
): PlaybackDevice {
  const min = Math.min(screenWidth, screenHeight);
  if (touch && min < 600) return 'phone';
  if (touch && min < 1100) return 'tablet';
  return 'desktop';
}

export function readPlaybackEnvironment(): PlaybackEnvironment {
  const connection = (
    typeof navigator !== 'undefined'
      ? (navigator as unknown as { connection?: { effectiveType?: unknown; downlink?: unknown } })
          .connection
      : undefined
  );
  const type = connection?.effectiveType;
  const connectionType = (CONNECTION_TYPES as readonly unknown[]).includes(type)
    ? (type as PlaybackEnvironment['connectionType'])
    : null;
  const rawDownlink = connection?.downlink;
  const downlinkMbps =
    typeof rawDownlink === 'number' && Number.isFinite(rawDownlink)
      ? Math.min(MAX_DOWNLINK, Math.max(0, rawDownlink))
      : null;

  const touch =
    (typeof navigator !== 'undefined' && navigator.maxTouchPoints > 0) ||
    (typeof window !== 'undefined' && 'ontouchstart' in window);
  const width = typeof window !== 'undefined' ? window.screen?.width ?? 0 : 0;
  const height = typeof window !== 'undefined' ? window.screen?.height ?? 0 : 0;

  const offset = -new Date().getTimezoneOffset();
  return {
    connectionType,
    downlinkMbps,
    device: detectDevice(width, height, touch),
    timezoneOffsetMinutes: Math.min(MAX_TZ, Math.max(-MAX_TZ, Math.round(offset))),
  };
}

export function safeEnvironment(): PlaybackEnvironment {
  try {
    return readPlaybackEnvironment();
  } catch {
    return { connectionType: null, downlinkMbps: null, device: 'desktop', timezoneOffsetMinutes: 0 };
  }
}
