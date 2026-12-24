import { useCallback, useEffect, useState } from 'react';
import { getCaptionProgress, setCaptionsPaused, translateMissingCaptions, type CaptionProgress } from '@/api';
import { getErrorMessage } from '@/lib/errorMessage';
import { useWhileSeen } from '@/lib/useWhileSeen';

/** How often the panel asks again while the queue has work (ms). */
const pollMs = 8000;

const isWorking = (progress: CaptionProgress | null) => !!progress && progress.configured && !progress.paused
  && (!!progress.currentVideoId || progress.asked > 0 || (progress.autoCaption && progress.waiting > 0) || progress.translations.some(item => item.queued > 0));

/**
 * The subtitles queue as the server has it, and what the operation asks of it. `refresh` changes when a video is put in it
 * from the page; `loads` counts the readings, for what is under the strip to follow.
 */
export function useCaptionQueue(refresh: number) {
  const [progress, setProgress] = useState<CaptionProgress | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [loads, setLoads] = useState(0);

  const load = useCallback(async () => {
    try { setProgress(await getCaptionProgress()); setError(''); setLoads(value => value + 1); } catch (caught) { setError(getErrorMessage(caught)); }
  }, []);

  useEffect(() => { void load(); }, [load, refresh]);
  useWhileSeen(load, isWorking(progress) ? pollMs : null);

  async function togglePause() {
    if (!progress) return;
    setBusy(true);
    try { setProgress(await setCaptionsPaused(!progress.paused)); } catch (caught) { setError(getErrorMessage(caught)); } finally { setBusy(false); }
  }

  async function translate() {
    setBusy(true);
    try { setProgress((await translateMissingCaptions('es')).progress); setError(''); } catch (caught) { setError(getErrorMessage(caught)); } finally { setBusy(false); }
  }

  return { progress, error, busy, loads, load, togglePause, translate };
}
