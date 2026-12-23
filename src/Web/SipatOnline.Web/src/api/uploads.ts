import { ApiError } from './apiError';
import { platformCatalog, request, requestJson } from './http';
import { type PlatformCourseVideo, companyVideos } from './videos';

export let uploadBase = `${platformCatalog}/videos`;
/**
 * Where videos are sent: the operation's library, or the company's own videos (private to it, inside its room).
 * It follows who is signed in, so the app sets it once and the upload queue sends to the right place.
 */
export function setUploadScope(scope: 'platform' | 'company'): void {
  uploadBase = scope === 'company' ? companyVideos : `${platformCatalog}/videos`;
}

export type VideoUploadStart =
  | {
      mode: 'direct';
      videoId: string;
      uploadUrl: string;
      method: 'PUT';
      headers: Record<string, string>;
      expiresAt: string;
      maxSizeBytes: number;
    }
  | { mode: 'multipart'; maxSizeBytes: number };

export async function startVideoUpload(file: File): Promise<VideoUploadStart> {
  try {
    return await requestJson<VideoUploadStart>(`${uploadBase}/uploads`, {
      method: 'POST',
      body: JSON.stringify({ contentType: file.type, sizeBytes: file.size }),
    });
  } catch (error) {
    // An API older than this web build has no /uploads route: keep using the multipart upload.
    if (error instanceof ApiError && error.status === 404) {
      return { mode: 'multipart', maxSizeBytes: 0 };
    }

    throw error;
  }
}

/** What a long upload reports while the file goes out, and how it is stopped. */
export interface UploadProgressOptions {
  onProgress?: (sentBytes: number, totalBytes: number) => void;
  signal?: AbortSignal;
}

export function abortError(): DOMException {
  return new DOMException('O envio foi cancelado.', 'AbortError');
}

/**
 * Sends a body and reports how much of it went out. fetch has no upload progress, so with
 * onProgress the request goes through XMLHttpRequest and comes back as a Response.
 */
export function sendBody(
  url: string,
  init: { method: string; body: Blob | FormData; headers: Headers; credentials: RequestCredentials },
  options: UploadProgressOptions,
): Promise<Response> {
  if (!options.onProgress || typeof XMLHttpRequest === 'undefined') {
    return fetch(url, { ...init, signal: options.signal });
  }

  const onProgress = options.onProgress;
  return new Promise<Response>((resolve, reject) => {
    if (options.signal?.aborted) {
      reject(abortError());
      return;
    }

    const xhr = new XMLHttpRequest();
    xhr.open(init.method, url);
    xhr.withCredentials = init.credentials === 'include';
    init.headers.forEach((value, name) => xhr.setRequestHeader(name, value));
    xhr.upload.onprogress = (event) => {
      if (event.lengthComputable) onProgress(event.loaded, event.total);
    };
    const abort = () => xhr.abort();
    options.signal?.addEventListener('abort', abort, { once: true });
    const settle = () => options.signal?.removeEventListener('abort', abort);
    xhr.onload = () => {
      settle();
      resolve(new Response(xhr.status === 204 ? null : xhr.responseText, {
        status: xhr.status,
        headers: { 'Content-Type': xhr.getResponseHeader('Content-Type') ?? 'text/plain' },
      }));
    };
    xhr.onerror = () => { settle(); reject(new TypeError('Failed to fetch')); };
    xhr.ontimeout = xhr.onerror;
    xhr.onabort = () => { settle(); reject(abortError()); };
    xhr.send(init.body);
  });
}

/** A chunked upload: the file goes to the bucket in parts, and resumes from the parts already there. */
export interface ChunkedVideoUpload {
  mode: 'chunked';
  videoId: string;
  uploadId: string;
  partSizeBytes: number;
  partCount: number;
  maxPartsPerRequest: number;
  maxSizeBytes: number;
}

/** Null: this environment has no direct upload (or the API is older), send with uploadPlatformVideo. */
export async function startChunkedVideoUpload(
  contentType: string,
  sizeBytes: number,
  title?: string,
  durationMilliseconds?: number,
): Promise<ChunkedVideoUpload | null> {
  try {
    // with the title, other operators see the video in the library as "sending" until it arrives
    const start = await requestJson<ChunkedVideoUpload | { mode: 'multipart' }>(`${uploadBase}/uploads/chunked`, {
      method: 'POST',
      body: JSON.stringify({ contentType, sizeBytes, title, durationMilliseconds }),
    });
    return start.mode === 'chunked' ? start : null;
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) return null;
    throw error;
  }
}

export async function signChunkedUploadParts(
  videoId: string,
  uploadId: string,
  partNumbers: number[],
): Promise<{ partNumber: number; url: string }[]> {
  const response = await requestJson<{ parts: { partNumber: number; url: string }[] }>(
    `${uploadBase}/uploads/${videoId}/parts`,
    { method: 'POST', body: JSON.stringify({ uploadId, partNumbers }) },
  );
  return response.parts;
}

export async function listChunkedUploadParts(
  videoId: string,
  uploadId: string,
): Promise<{ partNumber: number; sizeBytes: number }[]> {
  const response = await requestJson<{ parts: { partNumber: number; sizeBytes: number }[] }>(
    `${uploadBase}/uploads/${videoId}/parts/list`,
    { method: 'POST', body: JSON.stringify({ uploadId }) },
  );
  return response.parts;
}

export async function finishChunkedUpload(videoId: string, uploadId: string): Promise<void> {
  await request(`${uploadBase}/uploads/${videoId}/finish`, {
    method: 'POST',
    body: JSON.stringify({ uploadId }),
  });
}

export async function abortChunkedUpload(videoId: string, uploadId: string): Promise<void> {
  await request(`${uploadBase}/uploads/${videoId}/abort`, {
    method: 'POST',
    body: JSON.stringify({ uploadId }),
  });
}

export function completeUploadedVideo(
  videoId: string,
  title: string,
  durationMilliseconds: number,
  courseId?: string,
): Promise<PlatformCourseVideo> {
  return requestJson<PlatformCourseVideo>(`${uploadBase}/uploads/${videoId}/complete`, {
    method: 'POST',
    body: JSON.stringify({ title, durationMilliseconds, courseId: courseId ?? null }),
  });
}

/**
 * Sends one part straight to the bucket (another origin: no cookies, no headers). Resolves with the
 * HTTP status; a network failure or a CORS refusal rejects with a TypeError.
 */
export async function putUploadPart(url: string, part: Blob, options: UploadProgressOptions): Promise<number> {
  const response = await sendBody(url, { method: 'PUT', body: part, headers: new Headers(), credentials: 'omit' }, options);
  return response.status;
}
