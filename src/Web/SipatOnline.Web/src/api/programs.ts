import type { CourseCategory, PlatformCourse } from './catalog';
import type { GameModule } from './games';
import { getCompanyAdministrationId, request, requestJson } from './http';
import type { AudienceTarget } from './registry';
import type { PlatformLibraryVideo, VideoSubject, VideoSubjects } from './videos';

/**
 * A day of a SIPAT program, as in the "Seletor de módulos" sheet: a title or slogan, an optional date,
 * a main subject, the videos picked for the day (in order) and its games, quizzes or forms.
 */
export interface ProgramDay {
  /** Stable across edits; absent on a day that was never saved. */
  id?: string;
  title: string;
  /** yyyy-MM-dd */
  date: string | null;
  subject: string | null;
  videoIds: string[];
  gameIds: string[];
  /** Read only, from a training: where each game opens in the day, as the participant gets it. */
  gamePlaces?: ProgramGamePlace[] | null;
}
/** A game of a day opens after `afterVideo` of the day's videos (0: before the first). */
export interface ProgramGamePlace { gameId: string; afterVideo: number }

/** What a day of a SIPAT can be made of: published themes, library videos and games. Read only, for the company's administrator and the operator. */
export interface SipatCatalog { courses: PlatformCourse[]; videos: PlatformLibraryVideo[]; games: GameModule[]; categories?: CourseCategory[]; subjects?: VideoSubject[]; videoSubjects?: VideoSubjects[] }
export function getSipatCatalog(): Promise<SipatCatalog> {
  return requestJson<SipatCatalog>('/api/admin/sipat-catalog');
}
/** A training as its card shows it: how much it has, how long it runs and its cover (null when it has none). */
export interface SipatPlanSummary {
  sipatEventId: string; days: number; videos: number; courseId?: string; durationMilliseconds?: number; coverVersion?: number | null; targets?: AudienceTarget[];
  /** Its days open to the participants each on its own date. */
  opensByDay?: boolean;
  /** False: it also reaches others, so whoever is signed in (a coordinator) sees it and does not change it. */
  own?: boolean;
}
/** Deletes a training that was never delivered; one that was published stays in the history. */
export async function deleteSipat(sipatId: string): Promise<void> {
  await request(`/api/admin/sipats/${sipatId}`, { method: 'DELETE' });
}
export function listSipatPlans(): Promise<SipatPlanSummary[]> {
  return requestJson<SipatPlanSummary[]>('/api/admin/sipat-plans');
}
export async function getSipatPlan(sipatId: string): Promise<ProgramDay[]> {
  return tidyDays(await requestJson<ProgramDay[]>(`/api/admin/sipats/${sipatId}/plan`));
}
/**
 * `endsOn`: the limit date (the last day the training can be taken); left out, the limit stays as it is; null, it ends with its last day.
 * `opensByDay`: the days open to the participants each on its own date; left out, it stays as it is.
 */
export async function saveSipatPlan(sipatId: string, days: ProgramDay[], endsOn?: string | null, opensByDay?: boolean): Promise<ProgramDay[]> {
  const body = endsOn === undefined ? { days, opensByDay } : { days, endsOn, setLimit: true, opensByDay };
  return tidyDays(await requestJson<ProgramDay[]>(`/api/admin/sipats/${sipatId}/plan`, { method: 'PUT', body: JSON.stringify(body) }));
}
/** The days of a template (a training of the operation, of no company): the same board of days. */
export async function getTemplateDays(courseId: string): Promise<ProgramDay[]> {
  return tidyDays(await requestJson<ProgramDay[]>(`/api/platform/catalog/courses/${courseId}/days`));
}
export async function saveTemplateDays(courseId: string, days: ProgramDay[], endsOn: string | null, opensByDay: boolean): Promise<ProgramDay[]> {
  return tidyDays(await requestJson<ProgramDay[]>(`/api/platform/catalog/courses/${courseId}/days`, { method: 'PUT', body: JSON.stringify({ days, endsOn, opensByDay }) }));
}
/** When a training can be taken: its limit date, when it has one of its own ("2026-12-10"), and whether its days open each on its date. */
export async function getTrainingSchedule(courseId: string): Promise<{ endsOn: string | null; opensByDay: boolean }> {
  const schedule = await requestJson<{ endsOn: string | null; opensByDay?: boolean }>(`/api/platform/catalog/courses/${courseId}/days/limit`);
  return { endsOn: schedule.endsOn ?? null, opensByDay: schedule.opensByDay === true };
}
export async function copySipatPlan(sipatId: string, sourceId: string): Promise<ProgramDay[]> {
  return tidyDays(await requestJson<ProgramDay[]>(`/api/admin/sipats/${sipatId}/plan/copy-from/${sourceId}`, { method: 'POST', body: '{}' }));
}
/** A training of the operation, as the company would have it: whole, each part a day, still without dates. */
export interface ReadyTraining {
  courseId: string; title: string; coverUrl: string | null; days: { title: string; videoIds: string[] }[]; videos: number; durationMilliseconds: number;
  /** The operation made it to open each day on its own date; who takes it may say otherwise. */
  opensByDay?: boolean;
}
export async function listReadyTrainings(): Promise<ReadyTraining[]> {
  const ready = await requestJson<ReadyTraining[]>('/api/admin/sipats/ready');
  // an <img> cannot say which company the operation is in: it loads the cover from its own route
  return getCompanyAdministrationId() === null ? ready
    : ready.map(item => ({ ...item, coverUrl: item.coverUrl?.replace('/api/admin/sipat-catalog/courses/', '/api/platform/catalog/courses/') ?? null }));
}
/** One of them taken: its days dated from the first, published at once. Every plan can. */
export async function takeReadyTraining(choice: { courseId: string; startsOn: string; endsOn?: string | null; weekdaysOnly: boolean; opensByDay: boolean }): Promise<string> {
  return (await requestJson<{ id: string }>('/api/admin/sipats/from-ready', { method: 'POST', body: JSON.stringify(choice) })).id;
}
/** Publishes the SIPAT (one at a time per company) and delivers each day to the participants. */
export function launchSipat(sipatId: string): Promise<ProgramApplication> {
  return requestJson<ProgramApplication>(`/api/admin/sipats/${sipatId}/plan/launch`, { method: 'POST', body: '{}' });
}
function tidyDays(days: ProgramDay[]): ProgramDay[] {
  return (days ?? []).map(day => ({ ...day, title: day.title ?? '', date: day.date ?? null, subject: day.subject ?? null, videoIds: day.videoIds ?? [], gameIds: day.gameIds ?? [] }));
}
export interface ProgramApplication {
  /** The training is over: the days somebody started stayed as they were. */
  over?: boolean;
  days: number;
  created: number;
  /** Days nobody had started, refreshed with the program's current content. */
  updated: number;
  /** Days left as they were because participants already have progress in them. */
  kept: number;
}

/** A SIPAT's week opened in the video editor: a copy training whose Títulos are the days of that SIPAT. */
export interface SipatWeek {
  courseId: string; sipatEventId: string; tenantId: string; sipatTitle: string; companyName: string; sipatStatus?: 'Draft' | 'Published' | 'Cancelled';
  startsAt?: string; endsAt?: string; days?: number;
}
export function listSipatWeeks(): Promise<SipatWeek[]> {
  return requestJson<SipatWeek[]>('/api/platform/catalog/sipat-weeks');
}
/** Writes the SIPAT's days into its week copy (made the first time) and gives the training to open in the editor. */
export function openSipatWeek(sipatId: string): Promise<{ courseId: string }> {
  return requestJson<{ courseId: string }>(`/api/admin/sipats/${sipatId}/week`, { method: 'POST' });
}
