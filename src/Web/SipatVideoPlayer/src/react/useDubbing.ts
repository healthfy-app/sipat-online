import { useState, type RefObject } from 'react';
import { useDubbedAudio, type PlayerAudioTrack } from './useDubbedAudio';

const audioKey = 'sipat-player-audio';

/** The sound chosen, the original or a dubbed track, with its volume, which is ours while a track may play. */
export function useDubbing(video: RefObject<HTMLVideoElement | null>, audioTracks: PlayerAudioTrack[]) {
  // the dubbed track chosen last time on this device, when this video has it; otherwise the original sound
  const [audioChoice, setAudioChoice] = useState<string | null>(() => {
    let saved: string | null = null;
    try { saved = window.localStorage.getItem(audioKey); } catch { /* private mode */ }
    return audioTracks.find(track => track.language === saved)?.language ?? null;
  });
  const dubbed = audioTracks.find(track => track.language === audioChoice) ?? null;
  const sound = useDubbedAudio(video, dubbed?.src ?? null, () => setAudioChoice(null));
  function chooseAudio(language: string | null) {
    const track = audioTracks.find(item => item.language === language);
    // the one already playing: a second one would sound over it, and nothing would stop it
    if (track && track === dubbed) return;
    if (track) sound.prime(track.src);
    setAudioChoice(track ? track.language : null);
    try { window.localStorage.setItem(audioKey, track ? track.language : 'original'); } catch { /* private mode */ }
  }

  return { dubbed, sound, chooseAudio };
}
