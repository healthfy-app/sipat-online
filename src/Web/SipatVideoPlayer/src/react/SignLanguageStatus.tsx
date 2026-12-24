import { texts } from './texts';

/** What the box says over the avatar: it is loading, why the video stopped, or that it did not come. */
export default function SignLanguageStatus({ state, drawn, progress, waiting, explains, onNoWait, onRetry }: {
  state: 'loading' | 'ready' | 'failed';
  /** The avatar's picture can be seen. */
  drawn: boolean;
  /** How far the download is, from 0 to 1. */
  progress: number;
  /** The video is stopped for the avatar. */
  waiting: boolean;
  /** The box still says why the video stops. */
  explains: boolean;
  onNoWait: () => void;
  onRetry: () => void;
}) {
  const percent = Math.round(progress * 100);
  return <>
    {state !== 'failed' && !drawn && <span className="sipat-player-libras-status" role="status">
      {texts.signLanguageLoading}{state === 'loading' && percent > 0 && percent < 100 ? ` ${percent}%` : ''}
      {waiting && <button onClick={onNoWait} type="button">{texts.signLanguageNoWait}</button>}
    </span>}
    {state === 'ready' && drawn && waiting && explains && <span className="sipat-player-libras-status is-waiting" role="status">
      {texts.signLanguageWaiting}
      <button onClick={onNoWait} type="button">{texts.signLanguageNoWait}</button>
    </span>}
    {state === 'failed' && <span className="sipat-player-libras-status" role="alert">
      {texts.signLanguageFailed}
      <button onClick={onRetry} type="button">{texts.retry}</button>
    </span>}
  </>;
}
