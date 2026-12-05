import { Gamepad2, Play, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import './UpNextCard.css';

const RADIUS = 22;
const CIRCUMFERENCE = 2 * Math.PI * RADIUS;

/**
 * The card over the finished video, as on Netflix: the title of what comes next in the day, a video or a game, and a
 * ring that closes while it counts down; when it closes that starts. "Assistir agora" ("Jogar agora" for a game) skips
 * the wait, "Cancelar" (or Esc) stays here.
 */
export default function UpNextCard({ title, kind = 'video', seconds = 8, onPlay, onCancel }: {
  title: string;
  /** What comes next: it names the card and picks the mark inside the ring. */
  kind?: 'video' | 'game';
  seconds?: number;
  onPlay: () => void;
  onCancel: () => void;
}) {
  const [left, setLeft] = useState(seconds);
  const playRef = useRef(onPlay);
  const cancelRef = useRef(onCancel);
  playRef.current = onPlay;
  cancelRef.current = onCancel;

  useEffect(() => {
    const endsAt = Date.now() + seconds * 1000;
    const timer = window.setInterval(() => {
      const remaining = Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
      setLeft(remaining);
      if (remaining === 0) { window.clearInterval(timer); playRef.current(); }
    }, 200);
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') cancelRef.current(); };
    window.addEventListener('keydown', onKey);
    return () => { window.clearInterval(timer); window.removeEventListener('keydown', onKey); };
  }, [seconds]);

  const game = kind === 'game';
  const what = game ? 'Próximo jogo' : 'Próximo vídeo';
  const now = game ? 'Jogar agora' : 'Assistir agora';
  return <aside aria-label={what} className="up-next" role="dialog">
    <button aria-label={`${now}: ${title}`} className="up-next-ring" onClick={onPlay} type="button">
      <svg aria-hidden="true" className="up-next-circle" viewBox="0 0 52 52">
        <circle className="up-next-track" cx="26" cy="26" r={RADIUS} />
        <circle className="up-next-progress" cx="26" cy="26" r={RADIUS}
          style={{ strokeDasharray: CIRCUMFERENCE, animationDuration: `${seconds}s`, ['--up-next-length' as string]: CIRCUMFERENCE }} />
      </svg>
      {game ? <Gamepad2 aria-hidden="true" className="up-next-game" /> : <Play aria-hidden="true" className="up-next-play" />}
    </button>
    <div className="up-next-text">
      <span className="up-next-label" aria-live="polite">{what} em {left}s</span>
      <strong className="up-next-title">{title}</strong>
      <div className="up-next-actions">
        <button className="up-next-now" onClick={onPlay} type="button">{now}</button>
        <button className="up-next-cancel" onClick={onCancel} type="button"><X aria-hidden="true" />Cancelar</button>
      </div>
    </div>
  </aside>;
}
