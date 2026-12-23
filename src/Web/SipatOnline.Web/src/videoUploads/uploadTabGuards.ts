import type { UploadItem } from './uploadTypes';
import { isActive } from './uploadStatus';

// The browser around the queue: the tab title shows the progress and the screen is kept awake.

let baseTitle: string | null = null;
let wakeLock: { release: () => Promise<void> } | null = null;
let wakeLockPending = false;

export function syncSideEffects(items: UploadItem[]) {
  if (typeof document === 'undefined') return;
  const working = items.filter((item) => isActive(item.status) && item.status !== 'paused');
  if (working.length > 0) {
    const counted = items.filter((item) => item.status !== 'canceled' && item.status !== 'failed');
    const total = counted.reduce((sum, item) => sum + item.totalBytes, 0);
    const sent = counted.reduce((sum, item) => sum + (item.status === 'done' ? item.totalBytes : item.sentBytes), 0);
    const percent = total > 0 ? Math.floor((sent / total) * 100) : 0;
    if (baseTitle === null) baseTitle = document.title;
    const title = `(${percent}%) Enviando vídeos · ${baseTitle}`;
    if (document.title !== title) document.title = title;
    requestWakeLock();
  } else {
    if (baseTitle !== null) {
      document.title = baseTitle;
      baseTitle = null;
    }
    if (wakeLock) {
      void wakeLock.release().catch(() => undefined);
      wakeLock = null;
    }
  }
}

function requestWakeLock() {
  const nav = navigator as Navigator & { wakeLock?: { request: (type: 'screen') => Promise<{ release: () => Promise<void>; addEventListener: (type: 'release', cb: () => void) => void }> } };
  if (wakeLock || wakeLockPending || !nav.wakeLock || document.visibilityState !== 'visible') return;
  wakeLockPending = true;
  nav.wakeLock.request('screen').then((lock) => {
    wakeLock = lock;
    lock.addEventListener('release', () => { if (wakeLock === lock) wakeLock = null; });
  }, () => undefined).finally(() => { wakeLockPending = false; });
}
