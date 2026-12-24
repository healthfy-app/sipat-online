import { useRef, useState } from 'react';
import type { AttachedPlayer } from '../core/attach';
import { readServerHold } from '../core/delivery';
import { automaticCeiling } from '../core/lighter';
import { addressOf, chooseSource, readConnection, readQualityPreference, saveQualityPreference, type QualityPreference, type SourceQuality, type VideoSource } from '../core/sources';

/** The quality the viewer asked for and the rendition that is playing. */
export function useQualityChoice(sources: VideoSource[]) {
  const [preference, setPreference] = useState<QualityPreference>(() => readQualityPreference());
  // The rendition playing (label and meter). Chosen once from the saved choice and the connection; after that attachPlayer changes it and tells us.
  // Asked through our server from the start when this tab already found that its network does not reach the storage
  // (see core/delivery.ts); attachPlayer reads the way from the element and changes it by itself when it has to.
  const [startDelivery] = useState(() => (readServerHold() ? 'server' as const : 'storage' as const));
  const [initial] = useState<VideoSource>(() => chooseSource(sources, preference, readConnection(), startDelivery, automaticCeiling()));
  const [initialAddress] = useState(() => addressOf(initial, startDelivery));
  const [current, setCurrent] = useState<VideoSource>(initial);
  // True after the player stepped down by itself: picking Automática again then keeps that rendition instead of climbing back.
  const steppedDown = useRef(false);

  return {
    preference,
    current,
    initialAddress,
    /** The player changed the rendition. */
    follow(available: VideoSource[], quality: SourceQuality, automatic: boolean) {
      steppedDown.current = automatic;
      const next = available.find(source => source.quality === quality);
      if (next) setCurrent(next);
    },
    choose(value: QualityPreference, player: AttachedPlayer | null) {
      setPreference(value);
      saveQualityPreference(value);
      if (value === 'auto' && steppedDown.current) return;
      const target = chooseSource(sources, value, readConnection(), player?.delivery() ?? 'storage', automaticCeiling());
      if (target.quality && target.quality !== current.quality) player?.switchQuality(target.quality);
    },
  };
}
