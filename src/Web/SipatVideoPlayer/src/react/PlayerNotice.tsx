import type { ReactNode } from 'react';

/** A short notice over the top of the picture, which asks nothing of the viewer. */
export default function PlayerNotice({ icon, title, text }: { icon: ReactNode; title: string; text: string }) {
  return <div className="sipat-player-notice" role="status">
    <span aria-hidden="true" className="sipat-player-notice-icon">{icon}</span>
    <span className="sipat-player-notice-text">
      <strong>{title}</strong>
      <span>{text}</span>
    </span>
  </div>;
}
