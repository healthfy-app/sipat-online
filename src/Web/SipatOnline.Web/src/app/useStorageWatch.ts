import { useEffect } from 'react';
import { whenIdle } from '../lib/whenIdle';

/**
 * The session says where the video files come from, and that storage is checked once somebody is signed in and their
 * first page is there: on a network that does not reach it, the first video already starts through our own server (the
 * player's delivery.ts), and on the others the connection to the storage is left ready. The player is fetched aside for
 * it, which also has it at hand when the first video is opened; a video opened before that checks it by itself.
 */
export function useStorageWatch(videoStorageOrigin: string | null) {
  useEffect(() => {
    if (!videoStorageOrigin) return;
    return whenIdle(() => void import('@sipat/video-player').then(player => player.watchStorage(videoStorageOrigin), () => undefined));
  }, [videoStorageOrigin]);
}
