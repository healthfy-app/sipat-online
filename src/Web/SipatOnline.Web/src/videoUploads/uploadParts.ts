import { ApiError, putUploadPart, signChunkedUploadParts } from '@/api';
import { isRetryable, isUploadGone, StoppedError, UploadGoneError } from './uploadErrors';
import { partSize, report, type Job } from './uploadJobs';
import { find, update } from './uploadStore';
import { backoffMs, markTrouble, sleep, whenOnline } from './uploadWaits';

/** Three parts of a file at a time. */
const partConcurrency = 3;
/** Links are signed for an hour; a new batch is asked for well before that. */
const linkLifetimeMs = 45 * 60 * 1000;

async function ensureLinks(job: Job, wanted: number, pending: number[]) {
  const link = job.links.get(wanted);
  if (link && Date.now() - link.at < linkLifetimeMs) return;
  if (!job.signing) {
    const chunk = job.chunk!;
    const now = Date.now();
    const batch = [wanted, ...pending.filter((part) => part !== wanted && !job.done.has(part)
      && !(job.links.get(part) && now - job.links.get(part)!.at < linkLifetimeMs))]
      .slice(0, chunk.maxPartsPerRequest);
    job.signing = signChunkedUploadParts(chunk.videoId, chunk.uploadId, batch)
      .then((links) => {
        const at = Date.now();
        for (const entry of links) job.links.set(entry.partNumber, { url: entry.url, at });
      })
      .finally(() => { job.signing = undefined; });
  }
  await job.signing;
  if (!job.links.has(wanted)) await ensureLinks(job, wanted, pending);
}

async function sendPart(id: string, job: Job, part: number, pending: number[], signal: AbortSignal) {
  const chunk = job.chunk!;
  const item = find(id)!;
  const start = chunk.partSizeBytes * (part - 1);
  const blob = item.file.slice(start, start + partSize(chunk, item.totalBytes, part));
  for (let attempt = 0; ; attempt += 1) {
    if (signal.aborted) throw new StoppedError();
    await whenOnline(id, signal);
    let status: number;
    try {
      await ensureLinks(job, part, pending);
      status = await putUploadPart(job.links.get(part)!.url, blob, {
        signal,
        onProgress: (loaded) => { job.inflight.set(part, loaded); report(id, job); },
      });
    } catch (error) {
      job.inflight.delete(part);
      if (signal.aborted) throw new StoppedError();
      if (isUploadGone(error)) throw new UploadGoneError();
      if (!isRetryable(error) || attempt >= backoffMs.length + 4) throw error;
      markTrouble(id);
      await sleep(backoffMs[Math.min(attempt, backoffMs.length - 1)], signal);
      continue;
    }
    job.inflight.delete(part);
    if (status >= 200 && status < 300) {
      job.done.add(part);
      const current = find(id);
      if (current && (current.status === 'retrying' || current.status === 'offline')) update(id, { status: 'uploading', error: undefined });
      report(id, job, true);
      return;
    }
    if (status === 403) { job.links.delete(part); continue; } // the link expired: sign it again
    if (status === 404) throw new UploadGoneError();
    if ((status === 408 || status === 429 || status >= 500) && attempt < backoffMs.length + 4) {
      markTrouble(id);
      await sleep(backoffMs[Math.min(attempt, backoffMs.length - 1)], signal);
      continue;
    }
    throw new ApiError('O armazenamento recusou uma parte do vídeo. Tente de novo.', status);
  }
}

/** Sends the parts the bucket does not have yet. */
export async function sendMissingParts(id: string, job: Job, signal: AbortSignal) {
  const chunk = job.chunk!;
  job.lastSample = { at: performance.now(), sent: 0 };
  report(id, job, true);
  job.lastSample = { at: performance.now(), sent: find(id)!.sentBytes };
  const pending = Array.from({ length: chunk.partCount }, (_, index) => index + 1).filter((part) => !job.done.has(part));
  const queue = [...pending];
  // one signal for this round of parts: a failed part stops its siblings without stopping the job
  const round = new AbortController();
  const stopRound = () => round.abort();
  signal.addEventListener('abort', stopRound, { once: true });
  const worker = async () => {
    for (let part = queue.shift(); part !== undefined; part = queue.shift()) {
      await sendPart(id, job, part, pending, round.signal);
    }
  };
  try {
    await Promise.all(Array.from({ length: Math.min(partConcurrency, queue.length) }, worker));
  } catch (error) {
    round.abort();
    throw signal.aborted ? new StoppedError() : error;
  } finally {
    signal.removeEventListener('abort', stopRound);
  }
}
