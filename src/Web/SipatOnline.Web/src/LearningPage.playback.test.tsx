import { describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { getAssignedTrack, listAssignedTracks, startPlayback, recordRange } from '@/test/learningApiDouble';
import { trackCard, lesson, renderAt, playableCourse, prepareLearningPageTests } from '@/test/learningPageScene';

vi.mock('./api', async () => (await import('@/test/learningApiDouble')).learningApi());

prepareLearningPageTests();

describe('learning experience', () => {
  it('restores the saved position and keeps the player locked at normal speed', async () => {
    const { video } = await playableCourse([{ ...lesson, lastPlaybackPositionMilliseconds: 2400 }]);
    Object.defineProperty(video, 'duration', { configurable: true, value: 5 });
    fireEvent.loadedMetadata(video);
    expect(video.currentTime).toBe(2.4);
    // our own bar replaces the browser controls, so no native speed menu or seek bar is offered
    expect(video).not.toHaveAttribute('controls');
    expect(video).toHaveAttribute('playsinline');
    expect(screen.queryByLabelText('Velocidade de reprodução')).not.toBeInTheDocument();
    expect(screen.getByRole('slider', { name: 'Posição do vídeo' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tela cheia' })).toBeInTheDocument();
    video.playbackRate = 2;
    fireEvent.rateChange(video);
    expect(video.playbackRate).toBe(1);
    expect(recordRange).not.toHaveBeenCalled();
  });

  it('stops an expired playback session and requests an explicit retry', async () => {
    const { video } = await playableCourse();
    startPlayback.mockResolvedValue({
      url: 'https://media.example.test/expired.mp4', sessionId: 'expired', expiresAt: '2000-01-01T00:00:00Z',
    });
    fireEvent.error(video);
    await userEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    const expired = document.querySelector('video')!;
    fireEvent.playing(expired);
    expect(await screen.findByRole('alert')).toHaveTextContent('Sua sessão de vídeo expirou');
    expect(document.querySelector('video')).not.toBeInTheDocument();
    expect(recordRange).not.toHaveBeenCalled();
  });
  it('retries a failed media download with a fresh playback session', async () => {
    const user = userEvent.setup();
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValue({ track: trackCard, lessons: [lesson] });
    startPlayback.mockResolvedValue({
      url: 'https://media.example.test/first.mp4', sessionId: 'session-1', isDevelopmentDemo: false,
    });
    const { container } = renderAt('/learning/tracks/track-1');
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/first.mp4'));
    fireEvent.error(container.querySelector('video')!);
    expect(await screen.findByRole('alert')).toHaveTextContent('Não foi possível carregar o vídeo.');
    expect(container.querySelector('video')).not.toBeInTheDocument();
    startPlayback.mockResolvedValue({
      url: 'https://media.example.test/renewed.mp4', sessionId: 'session-2', isDevelopmentDemo: false,
    });
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/renewed.mp4'));
    expect(startPlayback).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('renders the native player and playback speed selector from a real session response', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({
      track: trackCard,
      lessons: [lesson],
    });
    startPlayback.mockResolvedValueOnce({
      url: 'https://media.example.test/session/video.mp4',
      contentType: 'video/mp4',
      expiresAt: '2099-01-01T00:00:00Z',
      sessionId: 'session-1',
      isDevelopmentDemo: true,
    });

    const { container } = renderAt('/learning/tracks/track-1');

    expect(await screen.findByRole('heading', { name: 'Identificação de riscos' })).toBeVisible();
    expect(await screen.findByText(/não comprova participação oficial/i)).toBeVisible();
    expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/session/video.mp4');

    expect(screen.queryByLabelText('Velocidade de reprodução')).not.toBeInTheDocument();
    expect(startPlayback).toHaveBeenCalledWith('track-1', 'lesson-1');
  });

  it('passes both renditions of the session to the player', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({ track: trackCard, lessons: [lesson] });
    startPlayback.mockResolvedValueOnce({
      url: 'https://media.example.test/session/720.mp4',
      sources: [
        { url: 'https://media.example.test/session/720.mp4', quality: '720p' },
        { url: 'https://media.example.test/session/480.mp4', quality: '480p' },
      ],
      contentType: 'video/mp4',
      expiresAt: '2099-01-01T00:00:00Z',
      sessionId: 'session-1',
      isDevelopmentDemo: false,
    });
    localStorage.setItem('sipat-player-quality', '480p');
    try {
      const { container } = renderAt('/learning/tracks/track-1');
      expect(await screen.findByRole('heading', { name: 'Identificação de riscos' })).toBeVisible();
      await screen.findByRole('button', { name: 'Qualidade: 480p' });
      expect(container.querySelector('video')).toHaveAttribute('src', 'https://media.example.test/session/480.mp4');
    } finally {
      localStorage.removeItem('sipat-player-quality');
    }
  });

  it('does not present a player when the provider cannot create a session', async () => {
    listAssignedTracks.mockResolvedValue([trackCard]);
    getAssignedTrack.mockResolvedValueOnce({ track: trackCard, lessons: [lesson] });
    startPlayback.mockRejectedValueOnce(new Error('A reprodução não está configurada.'));

    const { container } = renderAt('/learning/tracks/track-1');

    expect(await screen.findByRole('heading', { name: 'Vídeo indisponível' })).toBeVisible();
    expect(container.querySelector('video')).not.toBeInTheDocument();
    expect(screen.getByText('A reprodução não está configurada.')).toBeVisible();
  });
});
