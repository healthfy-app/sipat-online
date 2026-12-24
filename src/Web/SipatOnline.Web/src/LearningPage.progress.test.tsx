import { describe, expect, it, vi } from 'vitest';
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { getAssignedTrack, listAssignedTracks, startPlayback, savePosition, recordRange } from '@/test/learningApiDouble';
import { trackCard, lesson, renderAt, progress, playableCourse, longLesson, atTime, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('./api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
  it('advances to the next lesson only after the backend confirms completion', async () => {
    const secondLesson = { ...lesson, id: 'lesson-2', title: 'Próximos passos', position: 2 };
    const { video, container } = await playableCourse([lesson, secondLesson]);
    recordRange.mockResolvedValue(progress(5000, 90));
    atTime(video, 0);
    fireEvent.playing(video);
    atTime(video, 5);
    fireEvent.ended(video);

    // the finished video shows the countdown to the next one; "Assistir agora" skips the wait
    const upNext = await screen.findByRole('dialog', { name: 'Próximo vídeo' });
    expect(within(upNext).getByText('Próximos passos')).toBeVisible();
    fireEvent.click(within(upNext).getByRole('button', { name: 'Assistir agora' }));
    await waitFor(() => expect(container.querySelector('video'))
      .toHaveAttribute('src', 'https://media.example.test/lesson-2.mp4'));
    expect(screen.getByRole('heading', { name: 'Próximos passos' })).toBeVisible();
    expect(screen.queryByRole('button', { name: /Marcar como concluída/ })).not.toBeInTheDocument();
  });

  it('waits for pending progress and the final range before changing lessons', async () => {
    const user = userEvent.setup();
    const { video, container } = await playableCourse([lesson, { ...lesson, id: 'lesson-2', title: 'Segunda aula', position: 2 }]);
    let finish!: (value: ReturnType<typeof progress>) => void;
    recordRange.mockImplementationOnce(() => new Promise(resolve => { finish = resolve; }));
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 2000, 2000);
    atTime(video, 3.9); fireEvent.ended(video);
    await user.click(screen.getByRole('button', { name: 'Próximo' }));
    expect(startPlayback).toHaveBeenCalledTimes(1);
    expect(screen.getByRole('button', { name: 'Próximo' })).toBeDisabled();
    finish(progress(2000));
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/lesson-2.mp4'));
    expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 3900, 3900);
    const secondVideo = container.querySelector('video')!;
    atTime(secondVideo, 0); fireEvent.playing(secondVideo);
    atTime(secondVideo, 1); fireEvent.pause(secondVideo);
    await waitFor(() => expect(recordRange).toHaveBeenLastCalledWith('track-1', 'lesson-2', 'session-lesson-2', 0, 1000, 1000));
  });

  it('saves watched coverage before rewinding, and the new place goes with the next save', async () => {
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 4); fireEvent.timeUpdate(video);
    atTime(video, 1); fireEvent.seeking(video); fireEvent.seeked(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 4000, 4000));
    expect(savePosition).not.toHaveBeenCalled();
    fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenLastCalledWith('track-1', 'lesson-1', 'session-lesson-1', 1000, 2000, 2000));
  });

  it('persists the final subsecond range rather than losing the end of a lesson', async () => {
    const { video } = await playableCourse();
    recordRange.mockResolvedValue(progress(5000, 100));
    atTime(video, 4.7); fireEvent.playing(video);
    atTime(video, 5); fireEvent.ended(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 4700, 5000, 5000));
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' })).toHaveAttribute('aria-valuenow', '100');
  });

  it('clamps the final playback range to the configured duration', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({ track: trackCard, lessons: [lesson] });
    startPlayback.mockResolvedValueOnce({
      url: 'https://media.example.test/session/video.mp4',
      contentType: 'video/mp4',
      expiresAt: '2099-01-01T00:00:00Z',
      sessionId: 'session-1',
      isDevelopmentDemo: true,
    });
    recordRange.mockResolvedValueOnce({
      lessonId: 'lesson-1',
      lastPlaybackPositionMilliseconds: 5000,
      durationMilliseconds: 5000,
      watchedPercentage: 100,
      isCompleted: true,
      firstStartedAt: '2026-11-02T13:00:00Z',
      lastAccessedAt: '2026-11-02T13:01:00Z',
      completedAt: '2026-11-02T13:01:00Z',
    });

    const { container } = renderAt('/learning/tracks/track-1');
    await screen.findByText(/não comprova participação oficial/i);
    const video = container.querySelector('video');
    if (!video) {
      throw new Error('The playback session did not render a video element.');
    }

    Object.defineProperty(video, 'currentTime', { configurable: true, writable: true, value: 0 });
    fireEvent.playing(video);
    Object.defineProperty(video, 'currentTime', { configurable: true, writable: true, value: 5.055 });
    fireEvent.ended(video);

    await waitFor(() => expect(recordRange).toHaveBeenCalledWith(
      'track-1',
      'lesson-1',
      'session-1',
      0,
      5000,
      5000,
    ));
    expect(screen.getByRole('progressbar', { name: 'Progresso do dia' }))
      .toHaveAttribute('aria-valuenow', '100');
  });

  it('saves the watched range when the tab is hidden', async () => {
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try {
      document.dispatchEvent(new Event('visibilitychange'));
      await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 2000, expect.any(Number)));
    } finally {
      Reflect.deleteProperty(document, 'visibilityState');
    }
  });

  it('saves by itself only at the milestones, once 30 seconds are new', async () => {
    const { video } = await playableCourse(longLesson);
    Object.defineProperty(video, 'duration', { configurable: true, value: 60 });
    atTime(video, 0); fireEvent.playing(video);
    for (let second = 1; second <= 29; second += 1) { atTime(video, second); fireEvent.timeUpdate(video); }
    // a quarter of the video passed with 15 seconds new: it waits for more
    expect(recordRange).not.toHaveBeenCalled();
    atTime(video, 30); fireEvent.timeUpdate(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 30000, 30000));
    expect(recordRange).toHaveBeenCalledTimes(1);
  });

  it('saves when the video is paused, and a seek alone sends nothing', async () => {
    const { video } = await playableCourse(longLesson);
    atTime(video, 0); fireEvent.playing(video);
    atTime(video, 2); fireEvent.pause(video);
    await waitFor(() => expect(recordRange).toHaveBeenCalledWith('track-1', 'lesson-1', 'session-lesson-1', 0, 2000, expect.any(Number)));
    atTime(video, 1); fireEvent.seeking(video); fireEvent.seeked(video);
    await act(async () => {});
    expect(recordRange).toHaveBeenCalledTimes(1);
    expect(savePosition).not.toHaveBeenCalled();
  });
});
