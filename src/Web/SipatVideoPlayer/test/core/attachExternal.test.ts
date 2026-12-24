import { afterEach, describe, expect, it, vi } from 'vitest';
import { createExternalTracker } from '../../src/core/attachExternal';
import type { PlayerEvent } from '../../src/core/events';

/** A YouTube or Vimeo video of 600 seconds that has to be watched in order, and what its tracker tells the page. */
function scene() {
  const events: PlayerEvent[] = [];
  const control = { seek: vi.fn(), setRate: vi.fn(), play: vi.fn(), pause: vi.fn(), destroy: vi.fn() };
  const tracker = createExternalTracker({
    rules: { watchInOrder: true },
    onEvent: event => { events.push(event); if (event.type === 'save') return Promise.resolve(true); },
  });
  tracker.connect(control);
  tracker.callbacks.ready(600);
  tracker.callbacks.play(0);
  return { control, tracker, events, saves: () => events.filter(event => event.type === 'save').map(event => event.reason), told: (type: PlayerEvent['type']) => events.some(event => event.type === type) };
}

const trackers: { detach(): void }[] = [];
const open = () => { const made = scene(); trackers.push(made.tracker); return made; };
afterEach(() => { trackers.splice(0).forEach(tracker => tracker.detach()); });

describe('createExternalTracker', () => {
  it('sends back a bar dragged to the end, and nothing ended', async () => {
    const { control, tracker, saves, told } = open();
    tracker.callbacks.time(1.5);
    tracker.callbacks.ended(600);
    await Promise.resolve();
    expect(control.seek).toHaveBeenCalledWith(1.5);
    expect(told('seekBlocked')).toBe(true);
    expect(told('ended')).toBe(false);
    expect(saves()).not.toContain('ended');
  });

  it('saves the end of a video watched to it, and says so', async () => {
    const { tracker, saves, told } = open();
    for (let second = 1.5; second < 600; second += 1.5) tracker.callbacks.time(second);
    tracker.callbacks.ended(600);
    await vi.waitFor(() => expect(told('ended')).toBe(true));
    expect(saves()).toContain('ended');
    expect(told('seekBlocked')).toBe(false);
  });
});
