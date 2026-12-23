import { useEffect } from 'react';

/**
 * The session says where the video files come from, and that storage is checked as soon as somebody is signed in:
 * on a network that does not reach it, the first video already starts through our own server (the player's
 * delivery.ts), and on the others the connection to the storage is left ready. The player is fetched aside for it,
 * which also has it at hand when the first video is opened.
 */
export function useStorageWatch(videoStorageOrigin: string | null) {
  useEffect(() => {
    if (!videoStorageOrigin) return;
    void import('@sipat/video-player').then(player => player.watchStorage(videoStorageOrigin), () => undefined);
  }, [videoStorageOrigin]);
}
