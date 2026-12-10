import { reportFailedRequest } from '../telemetry';
import { type PlatformCourse, editorBase } from './catalog';
import { ApiError, companyEditorLinks, currentAntiforgeryToken, platformCatalog, readError, request, requestJson } from './http';

export interface VideoCheckpoint {
  timeMilliseconds: number;
  moduleId: string;
}
export async function deletePlatformVideo(videoId: string): Promise<void> {
  await request(`/api/platform/catalog/videos/${videoId}`, { method: 'DELETE' });
}

export interface PlatformCourseVideo {
  id: string;
  title: string;
  contentType: string;
  sizeBytes: number;
  durationMilliseconds: number;
  createdAt: string;
  fileUrl: string;
  /** Every upload is converted in the background; only Ready videos can be watched or put in a Day. */
  status: 'Ready' | 'Processing' | 'Failed' | 'Uploading';
  processingError: string | null;
  hasSd480: boolean;
  /** New uploads whose original is taller than 720 lines also have a 1080p. */
  hasFhd1080?: boolean;
  checkpoints: VideoCheckpoint[];
  lessonId?: string | null;
  libraryTitle?: string | null;
  /** Missing in payloads from before external videos: read it with `videoProvider`. */
  provider?: VideoProvider;
  externalId?: string | null;
  /** The picture chosen for the video; absent or null shows a frame of the video itself. */
  thumbnailUrl?: string | null;
}

export type VideoProvider = 'Sipat' | 'YouTube' | 'Vimeo';

export function videoProvider(video: { provider?: VideoProvider }): VideoProvider {
  return video.provider ?? 'Sipat';
}

/** A YouTube or Vimeo video: no file of ours, played in the provider's player, without questions in the middle. */
export function isExternal(video: { provider?: string }): boolean {
  return (video.provider ?? 'Sipat') !== 'Sipat';
}

/**
 * An external video without a known length: an appendix that never counts for progress or the certificate.
 * A YouTube or Vimeo video with its length counts like ours (the participant watches it in order).
 */
export function isExtra(video: { provider?: string; durationMilliseconds?: number; durationMs?: number }): boolean {
  return isExternal(video) && !((video.durationMilliseconds ?? video.durationMs ?? 0) > 0);
}

export interface PlatformLibraryVideo {
  video: PlatformCourseVideo;
  courseCount: number;
}

const companyVideos = '/api/admin/company-videos';
let uploadBase = `${platformCatalog}/videos`;
/**
 * Where videos are sent: the operation's library, or the company's own videos (private to it, inside its room).
 * It follows who is signed in, so the app sets it once and the upload queue sends to the right place.
 */
export function setUploadScope(scope: 'platform' | 'company'): void {
  uploadBase = scope === 'company' ? companyVideos : `${platformCatalog}/videos`;
}

/** A video the company sent, and the company's trainings that have it. */
export interface CompanyVideo { video: PlatformCourseVideo; trainings: string[] }
export interface CompanyVideos { videos: CompanyVideo[]; usedBytes: number; quotaBytes: number; termsAccepted: boolean; canSend: boolean }
export async function listCompanyVideos(): Promise<CompanyVideos> {
  return companyEditorLinks(await requestJson<CompanyVideos>(`${companyVideos}/`));
}
/** The company says, once, that what it sends is its own to use. */
export async function acceptCompanyVideoTerms(): Promise<void> {
  await request(`${companyVideos}/terms`, { method: 'POST', body: '{}' });
}
export async function renameCompanyVideo(videoId: string, title: string): Promise<void> {
  await request(`${companyVideos}/${videoId}`, { method: 'PUT', body: JSON.stringify({ title }) });
}
/** Changes the name of a video: any of the library for the operation, its own for a company. */
export async function renameVideo(videoId: string, title: string, company: boolean): Promise<void> {
  await request(company ? `${companyVideos}/${videoId}` : `${platformCatalog}/videos/${videoId}/title`, { method: 'PUT', body: JSON.stringify({ title }) });
}
/** The picture shown for a video instead of a frame of it: PNG, JPEG or WebP, up to 2 MB. */
export async function setVideoThumbnail(videoId: string, image: File, company: boolean): Promise<void> {
  const form = new FormData();
  form.append('image', image);
  await request(company ? `${companyVideos}/${videoId}/thumbnail` : `${platformCatalog}/videos/${videoId}/thumbnail`, { method: 'PUT', body: form });
}
export async function removeVideoThumbnail(videoId: string, company: boolean): Promise<void> {
  await request(company ? `${companyVideos}/${videoId}/thumbnail` : `${platformCatalog}/videos/${videoId}/thumbnail`, { method: 'DELETE' });
}
/** Where the subtitles of one video stand. `hasCaptions`: there are some to show (old ones stay while new ones are made). */
export interface VideoCaptionState {
  /** Disabled: made, but turned off by the operation (the player does not show them; the file can still be downloaded). */
  status: 'None' | 'Queued' | 'Running' | 'Ready' | 'Disabled' | 'Empty' | 'Failed';
  hasCaptions: boolean;
  error: string | null;
  updatedAt: string | null;
  configured: boolean;
  /** The same subtitles in other languages, translated from the Portuguese ones. */
  translations: VideoCaptionTranslation[];
  /** The dubbed sound of the video, one per language. */
  dubs: VideoDubState[];
}
/** The dub of a video in one language. `hasAudio`: there is sound to play (the old one, while a new one is made). */
export interface VideoDubState {
  language: string;
  label: string;
  status: 'Queued' | 'Running' | 'Ready' | 'Failed';
  hasAudio: boolean;
  error: string | null;
  speaker: string | null;
  /** The voice it was asked in. */
  voice?: DubVoice;
}
/** The two voices of a dub. */
export type DubVoice = 'female' | 'male';
/** The subtitles of a video in another language. `revised`: corrected by a person (the automatic translation keeps it). */
export interface VideoCaptionTranslation {
  language: string;
  label: string;
  status: VideoCaptionState['status'];
  hasCaptions: boolean;
  error: string | null;
  revised: boolean;
  engine: string | null;
}
/** How far the translations to one language are. */
export interface CaptionTranslationProgress { language: string; label: string; ready: number; queued: number; failed: number }

/** How far the subtitles of the library are. `asked`: videos put in the queue by hand ("Legendar"). */
export interface CaptionProgress {
  configured: boolean;
  autoCaption: boolean;
  paused: boolean;
  total: number;
  captioned: number;
  withoutSpeech: number;
  failed: number;
  waiting: number;
  asked: number;
  currentVideoId: string | null;
  currentTitle: string | null;
  currentSince: string | null;
  /** The language being translated to right now; null while the queue makes Portuguese subtitles. */
  currentLanguage: string | null;
  translations: CaptionTranslationProgress[];
  /** Workers AI said "not now": the queue waits until then (ISO); null while it works. */
  heldUntil?: string | null;
  /** The free allocation of the day is used up (not just a burst of requests). */
  heldDaily?: boolean;
}

export const videoCaptionsUrl = (videoId: string, language = 'pt-BR') => `${platformCatalog}/videos/${videoId}/captions/${encodeURIComponent(language)}`;
export function getVideoCaptionState(videoId: string): Promise<VideoCaptionState> {
  return requestJson(`${platformCatalog}/videos/${videoId}/captions`);
}
/** Puts the video at the front of the subtitles queue (again, when it already has them). */
export function requestVideoCaptions(videoId: string): Promise<VideoCaptionState> {
  return requestJson(`${platformCatalog}/videos/${videoId}/captions`, { method: 'POST', body: '{}' });
}
/** Turns the subtitles of the video off in the player (the file stays) or back on. */
export function setVideoCaptionsDisabled(videoId: string, disabled: boolean): Promise<VideoCaptionState> {
  return requestJson(`${platformCatalog}/videos/${videoId}/captions/disabled`, { method: 'PUT', body: JSON.stringify({ disabled }) });
}
/** The subtitles file (WebVTT) of the video, also when they are turned off. */
export async function getVideoCaptionsFile(videoId: string, language = 'pt-BR'): Promise<Blob> {
  const response = await request(videoCaptionsUrl(videoId, language));
  return new Blob([await response.text()], { type: 'text/vtt' });
}
/** Puts the translation of the video's subtitles in the queue (again, when it has one). */
export function requestVideoTranslation(videoId: string, language: string): Promise<VideoCaptionState> {
  return requestJson(`${videoCaptionsUrl(videoId, language)}/translate`, { method: 'POST', body: '{}' });
}
/** Where the dubbed sound of a video is, for the operation to listen to. */
export const videoDubUrl = (videoId: string, language: string) => `${platformCatalog}/videos/${videoId}/dubs/${encodeURIComponent(language)}`;
/** Puts the dub of the video in the queue (again, when it has one): spoken from its subtitles in that language. */
export function requestVideoDub(videoId: string, language: string, voice: DubVoice = 'female'): Promise<VideoCaptionState> {
  return requestJson(videoDubUrl(videoId, language), { method: 'POST', body: JSON.stringify({ voice }) });
}
/**
 * "Passar na frente": what the video waits for in the queue (its subtitles or translation in `language`, or its dub)
 * goes before everything else, right after the item being made now.
 */
export function putVideoInQueueFront(videoId: string, language: string, dub = false): Promise<VideoCaptionState> {
  return requestJson(`${platformCatalog}/videos/${videoId}/queue/front`, { method: 'POST', body: JSON.stringify({ language, dub }) });
}
/** Sends a corrected .vtt in one language: shown as it is, and kept by the automatic translation. */
export async function uploadVideoCaptions(videoId: string, language: string, file: File): Promise<VideoCaptionState> {
  return requestJson(videoCaptionsUrl(videoId, language), { method: 'PUT', body: await file.text(), headers: { 'Content-Type': 'text/vtt' } });
}
/** Every video with Portuguese subtitles and no translation yet goes to the queue. */
export function translateMissingCaptions(language: string): Promise<{ asked: number; progress: CaptionProgress }> {
  return requestJson(`${platformCatalog}/captions/translate`, { method: 'POST', body: JSON.stringify({ language }) });
}
/** One video in the breakdown of the subtitles queue. */
export interface VideoCaptionItem {
  videoId: string;
  title: string;
  durationMilliseconds: number;
  status: VideoCaptionState['status'];
  error: string | null;
  attempts: number;
  updatedAt: string | null;
}
export function listVideoCaptions(): Promise<VideoCaptionItem[]> {
  return requestJson(`${platformCatalog}/captions/videos`);
}
export function getCaptionProgress(): Promise<CaptionProgress> {
  return requestJson(`${platformCatalog}/captions/progress`);
}
export function setCaptionsPaused(paused: boolean): Promise<CaptionProgress> {
  return requestJson(`${platformCatalog}/captions/paused`, { method: 'PUT', body: JSON.stringify({ paused }) });
}
export async function deleteCompanyVideo(videoId: string): Promise<void> {
  await request(`${companyVideos}/${videoId}`, { method: 'DELETE' });
}

/** The assuntos (a classification, like a genre) each library video is in. */
export interface VideoSubjects { videoId: string; subjectIds: string[] }
/** The fixed list of assuntos (a classification of the videos, only a filter). */
export interface VideoSubject { id: string; name: string }
export function listVideoSubjects(): Promise<VideoSubjects[]> {
  return requestJson<VideoSubjects[]>('/api/platform/catalog/video-subjects');
}
export function setVideoSubjects(videoId: string, subjectIds: string[]): Promise<VideoSubjects> {
  return requestJson<VideoSubjects>(`/api/platform/catalog/videos/${videoId}/subjects`, { method: 'PUT', body: JSON.stringify({ subjectIds }) });
}

/** Many videos at once: `add` is put on every one, `remove` taken from every one, the rest stays. */
export interface BulkVideoChange { videoIds: string[]; add: string[]; remove: string[] }
export function changeVideosSubjects(change: BulkVideoChange): Promise<void> {
  return request('/api/platform/catalog/videos/subjects', { method: 'PUT', body: JSON.stringify(change) }).then(() => undefined);
}
/** The companies a video is private to; a video that is not listed is public. */
export interface VideoCompanies { videoId: string; companyIds: string[] }
export function listVideoCompanies(): Promise<VideoCompanies[]> {
  return requestJson<VideoCompanies[]>('/api/platform/catalog/video-companies');
}
export function changeVideosCompanies(change: BulkVideoChange): Promise<void> {
  return request('/api/platform/catalog/videos/companies', { method: 'PUT', body: JSON.stringify(change) }).then(() => undefined);
}

export function setPlatformCourseVideos(
  courseId: string,
  videoIds: string[],
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`/api/platform/catalog/courses/${courseId}/videos`, {
    method: 'PUT',
    body: JSON.stringify({ videoIds }),
  });
}

export function listPlatformLibraryVideos(): Promise<PlatformLibraryVideo[]> {
  return requestJson<PlatformLibraryVideo[]>('/api/platform/catalog/videos');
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

async function startVideoUpload(file: File): Promise<VideoUploadStart> {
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

function abortError(): DOMException {
  return new DOMException('O envio foi cancelado.', 'AbortError');
}

/**
 * Sends a body and reports how much of it went out. fetch has no upload progress, so with
 * onProgress the request goes through XMLHttpRequest and comes back as a Response.
 */
function sendBody(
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

async function uploadVideoMultipart(
  title: string,
  durationMilliseconds: number,
  file: File,
  courseId: string | undefined,
  options: UploadProgressOptions,
): Promise<PlatformCourseVideo> {
  const formData = new FormData();
  formData.append('title', title);
  formData.append('durationMilliseconds', String(durationMilliseconds));
  formData.append('video', file);
  const path = courseId
    ? `/api/platform/catalog/courses/${courseId}/videos`
    : uploadBase;
  if (!options.onProgress) {
    return requestJson<PlatformCourseVideo>(path, { method: 'POST', body: formData, signal: options.signal });
  }

  const headers = new Headers({ Accept: 'application/json', 'X-CSRF-TOKEN': await currentAntiforgeryToken() });
  let response: Response;
  try {
    response = await sendBody(path, { method: 'POST', body: formData, headers, credentials: 'include' }, options);
  } catch (error) {
    if (options.signal?.aborted) throw error;
    reportFailedRequest('POST', path, error);
    throw new ApiError('Não foi possível enviar o vídeo. Verifique a conexão e tente de novo.', 0);
  }
  if (response.status >= 500) reportFailedRequest('POST', path, response.status);
  if (!response.ok) throw await readError(response);
  return response.json() as Promise<PlatformCourseVideo>;
}

export async function uploadPlatformVideo(
  title: string,
  durationMilliseconds: number,
  file: File,
  courseId?: string,
  options: UploadProgressOptions = {},
): Promise<PlatformCourseVideo> {
  const start = await startVideoUpload(file);
  if (options.signal?.aborted) throw abortError();
  if (start.mode !== 'direct') {
    return uploadVideoMultipart(title, durationMilliseconds, file, courseId, options);
  }

  // The bucket is another origin: no cookies and no CSRF header, only what the signed URL asks for.
  let put: Response;
  try {
    put = await sendBody(start.uploadUrl, {
      method: 'PUT',
      body: file,
      headers: new Headers(start.headers),
      credentials: 'omit',
    }, options);
  } catch (error) {
    if (options.signal?.aborted) throw error;
    // network failure or a CORS refusal: the browser only says "Failed to fetch"
    throw new ApiError('Não foi possível enviar o vídeo. Verifique a conexão e tente de novo.', 0);
  }
  if (!put.ok) {
    throw new ApiError('Não foi possível enviar o vídeo. Verifique a conexão e tente de novo.', put.status);
  }

  return requestJson<PlatformCourseVideo>(
    `${uploadBase}/uploads/${start.videoId}/complete`,
    {
      method: 'POST',
      body: JSON.stringify({ title, durationMilliseconds, courseId: courseId ?? null }),
    },
  );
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

export function createExternalPlatformVideo(data: {
  provider: 'YouTube' | 'Vimeo';
  url: string;
  title: string;
  durationMilliseconds: number | null;
}): Promise<PlatformCourseVideo> {
  return requestJson<PlatformCourseVideo>('/api/platform/catalog/videos/external', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

/** A YouTube or Vimeo video of the company's own, by its link: it joins the company's videos. */
export function createCompanyExternalVideo(data: Parameters<typeof createExternalPlatformVideo>[0]): Promise<PlatformCourseVideo> {
  return requestJson<PlatformCourseVideo>('/api/admin/company-videos/external', { method: 'POST', body: JSON.stringify(data) });
}

/** The games in the middle of a video, in one training: the same video in another training keeps its own. */
export function setVideoCheckpoints(
  courseId: string,
  videoId: string,
  items: VideoCheckpoint[],
): Promise<PlatformCourseVideo> {
  return requestJson<PlatformCourseVideo>(`${editorBase}/courses/${courseId}/videos/${videoId}/checkpoints`, {
    method: 'PUT',
    body: JSON.stringify({ items }),
  });
}
/** A video the person liked, with the feedback of the like when they wrote one. */
export interface MyVideoReaction { lessonId: string; liked: boolean; comment: string | null; commentedAt: string | null }
export const listMyVideoReactions = (): Promise<MyVideoReaction[]> => requestJson<MyVideoReaction[]>('/api/learning/video-reactions');
