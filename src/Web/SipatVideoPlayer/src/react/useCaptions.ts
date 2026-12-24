import { useEffect, useState, type RefObject } from 'react';
import { readCaptionsPreference, saveCaptionsPreference, type CaptionsPreference, type PlayerCaption } from './CaptionsMenu';

/** The subtitles' language chosen, remembered on this device. */
export function useCaptions(video: RefObject<HTMLVideoElement | null>, captions: PlayerCaption[]) {
  const [captionChoice, setCaptionChoice] = useState<CaptionsPreference>(() => readCaptionsPreference(captions));
  // the browser keeps one text track per <track>: only the chosen language is read, and CaptionLine draws it ("hidden")
  useEffect(() => {
    const element = video.current;
    if (!element || captions.length === 0) return;
    const apply = () => {
      for (const track of Array.from(element.textTracks)) {
        track.mode = track.language === captionChoice ? 'hidden' : 'disabled';
      }
    };
    apply();
    element.textTracks.addEventListener('addtrack', apply);
    return () => element.textTracks.removeEventListener('addtrack', apply);
  }, [video, captions, captionChoice]);

  function chooseCaptions(value: CaptionsPreference) {
    setCaptionChoice(value);
    saveCaptionsPreference(value);
  }

  return { captionChoice, chooseCaptions };
}
