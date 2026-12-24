import { useEffect, useRef, useState, type RefObject } from 'react';
import { signAlong } from '../core/signAlong';
import { stopsObeyed } from '../core/signHold';
import type { SignCue } from '../core/signs';
import type { AvatarHome } from './avatarHome';
import { useSignsAhead } from './useSignsAhead';

/** What the avatar needs to sign a video: where it is, where its signs are, and the sentences. */
export interface Signing {
  avatar: AvatarHome | null;
  /** The address the signs are asked at. */
  signsAt: string | null;
  cues: SignCue[] | null;
  /** The names of the signs that exist, when the dictionary said them. */
  known: ReadonlySet<string> | null;
  /** The avatar said it is up. */
  ready: boolean;
  /** The avatar is on its way: not up yet, and not given up on. */
  coming: boolean;
  /** The video waits for the avatar to finish each sentence, so that every sentence is signed. */
  waits: boolean;
}

/**
 * Makes the avatar in `frame` sign the video. The signs of the next seconds are fetched before it needs them; each
 * sentence is handed to it a little before it is spoken, so its first sign comes with the first word; it signs at one
 * speed from beginning to end, finishes every sentence it begins, and stops and goes with the video.
 *
 * The avatar signs slower than people speak. With `waits`, the video stops at the end of each sentence until the
 * avatar has finished it (and at its start, until the avatar is up), as a speaker stops for an interpreter: every
 * sentence is signed. Without it the video never stops, and the sentences the avatar has no time for are left out.
 * Says whether the video is stopped for the avatar now (`waiting`) and whether this browser can do it (`canWait`).
 */
export function useSigning(
  frame: RefObject<HTMLIFrameElement | null>, videoRef: RefObject<HTMLVideoElement | null>,
  { avatar, signsAt, cues, known, ready, coming, waits }: Signing,
): { waiting: boolean; canWait: boolean } {
  const [waiting, setWaiting] = useState(false);
  const [canWait, setCanWait] = useState(stopsObeyed);
  // read at every look, so that turning it on or off does not start the avatar's sentence again
  const holds = useRef(false);
  holds.current = waits && canWait;

  useSignsAhead(videoRef, { avatar, signsAt, cues, known });

  useEffect(() => {
    const video = videoRef.current;
    if (!video || !(ready || coming)) return;
    return signAlong(video, {
      frame: () => frame.current?.contentWindow,
      origin: avatar?.origin ?? null,
      signsAt, cues, ready,
      waits: () => holds.current,
      onWaiting: setWaiting,
      onRefused: () => { holds.current = false; setCanWait(false); },
    });
  }, [ready, coming, avatar, signsAt, cues, videoRef, frame]);

  return { waiting, canWait };
}
