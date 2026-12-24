import type { DubCasting, DubVoice, VideoCaptionState } from '@/api';

/**
 * What the operation does with the subtitles, the dub and the Libras of one video; a company's page has none of it. What
 * answers with a state gives the new one, or null when it failed.
 */
export interface CaptionActions {
  /** Puts the video in the subtitles queue. */
  caption: () => void;
  /** Turns the subtitles off in the player, or back on. */
  setOff: (off: boolean) => Promise<VideoCaptionState | null>;
  download: (language?: string) => void;
  translate: (language?: 'es' | 'libras') => Promise<VideoCaptionState | null>;
  /** Sends a corrected Spanish file. */
  upload: (file: File) => Promise<VideoCaptionState | null>;
  /** The Spanish dub, spoken from the Spanish subtitles. */
  dub: (voice: DubCasting) => Promise<VideoCaptionState | null>;
  recast: (person: number, voice: DubVoice) => Promise<VideoCaptionState | null>;
  /** "Passar na frente": the subtitles in `language`, or the dub, waiting in the queue go next. */
  front: (language: string, dub: boolean) => Promise<VideoCaptionState | null>;
}

/** Shows the state that was answered; a failure keeps the one on screen. */
export const showState = (asked: Promise<VideoCaptionState | null>, show: (state: VideoCaptionState) => void) =>
  void asked.then(state => { if (state) show(state); });
