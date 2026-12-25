import { useLayoutEffect, useRef } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import SipatVideoPlayer from '../../src/react/SipatVideoPlayer';
import { holdServer, liftServerHold, resetDelivery } from '../../src/core/delivery';
import type { PlayerEventHandler } from '../../src/core/events';

afterEach(() => { cleanup(); resetDelivery(); });

function prepare(container: HTMLElement) {
  const video = container.querySelector('video')!;
  const define = (name: string, value: unknown) => Object.defineProperty(video, name, { configurable: true, writable: true, value });
  define('duration', 60); define('currentTime', 5); define('paused', true); define('seeking', false);
  video.pause = vi.fn(() => { define('paused', true); });
  video.play = vi.fn(() => { define('paused', false); return Promise.resolve(); });
  act(() => { video.dispatchEvent(new Event('durationchange')); });
  return { video, define };
}

describe('SipatVideoPlayer', () => {
  it('renders our controls over the video with the title as its label', () => {
    const { container } = render(<SipatVideoPlayer sources={[{ src: '/a.mp4' }]} title="Aula 1" />);
    const video = screen.getByLabelText('Aula 1');
    expect(video).toBe(container.querySelector('video'));
    expect(video).toHaveAttribute('slot', 'media');
    expect(video).not.toHaveAttribute('controls');
    expect(video).toHaveAttribute('src', '/a.mp4');
    expect(screen.getByRole('slider', { name: 'Posição do vídeo' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Tela cheia' })).toBeInTheDocument();
  });

  it('shows the activity over the paused video at its checkpoint and resumes when it closes', () => {
    const checkpoints = [{ id: 'a', seconds: 5, title: 'Quiz', done: false }];
    const { container, rerender } = render(<SipatVideoPlayer checkpoints={checkpoints} sources={[{ src: '/a.mp4' }]} title="Aula" />);
    const { video, define } = prepare(container);
    define('paused', false); define('currentTime', 5.2);
    act(() => { video.dispatchEvent(new Event('timeupdate')); });
    expect(video.pause).toHaveBeenCalledOnce();

    rerender(<SipatVideoPlayer activity={<p>Jogo aberto</p>} checkpoints={checkpoints} sources={[{ src: '/a.mp4' }]} title="Aula" />);
    expect(screen.getByText('Jogo aberto')).toBeVisible();
    expect(video.play).not.toHaveBeenCalled();

    rerender(<SipatVideoPlayer activity={null} checkpoints={checkpoints} sources={[{ src: '/a.mp4' }]} title="Aula" />);
    expect(screen.queryByText('Jogo aberto')).not.toBeInTheDocument();
    expect(video.play).toHaveBeenCalled();
  });

  it('offers a retry when the video fails to load', () => {
    const { container } = render(<SipatVideoPlayer sources={[{ src: '/a.mp4' }]} title="Aula" />);
    const { video } = prepare(container);
    video.load = vi.fn();
    act(() => { video.dispatchEvent(new Event('loadedmetadata')); video.dispatchEvent(new Event('error')); });
    expect(screen.getByText('Não foi possível carregar o vídeo. Verifique sua conexão e tente novamente.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Tentar de novo' }));
    expect(video.load).toHaveBeenCalledOnce();
    expect(screen.queryByText(/Não foi possível carregar/)).not.toBeInTheDocument();
    // the browser starts the file over: it goes on from where it stopped
    video.currentTime = 0;
    act(() => { video.dispatchEvent(new Event('loadedmetadata')); });
    expect(video.currentTime).toBe(5);
  });

  it('asks the file through our server from the start when the tab already found the storage out of reach', () => {
    const sources = [{ src: 'https://storage.test/a.mp4', fallback: '/api/media?via=server' }];
    const first = render(<SipatVideoPlayer sources={sources} title="Aula" />);
    expect(first.container.querySelector('video')).toHaveAttribute('src', 'https://storage.test/a.mp4');
    first.unmount();

    holdServer('probe');
    const held = render(<SipatVideoPlayer sources={sources} title="Aula" />);
    expect(held.container.querySelector('video')).toHaveAttribute('src', '/api/media?via=server');
    held.unmount();

    // a source with no other way is asked where it is
    const plain = render(<SipatVideoPlayer sources={[{ src: 'https://storage.test/a.mp4' }]} title="Aula" />);
    expect(plain.container.querySelector('video')).toHaveAttribute('src', 'https://storage.test/a.mp4');
    plain.unmount();

    // with several versions and the quality left to the player, through the server it is the 720p, not the 1080p
    localStorage.removeItem('sipat-player-quality');
    const versions = [
      { src: 'https://storage.test/1080.mp4', quality: '1080p' as const, fallback: '/api/media?quality=1080p&via=server' },
      { src: 'https://storage.test/720.mp4', quality: '720p' as const, fallback: '/api/media?via=server' },
    ];
    const lighter = render(<SipatVideoPlayer sources={versions} title="Aula" />);
    expect(lighter.container.querySelector('video')).toHaveAttribute('src', '/api/media?via=server');
    lighter.unmount();
    liftServerHold();
    // on a computer; the test browser has no screen size, which reads as a phone
    vi.stubGlobal('screen', { width: 1920, height: 1200 });
    const usual = render(<SipatVideoPlayer sources={versions} title="Aula" />);
    expect(usual.container.querySelector('video')).toHaveAttribute('src', 'https://storage.test/1080.mp4');
    vi.unstubAllGlobals();
  });

  it('starts in 720p on a phone, unless the viewer picked the 1080p', () => {
    localStorage.removeItem('sipat-player-quality');
    vi.stubGlobal('screen', { width: 390, height: 844 });
    vi.stubGlobal('navigator', { maxTouchPoints: 5, userAgent: navigator.userAgent, onLine: true });
    const versions = [{ src: '/1080.mp4', quality: '1080p' as const }, { src: '/720.mp4', quality: '720p' as const }];
    try {
      const automatic = render(<SipatVideoPlayer sources={versions} title="Aula" />);
      expect(automatic.container.querySelector('video')).toHaveAttribute('src', '/720.mp4');
      automatic.unmount();
      localStorage.setItem('sipat-player-quality', '1080p');
      const picked = render(<SipatVideoPlayer sources={versions} title="Aula" />);
      expect(picked.container.querySelector('video')).toHaveAttribute('src', '/1080.mp4');
    } finally {
      localStorage.removeItem('sipat-player-quality');
      vi.unstubAllGlobals();
    }
  });

  it('shows no error when the storage fails and the server can still answer, and shows it when both failed', () => {
    resetDelivery(() => Promise.resolve(true));
    const onEvent = vi.fn();
    const { container } = render(<SipatVideoPlayer onEvent={onEvent} sources={[{ src: 'https://storage.test/a.mp4', fallback: '/api/media?via=server' }]} title="Aula" />);
    const { video } = prepare(container);
    Object.defineProperty(video, 'error', { configurable: true, value: { code: 2 } });
    act(() => { video.dispatchEvent(new Event('error')); });
    expect(screen.queryByText(/Não foi possível carregar/)).not.toBeInTheDocument();
    expect(video.src).toBe(`${location.origin}/api/media?via=server`);
    expect(onEvent).toHaveBeenCalledWith({ type: 'delivery', delivery: 'server', reason: 'error' });
    expect(onEvent).not.toHaveBeenCalledWith(expect.objectContaining({ type: 'error' }));

    act(() => { video.dispatchEvent(new Event('error')); });
    expect(screen.getByText('Não foi possível carregar o vídeo. Verifique sua conexão e tente novamente.')).toBeInTheDocument();
    expect(onEvent).toHaveBeenCalledWith({ type: 'error', kind: 'network' });
  });

  it('listens to the video as soon as it is on the page', () => {
    // a parent's layout effect runs right after the commit, before any passive effect
    function Page({ onEvent }: { onEvent: PlayerEventHandler }) {
      const videoRef = useRef<HTMLVideoElement | null>(null);
      useLayoutEffect(() => { videoRef.current?.dispatchEvent(new Event('playing')); }, []);
      return <SipatVideoPlayer onEvent={onEvent} sources={[{ src: '/a.mp4' }]} title="Aula" videoRef={videoRef} />;
    }
    const onEvent = vi.fn();
    render(<Page onEvent={onEvent} />);
    expect(onEvent).toHaveBeenCalledWith({ type: 'playing' });
  });

  it('stops the End key at what was already watched', () => {
    const { container } = render(<SipatVideoPlayer furthest={10} rules={{ watchInOrder: true }} sources={[{ src: '/a.mp4' }]} title="Aula" />);
    const { video } = prepare(container);
    const slider = screen.getByRole('slider');
    slider.focus();
    fireEvent.keyDown(slider, { key: 'End' });
    expect(video.currentTime).toBe(10);
  });
});
