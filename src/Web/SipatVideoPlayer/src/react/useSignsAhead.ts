import { useEffect, type RefObject } from 'react';
import { signsAhead, type SignCue } from '../core/signs';
import { fetchSign, type AvatarHome } from './avatarHome';

/** How many signs are fetched at a time, ahead of the video. */
const fetchesAtOnce = 4;

/**
 * The signs of the next seconds, a few at a time, so the avatar never waits for one in the middle of a sentence.
 * With our own avatar they go onto the shelf its worker hands them from, wherever they come from: our server, or
 * the government's when the dictionary refuses our server (as it does in production). A word the dictionary has no
 * sign for is spelled by the avatar: there is nothing to fetch for it.
 */
export function useSignsAhead(videoRef: RefObject<HTMLVideoElement | null>, { avatar, signsAt, cues, known }: {
  avatar: AvatarHome | null;
  signsAt: string | null;
  cues: SignCue[] | null;
  known: ReadonlySet<string> | null;
}) {
  useEffect(() => {
    const video = videoRef.current;
    if (!avatar || !signsAt || !cues || !video) return;
    const asked = new Set<string>();
    const queue: string[] = [];
    let flying = 0;
    let live = true;
    const next = () => {
      while (live && flying < fetchesAtOnce && queue.length > 0) {
        flying++;
        void fetchSign(signsAt + encodeURIComponent(queue.shift()!), avatar.own).catch(() => undefined)
          .finally(() => { flying--; next(); });
      }
    };
    const ahead = () => {
      for (const name of signsAhead(cues, video.currentTime, asked)) {
        asked.add(name);
        if (!known || known.has(name)) queue.push(name);
      }
      next();
    };
    video.addEventListener('timeupdate', ahead);
    video.addEventListener('seeked', ahead);
    ahead();
    return () => { live = false; video.removeEventListener('timeupdate', ahead); video.removeEventListener('seeked', ahead); };
  }, [avatar, signsAt, cues, known, videoRef]);
}
