import { abortChunkedUpload } from '@/api';
import { forgetUpload, loadInterrupted } from './interruptedUploads';
import { readSaved } from './savedUploads';
import { pump } from './uploadEngine';
import { jobs } from './uploadJobs';
import { isActive } from './uploadStatus';
import { find, getUploadsSnapshot, setState, update } from './uploadStore';
import { syncSideEffects } from './uploadTabGuards';
import type { UploadItem } from './uploadTypes';
import { uploadsKey as storageKey } from './uploadsKey';
import { checkVideoFile, fileKey, titleFromFileName, typedFile } from './videoFile';

export { discardAllInterrupted, discardInterrupted } from './interruptedUploads';
export { isActive, isMoving } from './uploadStatus';
export { getUploadsSnapshot, onVideoUploaded, subscribeUploads, useUploadQueue } from './uploadStore';
export type { InterruptedUpload, UploadItem, UploadQueueState, UploadStatus } from './uploadTypes';
export { checkVideoFile, fileKey, readVideoDuration, titleFromFileName } from './videoFile';

/**
 * The library's upload queue: a file copy, the way a desktop does it.
 *
 * - It lives outside React: the uploads go on while the operator uses the rest of the portal.
 * - Each file goes to the bucket in parts (16 MB). A lost connection costs the part in flight, never the
 *   file: the part is sent again, and when the internet is gone the queue waits for it to come back.
 * - Each upload is remembered in this browser (local storage). After a reload or a crash, picking the same
 *   files again resumes them from the parts the bucket already has.
 * - Pause, resume and cancel per file or for all. Two files at a time, three parts each: enough to fill an
 *   office uplink without one stuck file holding the rest.
 * - While it runs: the tab title shows the progress, the screen is kept awake and closing the tab asks first.
 */

let nextId = 1;

export function enqueueUploads(entries: { file: File; title: string }[], courseId?: string, tag?: string) {
  const queued = new Set(getUploadsSnapshot().items.filter((item) => isActive(item.status)).map((item) => item.key));
  const saved = readSaved();
  const added: UploadItem[] = [];
  for (const { file, title } of entries) {
    const key = fileKey(file);
    if (queued.has(key)) continue; // the same file twice: once is enough
    queued.add(key);
    const problem = checkVideoFile(file);
    const previous = saved[key];
    const item: UploadItem = {
      id: `upload-${nextId++}`,
      key,
      file: problem ? file : typedFile(file),
      title: title.trim() || previous?.title || titleFromFileName(file.name) || file.name,
      courseId: courseId ?? previous?.courseId,
      tag,
      status: problem ? 'failed' : 'waiting',
      sentBytes: 0,
      totalBytes: file.size,
      speed: 0,
      error: problem ?? undefined,
      resumed: !!previous,
    };
    added.push(item);
  }
  if (added.length === 0) return 0;
  const resumedKeys = new Set(added.filter((item) => item.resumed).map((item) => item.key));
  const { items, interrupted } = getUploadsSnapshot();
  setState({
    items: [...items, ...added],
    interrupted: interrupted.filter((entry) => !resumedKeys.has(entry.key)),
  });
  pump();
  return added.length;
}

function stop(id: string, reason: 'pause' | 'cancel') {
  const job = jobs.get(id);
  if (job) {
    job.stopReason = reason;
    job.controller.abort();
  }
}

export function pauseUpload(id: string) {
  const item = find(id);
  if (!item || !isActive(item.status) || item.status === 'paused') return;
  stop(id, 'pause');
  update(id, { status: 'paused', speed: 0 });
  pump();
}

export function resumeUpload(id: string) {
  const item = find(id);
  if (!item || item.status !== 'paused') return;
  update(id, { status: 'waiting', error: undefined });
  pump();
}

export function pauseAllUploads() {
  for (const item of getUploadsSnapshot().items) pauseUpload(item.id);
}

export function resumeAllUploads() {
  for (const item of getUploadsSnapshot().items) resumeUpload(item.id);
}

export function cancelUpload(id: string) {
  const item = find(id);
  if (!item || !isActive(item.status)) return;
  stop(id, 'cancel');
  const job = jobs.get(id);
  const saved = readSaved()[item.key];
  const chunk = job?.chunk ?? saved;
  if (chunk) void abortChunkedUpload(chunk.videoId, chunk.uploadId).catch(() => undefined);
  forgetUpload(item.key);
  jobs.delete(id);
  update(id, { status: 'canceled', speed: 0, error: undefined });
  pump();
}

export function cancelAllUploads() {
  for (const item of getUploadsSnapshot().items) {
    if (isActive(item.status)) cancelUpload(item.id);
  }
}

export function retryUpload(id: string) {
  const item = find(id);
  if (!item || (item.status !== 'failed' && item.status !== 'canceled') || checkVideoFile(item.file)) return;
  update(id, { status: 'waiting', speed: 0, error: undefined });
  pump();
}

export function retryFailedUploads() {
  for (const item of getUploadsSnapshot().items) {
    if (item.status === 'failed') retryUpload(item.id);
  }
}

/** Takes the finished, failed and canceled ones off the list. */
export function clearFinishedUploads() {
  for (const item of getUploadsSnapshot().items) {
    if (!isActive(item.status)) jobs.delete(item.id);
  }
  setState({ items: getUploadsSnapshot().items.filter((item) => isActive(item.status)) });
}

if (typeof window !== 'undefined') {
  loadInterrupted();
  window.addEventListener('online', () => setState({ online: true }));
  window.addEventListener('offline', () => setState({ online: false }));
  // the screen lock is released when the tab is hidden; take it again when it comes back
  document.addEventListener('visibilitychange', () => syncSideEffects(getUploadsSnapshot().items));
  window.addEventListener('beforeunload', (event) => {
    if (getUploadsSnapshot().items.some((item) => isActive(item.status) && item.status !== 'paused')) {
      event.preventDefault();
      event.returnValue = '';
    }
  });
}

/** Only for tests. */
export function resetUploadQueue() {
  for (const job of jobs.values()) job.controller.abort();
  jobs.clear();
  try { window.localStorage.removeItem(storageKey); } catch { /* ignore */ }
  setState({ items: [], interrupted: [], online: true });
}
