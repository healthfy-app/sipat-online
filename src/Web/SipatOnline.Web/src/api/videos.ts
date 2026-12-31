import { reportFailedRequest } from '@/lib/telemetry';
import type { VideoCaptionState } from './captions';
import { editorBase } from './catalog';
import { currentAntiforgeryToken } from './antiforgery';
import { ApiError, readError } from './apiError';
import { companyEditorLinks, platformCatalog, request, requestJson } from './http';
import { readPart, type Part, type PartAsked } from './query';
import { type UploadProgressOptions, abortError, sendBody, startVideoUpload, uploadBase } from './uploads';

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

export const companyVideos = '/api/admin/company-videos';

/** A training a video of the library is in: a company's, on its dates, or a model of the operation, which has neither. */
export interface UsingTraining {
  id: string; title: string; sipatEventId: string | null; companyId: string | null; company: string | null; startsAt: string | null; endsAt: string | null;
}
/** The trainings behind "used in N" of a video, in every company. */
export const listTrainingsWithVideo = (videoId: string, part: PartAsked) => trainingsUsing(`videos/${videoId}`, part);
/** The trainings behind "used N times" of a game. */
export const listTrainingsWithGame = (gameId: string, part: PartAsked) => trainingsUsing(`modules/${gameId}`, part);
const trainingsUsing = (what: string, part: PartAsked): Promise<Part<UsingTraining>> =>
  readPart<Omit<UsingTraining, 'id'> & { courseId: string }>(`${platformCatalog}/${what}/trainings`, { ...part }, row => row.courseId);

/** A training of the company that has one of its videos. */
export interface CompanyVideoTraining { id: string; title: string; startsAt: string; endsAt: string }
/** A video the company sent, and the company's trainings that have it. */
export interface CompanyVideo { video: PlatformCourseVideo; trainings: CompanyVideoTraining[] }
export interface CompanyVideos { videos: CompanyVideo[]; usedBytes: number; quotaBytes: number; termsAccepted: boolean; canSend: boolean }
export async function listCompanyVideos(): Promise<CompanyVideos> {
  return companyEditorLinks(await requestJson<CompanyVideos>(`${companyVideos}/`));
}
/** The company says, once, that what it sends is its own to use. */
export async function acceptCompanyVideoTerms(): Promise<void> {
  await request(`${companyVideos}/terms`, { method: 'POST', body: '{}' });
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
/**
 * "Passar na frente": what the video waits for in the queue (its subtitles or translation in `language`, or its dub)
 * goes before everything else, right after the item being made now.
 */
export function putVideoInQueueFront(videoId: string, language: string, dub = false): Promise<VideoCaptionState> {
  return requestJson(`${platformCatalog}/videos/${videoId}/queue/front`, { method: 'POST', body: JSON.stringify({ language, dub }) });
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

export function listPlatformLibraryVideos(): Promise<PlatformLibraryVideo[]> {
  return requestJson<PlatformLibraryVideo[]>('/api/platform/catalog/videos');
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
