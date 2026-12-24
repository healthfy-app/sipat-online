import { platformCatalog, request, requestJson } from './http';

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
  /** What it was asked in. */
  voice?: DubCasting;
  /** Who speaks, when each one has a voice of their own; empty: a single voice, or nobody told apart yet. */
  people: DubPerson[];
}
/** The voice of somebody. */
export type DubVoice = 'female' | 'male';
/** What a dub is asked in: a voice for each person, or one for everybody. */
export type DubCasting = 'each' | DubVoice;
/** One person of a dub: numbered from 1 as they start to speak; `speaksAt` is the second of their first words. */
export interface DubPerson { number: number; voice: DubVoice; speaksAt: number }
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
export function requestVideoDub(videoId: string, language: string, voice: DubCasting = 'each'): Promise<VideoCaptionState> {
  return requestJson(videoDubUrl(videoId, language), { method: 'POST', body: JSON.stringify({ voice }) });
}
/** Changes the voice of one person of the dub, which goes to the queue again. */
export function recastDubPerson(videoId: string, language: string, person: number, voice: DubVoice): Promise<VideoCaptionState> {
  return requestJson(`${videoDubUrl(videoId, language)}/people/${person}`, { method: 'PUT', body: JSON.stringify({ voice }) });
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
