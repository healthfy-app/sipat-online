import { isRetryable, StoppedError } from './uploadErrors';
import { find, getUploadsSnapshot, subscribeUploads, update } from './uploadStore';

export const backoffMs = [1000, 2000, 5000, 10000, 20000, 30000, 60000];

export function sleep(ms: number, signal: AbortSignal) {
  return new Promise<void>((resolve, reject) => {
    if (signal.aborted) { reject(new StoppedError()); return; }
    const onAbort = () => { window.clearTimeout(timer); reject(new StoppedError()); };
    const timer = window.setTimeout(() => { signal.removeEventListener('abort', onAbort); resolve(); }, ms);
    signal.addEventListener('abort', onAbort, { once: true });
  });
}

function waitOnline(signal: AbortSignal) {
  if (getUploadsSnapshot().online) return Promise.resolve();
  return new Promise<void>((resolve, reject) => {
    const unsubscribe = subscribeUploads(() => {
      if (getUploadsSnapshot().online) { unsubscribe(); signal.removeEventListener('abort', onAbort); resolve(); }
    });
    const onAbort = () => { unsubscribe(); reject(new StoppedError()); };
    signal.addEventListener('abort', onAbort, { once: true });
  });
}

/** Waits for the internet, showing it on the item meanwhile. */
export async function whenOnline(id: string, signal: AbortSignal) {
  if (getUploadsSnapshot().online) return;
  markTrouble(id);
  await waitOnline(signal);
}

/** Runs a call to the API again while the failure is the connection or a busy server. */
export async function withRetry<T>(id: string, signal: AbortSignal, call: () => Promise<T>): Promise<T> {
  for (let attempt = 0; ; attempt += 1) {
    if (signal.aborted) throw new StoppedError();
    try {
      await whenOnline(id, signal);
      const result = await call();
      const item = find(id);
      if (item && (item.status === 'retrying' || item.status === 'offline')) update(id, { status: 'uploading', error: undefined });
      return result;
    } catch (error) {
      if (signal.aborted) throw new StoppedError();
      if (!isRetryable(error) || attempt >= backoffMs.length) throw error;
      markTrouble(id);
      await sleep(backoffMs[attempt], signal);
    }
  }
}

export function markTrouble(id: string) {
  update(id, getUploadsSnapshot().online
    ? { status: 'retrying', speed: 0, error: 'Conexão instável. Tentando de novo…' }
    : { status: 'offline', speed: 0, error: 'Sem internet. Continua sozinho quando a conexão voltar.' });
}
