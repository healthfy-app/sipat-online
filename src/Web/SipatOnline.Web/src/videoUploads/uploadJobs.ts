import type { ChunkedVideoUpload } from '@/api';
import type { SavedUpload } from './savedUploads';
import { isMoving } from './uploadStatus';
import { find, update } from './uploadStore';

export interface Job {
  controller: AbortController;
  stopReason?: 'pause' | 'cancel';
  durationMs?: number;
  chunk?: ChunkedVideoUpload | SavedUpload;
  done: Set<number>;
  inflight: Map<number, number>;
  links: Map<number, { url: string; at: number }>;
  signing?: Promise<void>;
  lastEmit: number;
  lastSample: { at: number; sent: number };
}

/** The engine's side of each upload that was started: kept while paused, so the resume has its parts and links. */
export const jobs = new Map<string, Job>();

export function newJob(previous?: Job): Job {
  return {
    controller: new AbortController(),
    durationMs: previous?.durationMs,
    chunk: previous?.chunk,
    done: previous?.done ?? new Set(),
    inflight: new Map(),
    links: previous?.links ?? new Map(),
    lastEmit: 0,
    lastSample: { at: performance.now(), sent: 0 },
  };
}

export function partSize(chunk: { partSizeBytes: number; partCount: number }, total: number, part: number) {
  return part < chunk.partCount ? chunk.partSizeBytes : total - chunk.partSizeBytes * (chunk.partCount - 1);
}

export function report(id: string, job: Job, force = false) {
  const item = find(id);
  if (!item || !job.chunk || !isMoving(item.status)) return;
  const chunk = job.chunk;
  let sent = 0;
  for (const part of job.done) sent += partSize(chunk, item.totalBytes, part);
  for (const loaded of job.inflight.values()) sent += loaded;
  const now = performance.now();
  if (!force && now - job.lastEmit < 250) return;
  let speed = item.speed;
  const elapsed = (now - job.lastSample.at) / 1000;
  if (elapsed >= 0.75) {
    const sample = Math.max(0, (sent - job.lastSample.sent) / elapsed);
    speed = speed ? speed * 0.75 + sample * 0.25 : sample;
    job.lastSample = { at: now, sent };
  }
  job.lastEmit = now;
  const status = item.status === 'retrying' || item.status === 'offline' ? item.status : 'uploading';
  update(id, { sentBytes: Math.min(sent, item.totalBytes), speed, status });
}
