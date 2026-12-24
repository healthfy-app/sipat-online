import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { recordRange, sendQuality } from '@/test/learningApiDouble';
import { playableCourse, atTime, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('./api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
  it('reports video quality when the tab is hidden', async () => {
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.play(video); fireEvent.playing(video);
    atTime(video, 2);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try {
      document.dispatchEvent(new Event('visibilitychange'));
      await waitFor(() => expect(sendQuality).toHaveBeenCalledWith('track-1',
        expect.objectContaining({ playbackSessionId: 'session-lesson-1', lessonId: 'lesson-1' })));
    } finally {
      Reflect.deleteProperty(document, 'visibilityState');
    }
  });

  it('keeps playing and shows nothing when the quality report fails', async () => {
    sendQuality.mockRejectedValue(new Error('offline'));
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.play(video); fireEvent.playing(video);
    atTime(video, 2);
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    try {
      document.dispatchEvent(new Event('visibilitychange'));
      await waitFor(() => expect(sendQuality).toHaveBeenCalled());
      await waitFor(() => expect(recordRange).toHaveBeenCalled());
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    } finally {
      Reflect.deleteProperty(document, 'visibilityState');
    }
  });

  it('reports video quality before leaving through a link', async () => {
    const user = userEvent.setup();
    const { video } = await playableCourse();
    atTime(video, 0); fireEvent.play(video); fireEvent.playing(video);
    atTime(video, 2);
    await user.click(screen.getByRole('link', { name: /Seu treinamento/ }));
    await waitFor(() => expect(sendQuality).toHaveBeenCalledWith('track-1',
      expect.objectContaining({ playbackSessionId: 'session-lesson-1' })));
  });
});
