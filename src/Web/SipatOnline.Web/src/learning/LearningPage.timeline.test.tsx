import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import { recordRange } from '@/test/learningApiDouble';
import { lesson, playableCourse, longLesson, atTime, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('@/api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
  it('only lets the timeline go as far as what was already watched', async () => {
    const { video } = await playableCourse([{ ...lesson, lastPlaybackPositionMilliseconds: 12000 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    const timeline = screen.getByRole('slider', { name: 'Posição do vídeo' });
    // the player moves to where the participant stopped as the video loads; on a slow machine the bar follows a moment later
    await waitFor(() => expect(timeline).toHaveAttribute('aria-valuetext', '0:12 de 1:00'));
    fireEvent.keyDown(timeline, { key: 'ArrowRight' });
    expect(video.currentTime).toBe(12);
    expect(screen.getByText(/não é possível avançar além do que já assistiu/)).toBeVisible();
    fireEvent.keyDown(timeline, { key: 'ArrowLeft' });
    expect(video.currentTime).toBe(7);
    fireEvent.keyDown(timeline, { key: 'End' });
    expect(video.currentTime).toBe(12);
  });

  it('sends the viewer back when they try to skip ahead of what was watched', async () => {
    const { video } = await playableCourse([{ ...lesson, lastPlaybackPositionMilliseconds: 2400 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    video.currentTime = 40;
    fireEvent.seeking(video);
    expect(video.currentTime).toBe(2.4);
    expect(await screen.findByText(/não é possível avançar/i)).toBeVisible();

    video.currentTime = 1;
    fireEvent.seeking(video);
    expect(video.currentTime).toBe(1);
  });

  it('lets a finished lesson be reviewed freely', async () => {
    const { video } = await playableCourse([{ ...lesson, isCompleted: true, lastPlaybackPositionMilliseconds: 0 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    video.currentTime = 40;
    fireEvent.seeking(video);
    expect(video.currentTime).toBe(40);
  });

  it('starts a new range after a jump of more than five seconds, saving the stretch before it', async () => {
    const { video } = await playableCourse(longLesson);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 3); fireEvent.timeUpdate(video);
    atTime(video, 9.5); fireEvent.timeUpdate(video);
    atTime(video, 10); fireEvent.timeUpdate(video);
    fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 9500, 10000, expect.any(Number)));
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 3000, 3000);
    const ranges = recordRange.mock.calls.map(call => [call[3], call[4]]);
    expect(ranges.some(([start, end]) => start === 0 && end >= 9500)).toBe(false);
  });

  it('starts a new range when time goes backwards', async () => {
    const { video } = await playableCourse(longLesson);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 4); fireEvent.timeUpdate(video);
    atTime(video, 2); fireEvent.timeUpdate(video);
    atTime(video, 3); fireEvent.timeUpdate(video);
    fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 2000, 3000, expect.any(Number)));
  });

  it('stops a drag on the timeline at what was already watched', async () => {
    const { video, container } = await playableCourse([{ ...longLesson[0], lastPlaybackPositionMilliseconds: 12000 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    fireEvent.loadedMetadata(video);
    const timeline = screen.getByRole('slider', { name: 'Posição do vídeo' });
    // until the bar knows how long the video is, a touch on it is ignored: on a slow machine it follows a moment later
    await waitFor(() => expect(timeline).toHaveAttribute('aria-valuetext', '0:12 de 1:00'));
    const track = container.querySelector('.sipat-scrubber-track') as HTMLElement;
    track.getBoundingClientRect = () => ({ left: 0, width: 100, right: 100, top: 0, bottom: 10, height: 10, x: 0, y: 0, toJSON: () => ({}) });
    // jsdom has no PointerEvent: without it clientX would be lost
    Object.defineProperty(window, 'PointerEvent', { configurable: true, writable: true, value: class extends MouseEvent {} });
    try {
      fireEvent.pointerDown(timeline, { clientX: 90, button: 0 });
    } finally { Reflect.deleteProperty(window, 'PointerEvent'); }
    expect(video.currentTime).toBe(12);
    expect(await screen.findByText(/não é possível avançar/)).toBeVisible();
  });
});
