import { useEffect, useEffectEvent } from 'react';
import { onVideoUploaded } from './uploadStore';

/** Many videos finishing close together are told once. */
const together = 1_500;

/** Does `work` when the upload that goes on behind the screens finishes a video. */
export function useWhenUploaded(work: () => unknown) {
  const uploaded = useEffectEvent(() => void work());
  useEffect(() => {
    let timer: number | undefined;
    const stop = onVideoUploaded(() => {
      window.clearTimeout(timer);
      timer = window.setTimeout(() => uploaded(), together);
    });
    return () => { stop(); window.clearTimeout(timer); };
  }, []);
}
