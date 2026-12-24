import {
  ApiError, completeUploadedVideo, finishChunkedUpload, listChunkedUploadParts, startChunkedVideoUpload, uploadPlatformVideo,
  type PlatformCourseVideo,
} from '@/api';
import { forgetUpload } from './interruptedUploads';
import { readSaved, saveUpload } from './savedUploads';
import { failureMessage, isUploadGone, StoppedError } from './uploadErrors';
import { jobs, newJob, partSize, type Job } from './uploadJobs';
import { sendMissingParts } from './uploadParts';
import { isMoving } from './uploadStatus';
import { announceUploaded, find, getUploadsSnapshot, update } from './uploadStore';
import type { UploadItem } from './uploadTypes';
import { withRetry } from './uploadWaits';
import { readVideoDuration } from './videoFile';

/** Two files at a time, three parts each: enough to fill an office uplink without one stuck file holding the rest. */
const fileConcurrency = 2;

export function pump() {
  const { items } = getUploadsSnapshot();
  let free = fileConcurrency - items.filter((item) => isMoving(item.status)).length;
  for (const item of items) {
    if (free <= 0) break;
    if (item.status === 'waiting') {
      free -= 1;
      update(item.id, { status: 'preparing' });
      void run(item.id);
    }
  }
}

async function openChunked(id: string, job: Job, item: UploadItem, signal: AbortSignal): Promise<boolean> {
  const saved = job.chunk ?? readSaved()[item.key];
  if (saved && saved.partCount > 0) {
    try {
      const parts = await withRetry(id, signal, () => listChunkedUploadParts(saved.videoId, saved.uploadId));
      job.chunk = saved;
      update(id, { videoId: saved.videoId });
      job.done = new Set(parts
        .filter((part) => part.sizeBytes === partSize(saved, item.totalBytes, part.partNumber))
        .map((part) => part.partNumber));
      return true;
    } catch (error) {
      if (!isUploadGone(error)) throw error;
      forgetUpload(item.key); // expired in the bucket: start over
      job.chunk = undefined;
    }
  }

  const start = await withRetry(id, signal, () => startChunkedVideoUpload(item.file.type, item.totalBytes, item.title, job.durationMs));
  if (!start) return false;
  job.chunk = start;
  update(id, { videoId: start.videoId });
  job.done = new Set();
  saveUpload(item.key, {
    videoId: start.videoId,
    uploadId: start.uploadId,
    partSizeBytes: start.partSizeBytes,
    partCount: start.partCount,
    maxPartsPerRequest: start.maxPartsPerRequest,
    fileName: item.file.name,
    title: item.title,
    courseId: item.courseId,
    sizeBytes: item.totalBytes,
    savedAt: Date.now(),
  });
  return true;
}

/**
 * One go at the whole file, opening or continuing the parts. Answers the video, or nothing when the answer of a complete
 * that worked was lost.
 */
async function sendOnce(id: string, job: Job, item: UploadItem, signal: AbortSignal): Promise<PlatformCourseVideo | undefined> {
  const chunked = await openChunked(id, job, item, signal);
  if (!chunked) {
    // no direct upload here (local file storage): one request through the API, with progress
    update(id, { status: 'uploading' });
    return withRetry(id, signal, () => uploadPlatformVideo(item.title, job.durationMs!, item.file, item.courseId, {
      signal,
      onProgress: (sent, total) => update(id, { sentBytes: sent, totalBytes: total }),
    }));
  }

  const chunk = job.chunk!;
  await sendMissingParts(id, job, signal);

  update(id, { status: 'finishing', sentBytes: item.totalBytes, speed: 0 });
  await withRetry(id, signal, () => finishChunkedUpload(chunk.videoId, chunk.uploadId));
  try {
    return await withRetry(id, signal, () => completeUploadedVideo(chunk.videoId, item.title, job.durationMs!, item.courseId));
  } catch (error) {
    // the answer of a complete that worked was lost: the video is already in the catalog
    if (!(error instanceof ApiError && error.status === 409)) throw error;
    return undefined;
  }
}

async function run(id: string) {
  const job = newJob(jobs.get(id));
  jobs.set(id, job);
  const { signal } = job.controller;
  try {
    const item = find(id);
    if (!item) return;
    if (job.durationMs === undefined) {
      const seconds = await readVideoDuration(item.file);
      // A file the browser cannot measure still goes: the conversion measures it and fixes the value.
      job.durationMs = seconds ? Math.round(seconds * 1000) : 1000;
    }
    if (signal.aborted) throw new StoppedError();

    let video: PlatformCourseVideo | undefined;
    for (let restarts = 0; ; restarts += 1) {
      try {
        video = await sendOnce(id, job, item, signal);
        break;
      } catch (error) {
        if (isUploadGone(error) && restarts < 1 && !signal.aborted) {
          forgetUpload(item.key);
          job.chunk = undefined;
          job.done = new Set();
          job.links = new Map();
          continue;
        }
        throw error;
      }
    }

    forgetUpload(item.key);
    jobs.delete(id);
    const done = { ...find(id)!, status: 'done' as const, sentBytes: item.totalBytes, speed: 0, error: undefined, video };
    update(id, done);
    announceUploaded(done);
  } catch (error) {
    const reason = job.stopReason;
    if (reason === 'pause' || reason === 'cancel' || error instanceof StoppedError) {
      // pause keeps the job (parts and links) for the resume; cancel already cleaned up
      return;
    }
    update(id, { status: 'failed', speed: 0, error: failureMessage(error) });
  } finally {
    pump();
  }
}
