import { describe, expect, it } from 'vitest';
import { detectDevice, readPlaybackEnvironment } from '../../src/core/quality';

describe('detectDevice', () => {
  it('classifies phones, tablets and desktops', () => {
    expect(detectDevice(390, 844, true)).toBe('phone');
    expect(detectDevice(820, 1180, true)).toBe('tablet');
    expect(detectDevice(1440, 900, false)).toBe('desktop');
    expect(detectDevice(1920, 1200, true)).toBe('desktop');
  });
});

describe('readPlaybackEnvironment', () => {
  it('works without navigator.connection', () => {
    const e = readPlaybackEnvironment();
    expect(e.connectionType).toBeNull();
    expect(e.downlinkMbps).toBeNull();
    expect(e.timezoneOffsetMinutes).toBe(-new Date().getTimezoneOffset());
    expect(['phone', 'tablet', 'desktop']).toContain(e.device);
  });

  it('reads and validates navigator.connection', () => {
    Object.defineProperty(navigator, 'connection', {
      value: { effectiveType: '3g', downlink: 1.5 },
      configurable: true,
    });
    expect(readPlaybackEnvironment()).toMatchObject({ connectionType: '3g', downlinkMbps: 1.5 });
    Object.defineProperty(navigator, 'connection', {
      value: { effectiveType: 'wifi', downlink: Infinity },
      configurable: true,
    });
    expect(readPlaybackEnvironment()).toMatchObject({ connectionType: null, downlinkMbps: null });
    delete (navigator as unknown as Record<string, unknown>).connection;
  });
});
