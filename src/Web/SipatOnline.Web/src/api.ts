import type { PlayerQualitySummary } from '@sipat/video-player';
import { fitPicture } from './pictures/fitPicture';
import { reportFailedRequest } from './telemetry';

export interface TenantBranding {
  tenantKey: string;
  tenantName: string;
  logoReference: string | null;
  primaryColor: string;
  secondaryColor: string;
  customDomain: string | null;
  bannerReference?: string | null;
  /** The address is the operation's own, whatever look came with it (the operator inside a company gets the company's). */
  platformPortal?: boolean;
  /** The company has the 3D character on, as every company starts; the operation turns it off, and each person's avatar is its picture. */
  avatar3d?: boolean;
}

/** What an account is in a company: each level is above the ones before it, and everyone is also a collaborator. */
export type CompanyLevel = 'Collaborator' | 'Coordinator' | 'Administrator' | 'Operation';
/** What whoever is signed in may do about an account: nothing, see it, correct its record, change the account itself. Each brings the ones before it. */
export type AccountPower = 'None' | 'See' | 'Record' | 'Account';
export interface CoordinatedUnit { id: string; name: string }

export interface IdentitySession {
  id: string;
  loginIdentifier: string;
  displayName: string;
  level: CompanyLevel;
  /** The units they coordinate; none for who reaches the whole company, or nobody. */
  coordinates: CoordinatedUnit[];
  /** What they may do, as the server says it: the pages ask this, and know nothing of levels. */
  can: {
    /** Takes the trainings. */
    learn: boolean;
    /** Administrates the company, or at least one unit of it. */
    manage: boolean;
    wholeCompany: boolean;
    /** Chooses who coordinates each unit. */
    delegate: boolean;
    /** Is of SIPAT Online. */
    operate: boolean;
  };
  /** Where the video files come from: the address of the storage, or null when our own server hands them over. */
  videoStorageOrigin?: string | null;
}

export interface PlatformCompany {
  id: string;
  key: string;
  name: string;
  createdAt: string;
  isActive: boolean;
}

/** The plans sold on the site. The company sees its own plan; only the operator changes it. */
export type CompanyPlan = 'Bronze' | 'Prata' | 'Ouro' | 'Diamante';

export interface PlatformCompanyOverview extends PlatformCompany {
  plan?: CompanyPlan;
  employeeCount: number;
  administratorCount: number;
  totalUserCount: number;
  /** The company's portal logo; absent when it has none. */
  logoReference?: string | null;
  /** How many participants the company may have, as it was sold; absent or null is no limit. */
  maxPeople?: number | null;
  /** The company has the 3D character on, as every company starts. */
  avatar3d?: boolean;
}

export interface PlatformCompanyEmployee {
  id: string;
  loginIdentifier: string;
  displayName: string;
  isActive: boolean;
  progressPercentage: number;
  completedLessonCount: number;
  lessonCount: number;
  /** Where the person is; null when they are of no unit (or sector). */
  unitName?: string | null;
  sectorName?: string | null;
  unitId?: string | null;
  level?: CompanyLevel;
}

export interface PlatformCompanyEmployeePage {
  companyId: string;
  companyKey: string;
  companyName: string;
  items: PlatformCompanyEmployee[];
  offset: number;
  limit: number;
  totalCount: number;
}

export type PlatformCourseStatus = 'Draft' | 'Published';
export type GamificationGameType = 'Quiz' | 'RiskSpotting' | 'Puzzle' | 'Memory' | 'Scenario' | 'Ordering' | 'SafeOrRisky';

export interface PlatformCourse {
  id: string;
  title: string;
  description: string | null;
  createdAt: string;
  status: PlatformCourseStatus;
  gamificationEnabled: boolean;
  gameType: GamificationGameType;
  videos: PlatformCourseVideo[];
  modules: CourseModulePlacement[];
  coverUrl: string | null;
  lessons?: PlatformCourseLesson[];
  categoryId?: string | null;
  /** The company the training belongs to; absent or null for a model of Conteúdo. */
  tenantId?: string | null;
  /** A model offered whole as a ready SIPAT: what a Bronze company picks. */
  isReadySipat?: boolean;
  /** Its days open to the participants each on its own date. */
  opensByDay?: boolean;
}

export interface PlatformCourseLesson {
  id: string;
  title: string;
  description: string | null;
  videoIds: string[];
}

export interface CourseLessonDraft {
  id: string | null;
  title: string;
  description: string | null;
  videos: { videoId: string; title: string | null }[];
}

export interface CourseModulePlacement {
  moduleId: string;
  afterVideoCount: number;
}

export interface VideoCheckpoint {
  timeMilliseconds: number;
  moduleId: string;
}

/** How hard a game plays; medium is how every game was before the levels. */
export type GameDifficulty = 'Easy' | 'Medium' | 'Hard';

export interface GameQuestion {
  text: string;
  options: string[];
  correctIndex: number;
}

export interface GameModule {
  /** The company the game belongs to (its own, private to it); absent or null for the operation's. */
  tenantId?: string | null;
  /** That company's name, in the operation's list. */
  companyName?: string | null;
  id: string;
  title: string;
  gameType: GamificationGameType;
  questions: GameQuestion[];
  createdAt: string;
  usageCount: number;
  content?: GameContent | null;
  /** The points made in this game count for the company's ranking. */
  countsForRanking?: boolean;
  difficulty?: GameDifficulty;
  /** Of the company's own games: false for the ones whoever is signed in may only use and copy. */
  canChange?: boolean;
}

export interface GameContent {
  imageUrl: string | null;
  items: string[] | null;
  pairs: { first: string; second: string }[] | null;
  risks: { label: string; x: number; y: number; width: number; height: number }[] | null;
  columns: number;
  /** Seguro ou arriscado: situations the participant judges. */
  cards?: GameCard[] | null;
}

export interface GameCard { text: string; safe: boolean; explanation: string | null }

export interface GameModuleData {
  title: string;
  gameType: GamificationGameType;
  questions: GameQuestion[];
  content?: GameContent | null;
  /** Absent on a save: the game keeps what it had. */
  countsForRanking?: boolean;
  difficulty?: GameDifficulty;
}

export interface LearningActivity {
  id: string;
  module: GameModule;
  afterVideoCount: number;
  lessonId: string | null;
  timeMilliseconds: number | null;
  outcome: 'completed' | 'skipped' | null;
}

export interface ParticipationCertificate {
  id: string; participantName: string; companyName: string; eventTitle: string;
  startsAt: string; endsAt: string; durationMilliseconds: number; issuedAt: string;
  isDemonstration: boolean;
}

export interface CertificateEligibility {
  sipatEventId: string; eventTitle: string; totalCourses: number; completedCourses: number;
  isEligible: boolean; certificate: ParticipationCertificate | null; hasCompanyLogo: boolean;
  startsAt?: string; endsAt?: string;
}

export function getCompanyCertificateLogo(companyId: string): Promise<{ configured: boolean }> {
  return requestJson(`/api/platform/companies/${companyId}/learning/certificate-logo`);
}

export function saveCompanyCertificateLogo(companyId: string, file: File): Promise<{ configured: boolean }> {
  return requestJson(`/api/platform/companies/${companyId}/learning/certificate-logo`, {
    method: 'PUT', headers: { 'Content-Type': 'image/png' }, body: file,
  });
}

export function getLearningActivities(trackId: string): Promise<{ revisionId: string; items: LearningActivity[] }> {
  return requestJson(`/api/learning/tracks/${trackId}/activities`);
}

/** What a finished game gave: its points and stars, and each question as it was answered (for the ranking and the company's numbers). */
export interface ActivityResult { score: number; stars: number; answers?: { index: number; correct: boolean; chosen?: number | null }[] }

/**
 * A checkpoint outcome names its lesson: the server refuses it (409 `learning.activity.stale`) when the list changed.
 * `gameId` is the game that was on screen: the company may change the day meanwhile, and the answer goes to that game.
 */
export function saveLearningActivityOutcome(trackId: string, activityId: string, outcome: string, lessonId?: string, result?: ActivityResult, gameId?: string): Promise<{ saved: boolean }> {
  return requestJson(`/api/learning/tracks/${trackId}/activities/${activityId}/outcome`, {
    method: 'PUT', body: JSON.stringify({
      outcome, ...(lessonId ? { lessonId } : {}), ...(gameId ? { gameId } : {}),
      ...(result ? { score: result.score, stars: result.stars, answers: result.answers ?? [] } : {}),
    }),
  });
}

/** What the participant says of a game on its result screen: liked it, did not, or took it back (null). */
export function saveLearningActivityReaction(trackId: string, activityId: string, liked: boolean | null, gameId?: string): Promise<{ saved: boolean }> {
  return requestJson(`/api/learning/tracks/${trackId}/activities/${activityId}/reaction`, { method: 'PUT', body: JSON.stringify({ liked, ...(gameId ? { gameId } : {}) }) });
}

// ---------- the games ranking

export type RankingBy = 'people' | 'sector' | 'unit';
export type RankingScope = 'all' | 'unit' | 'sector';
export type RankingPeriod = 'all' | 'week' | 'today';

/** What every answer of the participant's ranking says first: what was asked, and what this person can ask for. */
export interface RankingHead {
  visible: true; showGroups: boolean; prize: string | null; by: RankingBy; scope: RankingScope; period: RankingPeriod;
  myUnit: string | null; mySector: string | null; canScopeUnit: boolean; canScopeSector: boolean; hasUnits: boolean; hasSectors: boolean;
}
export interface RankingPerson { position: number; name: string; unit: string | null; sector: string | null; points: number; stars: number; isMe: boolean; picture?: string | null;
  /** The three of the podium only: the character of the library they chose, if any. */
  avatar?: string | null }
export interface RankingGroup { position: number; name: string; within: string | null; members: number; players: number; average: number; isMine?: boolean }
/** The participant's ranking. `visible: false`: the company closed it. The lists bring the first ten and, further down, this person and their neighbours. */
export type ParticipantRanking =
  | { visible: false }
  | {
    visible?: undefined; head: RankingHead; ranked: number; participants?: number;
    /** The participant's own card; no position while they have no points. */
    me?: { position: number | null; points: number; stars: number; games: number;
      /** The character of the library they chose (see learning/buddy/catalog.ts), if any. */
      avatar?: string | null; ahead: { name: string; points: number } | null } | null;
    people?: RankingPerson[];
    best?: number; myGroup?: RankingGroup | null; groups?: RankingGroup[];
  };

/** `top`: how many of the first ones come; the participant opens more by tapping the dots. */
export function getRanking(by: RankingBy = 'people', scope: RankingScope = 'all', period: RankingPeriod = 'all', top = 10): Promise<ParticipantRanking> {
  return requestJson<ParticipantRanking>(`/api/learning/ranking?by=${by}&scope=${scope}&period=${period}&top=${top}`);
}

export interface CompanyRankingPerson { position: number; id: string; name: string; unit: string | null; sector: string | null; games: number; stars: number; points: number }
export interface CompanyRankingGroup { position: number; unitId: string | null; sectorId: string | null; name: string; within: string | null; members: number; players: number; points: number; average: number }
/** The company's ranking: its numbers, one page of the people in order, and every sector and unit. */
export interface CompanyRanking {
  participants: number; players: number; games: number; stars: number; points: number; found: number;
  people: CompanyRankingPerson[]; sectors: CompanyRankingGroup[]; units: CompanyRankingGroup[];
}
export interface CompanyRankingQuery { place?: Place; sectorId?: string | null; period?: RankingPeriod; q?: string; skip?: number; take?: number }

const rankingQuery = (query: Record<string, string | number | null | undefined>) => {
  const text = Object.entries(query).filter(([, value]) => value !== null && value !== undefined && value !== '')
    .map(([key, value]) => `${key}=${encodeURIComponent(String(value))}`).join('&');
  return text ? `?${text}` : '';
};

export function getCompanyRanking(query: CompanyRankingQuery = {}): Promise<CompanyRanking> {
  const { place, ...rest } = query;
  return requestJson<CompanyRanking>(`/api/admin/learning/ranking${rankingQuery({ ...placeParams(place), ...rest })}`);
}

export interface QuestionMetric { index: number; text: string; answered: number; correct: number; options: { text: string; count: number; correct: boolean }[] }
/** How a game went for the company: who played, how well, whether they liked it, and each of its questions at the first try. */
export interface GameMetric {
  id: string; title: string; gameType: GamificationGameType; countsForRanking: boolean; players: number; averageStars: number;
  averagePoints: number; likes: number; dislikes: number; questions: QuestionMetric[];
}
export function getCompanyGameMetrics(place?: Place, sectorId?: string | null): Promise<GameMetric[]> {
  return requestJson<GameMetric[]>(`/api/admin/learning/ranking/games${rankingQuery({ ...placeParams(place), sectorId })}`);
}

/** How a game of the library goes in every company together (the operation's list). */
export interface LibraryGameMetric { id: string; players: number; averageStars: number; likes: number; dislikes: number }
export function getLibraryGameMetrics(): Promise<LibraryGameMetric[]> {
  return requestJson<LibraryGameMetric[]>(`${platformCatalog}/modules/metrics`);
}

/** What the company lets its participants see of the ranking. */
export interface RankingSettings { visible: boolean; showGroups: boolean; firstNameOnly: boolean; prize: string | null }
export function getRankingSettings(): Promise<RankingSettings> {
  return requestJson<RankingSettings>('/api/admin/learning/ranking/settings');
}
export function saveRankingSettings(settings: RankingSettings): Promise<RankingSettings> {
  return requestJson<RankingSettings>('/api/admin/learning/ranking/settings', { method: 'PUT', body: JSON.stringify(settings) });
}

export function listCertificates(): Promise<CertificateEligibility[]> {
  return requestJson('/api/learning/certificates');
}

export function issueCertificate(sipatId: string): Promise<ParticipationCertificate> {
  return requestJson(`/api/learning/sipats/${sipatId}/certificate`, { method: 'POST', body: '{}' });
}

export interface CompanyLearningCatalog {
  events: { id: string; title: string }[];
  courses: { trackId: string; sourceCourseId: string | null; title: string; sipatEventId: string }[];
}
export function requestCompanyLearning(companyId: string): Promise<CompanyLearningCatalog> {
  return requestJson(`/api/platform/companies/${companyId}/learning`);
}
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
export interface SipatProgram { id: string; title: string; days: ProgramDay[]; createdAt: string }
export interface SipatProgramData { title: string; days: ProgramDay[] }

/** Programs saved before days held videos come back without lists; they read as days with nothing in them. */
function tidyProgram(program: SipatProgram): SipatProgram {
  return {
    ...program,
    days: (program.days ?? []).map(day => ({
      ...day, title: day.title ?? '', date: day.date ?? null, subject: day.subject ?? null,
      videoIds: day.videoIds ?? [], gameIds: day.gameIds ?? [],
    })),
  };
}
export async function listSipatPrograms(): Promise<SipatProgram[]> {
  return (await requestJson<SipatProgram[]>('/api/platform/catalog/programs')).map(tidyProgram);
}
export async function createSipatProgram(data: SipatProgramData): Promise<SipatProgram> {
  return tidyProgram(await requestJson<SipatProgram>('/api/platform/catalog/programs', { method: 'POST', body: JSON.stringify(data) }));
}
export async function updateSipatProgram(programId: string, data: SipatProgramData): Promise<SipatProgram> {
  return tidyProgram(await requestJson<SipatProgram>(`/api/platform/catalog/programs/${programId}`, { method: 'PUT', body: JSON.stringify(data) }));
}
export async function deletePlatformCourse(courseId: string): Promise<void> {
  await request(`/api/platform/catalog/courses/${courseId}`, { method: 'DELETE' });
}
export async function deletePlatformVideo(videoId: string): Promise<void> {
  await request(`/api/platform/catalog/videos/${videoId}`, { method: 'DELETE' });
}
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
export async function deleteSipatProgram(programId: string): Promise<void> {
  await request(`/api/platform/catalog/programs/${programId}`, { method: 'DELETE' });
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
export function applyProgramToCompany(companyId: string, sipatId: string, programId: string): Promise<ProgramApplication> {
  return requestJson(`/api/platform/companies/${companyId}/learning/sipats/${sipatId}/programs/${programId}`, { method: 'POST', body: '{}' });
}

export function distributeCompanyCourse(companyId: string, sipatId: string, courseId: string): Promise<{ trackId: string }> {
  return requestJson(`/api/platform/companies/${companyId}/learning/sipats/${sipatId}/courses/${courseId}`, {
    method: 'POST', body: '{}',
  });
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

export interface PlatformCourseData {
  title: string;
  description: string | null;
  gamificationEnabled: boolean;
}

export interface PlatformCourseUpdate extends PlatformCourseData {
  status: PlatformCourseStatus;
  gameType: GamificationGameType;
}

export interface PlatformCompanyData {
  key: string;
  name: string;
  adminLoginIdentifier: string;
  adminDisplayName: string;
  adminPassword: string;
  plan?: CompanyPlan;
  maxPeople?: number | null;
}

export interface PlatformUserSummary {
  id: string;
  tenantId: string;
  tenantKey: string;
  tenantName: string;
  loginIdentifier: string;
  displayName: string;
  roles: string[];
  isActive: boolean;
  createdAt: string;
}

export interface PlatformUserProvisionData {
  tenantId: string;
  loginIdentifier: string;
  displayName: string;
  initialPassword: string;
  role: 'Participant' | 'ClientAdmin';
}

export interface ParticipantAccount {
  id: string;
  loginIdentifier: string;
  displayName: string;
  isActive: boolean;
  /** What they are in the company, and what whoever is signed in may do about them; the lists say it. */
  level?: CompanyLevel | null;
  power?: AccountPower | null;
}

export interface ParticipantAccountPage {
  offset: number;
  limit: number;
  totalCount: number;
  items: ParticipantAccount[];
}

export interface LearningTrackSummary {
  id: string;
  sipatEventId: string;
  title: string;
  description: string | null;
  revisionNumber: number;
  lessonCount: number;
  isPublished: boolean;
}

export interface LearningTrackDraft {
  trackId: string;
  sipatEventId: string;
  title: string;
  description: string | null;
  revisionId: string;
  revisionNumber: number;
  lessons: LearningDraftLesson[];
}

export interface LearningDraftLesson {
  id: string;
  title: string;
  description: string | null;
  providerAssetReference: string;
  position: number;
  durationMilliseconds: number;
}

export interface LearningLessonCreated {
  id: string;
  title: string;
  description: string | null;
  position: number;
  durationMilliseconds: number;
}

export interface LearningTrackData {
  title: string;
  description: string | null;
}

export interface LearningLessonData {
  title: string;
  description: string | null;
  providerAssetReference: string;
  durationMilliseconds: number;
}

export interface CreateParticipantData {
  loginIdentifier: string;
  displayName: string;
  initialPassword: string;
  role: 'Participant';
}

export interface SipatEvent {
  id: string;
  tenantId: string;
  title: string;
  description: string | null;
  startsAt: string;
  endsAt: string;
  status: 'Draft' | 'Published' | 'Cancelled';
  createdAt: string;
}

export interface SipatEventPage {
  offset: number;
  limit: number;
  totalCount: number;
  items: SipatEvent[];
}

export interface SipatEventData {
  title: string;
  description: string | null;
  startsAt: string;
  endsAt: string;
  /** Who it is for, saved with it when it is created: the groups; none of them is the whole company. A company with units creates none without saying it. */
  targets?: AudienceTarget[];
  /** Instead of the groups: the same ones of another training (the one it is a copy of). */
  audienceFrom?: string;
}

export interface LearningTrackCard {
  id: string;
  sipatEventId: string;
  title: string;
  description: string | null;
  revisionNumber: number;
  lessonCount: number;
  completedLessonCount: number;
  progressPercentage: number;
  coverUrl?: string | null;
  /** Day of the SIPAT program this course belongs to; absent when it was distributed on its own. */
  dayTitle?: string | null;
  dayPosition?: number | null;
  coursePosition?: number | null;
  /** yyyy-MM-dd, when the program gave the day a date. */
  dayDate?: string | null;
  /** Total length of the videos of the track. */
  durationMilliseconds?: number;
  /** The SIPAT (the year's week of training) the track belongs to. */
  sipatTitle?: string | null;
  sipatStartsAt?: string | null;
  sipatStatus?: 'Draft' | 'Published' | 'Cancelled' | null;
  sipatEndsAt?: string | null;
  /** The cover of the training, as its card in "Conteúdos" shows it; null when it has none. */
  sipatCoverUrl?: string | null;
  /** yyyy-MM-dd: when the day opens, in a training whose days open each on its own date; null when it is open since it was delivered. */
  opensOn?: string | null;
  /** It has not opened yet: it comes without its videos. */
  isLocked?: boolean;
}

export interface ParticipantOutcomes {
  completedActivities: number; skippedActivities: number;
  certificates: { id: string; eventTitle: string; issuedAt: string; isDemonstration: boolean }[];
}
export function getParticipantOutcomes(participantId: string, companyId?: string): Promise<ParticipantOutcomes> {
  return requestJson(companyId
    ? `/api/platform/companies/${companyId}/learning/participants/${participantId}/outcomes`
    : `/api/admin/learning/participants/${participantId}/outcomes`);
}

/** A certificate of the company, with where its person is now: the page puts it in the tree unit / sector / person. */
export interface CompanyCertificate {
  id: string;
  participantId: string;
  participantName: string;
  login: string;
  registrationNumber: string | null;
  isActive: boolean;
  unitId: string | null;
  unitName: string | null;
  sectorId: string | null;
  sectorName: string | null;
  /** The training it is for. */
  sipatEventId: string;
  eventTitle: string;
  issuedAt: string;
  isDemonstration: boolean;
  /** Its PDF is already kept in the archive (R2). */
  saved: boolean;
}

/** Every certificate the company's people were given; with a unit, only its people's. */
export function listCompanyCertificates(place?: Place): Promise<CompanyCertificate[]> {
  return requestJson<CompanyCertificate[]>(`/api/admin/learning/certificates${placeQuery(place, true)}`);
}

export interface PersonCertificate { id: string; sipatEventId: string; eventTitle: string; issuedAt: string; isDemonstration: boolean }
export interface CertificatePerson {
  participantId: string; participantName: string; login: string; registrationNumber: string | null; isActive: boolean;
  unitName: string | null; sectorName: string | null; count: number; latest: PersonCertificate;
}
/** A page of the "Certificados" page; `trainings` comes with the first page only. */
export interface CertificatePeople {
  people: CertificatePerson[]; total: number; certificates: number; more: boolean; trainings: { id: string; title: string }[] | null;
}

/** The people who have certificates, by name, 50 at a time; searched and counted by the server. */
export function listCertificatePeople(place: Place | undefined, { training, search, skip }: { training?: string | null; search?: string; skip?: number },
  signal?: AbortSignal): Promise<CertificatePeople> {
  const query = new URLSearchParams(placeParams(place));
  if (training) query.set('training', training);
  if (search?.trim()) query.set('search', search.trim());
  if (skip) query.set('skip', String(skip));
  const text = query.toString();
  return requestJson<CertificatePeople>(`/api/admin/learning/certificates/people${text ? `?${text}` : ''}`, { signal });
}

/** One person's certificates, the newest first. */
export function listPersonCertificates(participantId: string, training?: string | null): Promise<PersonCertificate[]> {
  return requestJson<PersonCertificate[]>(`/api/admin/learning/certificates/people/${participantId}${training ? `?training=${training}` : ''}`);
}

/**
 * Where a certificate's PDF is downloaded, or with `view` shown in the browser's own viewer (opened in a new tab). The
 * operator looking at a company (inside it, or on its pages in the operation) goes through the company's own address.
 */
/** Every certificate of the place, training and search the page shows, in one .zip. */
export async function downloadCertificatesZip(place: Place | undefined, { training, search }: { training?: string | null; search?: string }): Promise<Blob> {
  const query = new URLSearchParams(placeParams(place));
  if (training) query.set('training', training);
  if (search?.trim()) query.set('search', search.trim());
  const text = query.toString();
  return (await request(`/api/admin/learning/certificates/zip${text ? `?${text}` : ''}`)).blob();
}

export function certificatePdfUrl(certificateId: string, view = false): string {
  const companyId = adminCompany();
  const path = companyId
    ? `/api/platform/companies/${companyId}/learning/certificates/${certificateId}/pdf`
    : `/api/learning/certificates/${certificateId}/pdf`;
  return view ? `${path}?inline=true` : path;
}

export interface LearningParticipantProgress {
  participantId: string;
  loginIdentifier: string;
  displayName: string;
  trackId: string;
  trackTitle: string;
  assignedAt: string;
  lessonCount: number;
  completedLessonCount: number;
  progressPercentage: number;
  isCompleted: boolean;
  watchedMilliseconds?: number;
  completedAt?: string | null;
  lastAccessedAt?: string | null;
  /** The training the day belongs to. */
  sipatEventId?: string | null;
  sipatTitle?: string | null;
  sipatStartsAt?: string | null;
  sipatEndsAt?: string | null;
  sipatStatus?: string | null;
  /** Where the day comes in the training, from 1. */
  dayPosition?: number | null;
  /** The date the day opens on ("2026-12-07"), in a training whose days open each on its own. */
  opensOn?: string | null;
}

export interface LearningLessonProgress {
  id: string;
  title: string;
  description: string | null;
  position: number;
  durationMilliseconds: number;
  lastPlaybackPositionMilliseconds: number;
  watchedPercentage: number;
  isCompleted: boolean;
  completedAt: string | null;
  sectionTitle?: string | null;
  watchedMilliseconds?: number;
  /** An extra (YouTube or Vimeo): never counts for progress. Missing in payloads from before external videos. */
  isBonus?: boolean;
  provider?: 'YouTube' | 'Vimeo' | null;
  externalId?: string | null;
  /** The picture of the video, as the library shows it; missing when the video has none. */
  thumbnailUrl?: string | null;
}

export interface LearningExperience {
  track: LearningTrackCard;
  lessons: LearningLessonProgress[];
}

export interface LearningPlaybackSession {
  url: string;
  contentType: string | null;
  expiresAt: string;
  sessionId: string;
  isDevelopmentDemo: boolean;
  /** `fallbackUrl`: the same file through our server, for a network that does not reach the storage `url` points to. */
  sources?: { url: string; quality: '1080p' | '720p' | '480p' | null; fallbackUrl?: string | null }[];
  /** The subtitles the video has, one per language ("pt-BR" first); absent or empty: none yet. */
  captions?: { url: string; language: string; label: string }[];
  /** The dubbed sound the video has, one audio file per language; absent or empty: only the original. */
  audioTracks?: { url: string; language: string; label: string }[];
  /** Where the signs of Libras of the video are, when it has them. */
  signLanguageUrl?: string | null;
}


export interface LearningProgress {
  lessonId: string;
  lastPlaybackPositionMilliseconds: number;
  durationMilliseconds: number;
  watchedPercentage: number;
  isCompleted: boolean;
  firstStartedAt: string;
  lastAccessedAt: string;
  completedAt: string | null;
}

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly code?: string,
    /** Refused by the company's plan: the first plan that has it, and what it is. */
    public readonly plan?: CompanyPlan,
    public readonly feature?: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

let companyAdministrationId: string | null = null;

export function configureCompanyAdministration(companyId: string | null): void {
  companyAdministrationId = companyId;
}

const companyPage = /^\/platform\/companies\/([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})(?:\/|$)/i;

/**
 * The company whose admin routes the operation is calling: the one a screen set, or else the one in the address of the
 * operation's pages of a company (/platform/companies/{id}/…). The screen sets it in an effect, and React can run that
 * effect's cleanup while the page is still there (a page loading on demand hides and shows what is on screen): the
 * address does not change under the page, so a call made in that moment still goes to its company.
 * Only for /api/admin: the branding read with a company would paint the operation's own portal as that company.
 */
function adminCompany(): string | null {
  if (companyAdministrationId) return companyAdministrationId;
  return typeof window === 'undefined' ? null : companyPage.exec(window.location.pathname)?.[1] ?? null;
}

/**
 * The first calls of the portal are started by `public/boot.js` while the app is still downloading. Each answer is
 * taken once; a missing or failed one gives null, and the caller asks the usual way.
 */
async function takeBoot<T>(name: 'branding' | 'session' | 'home', read: (response: Response) => Promise<T | undefined>): Promise<T | undefined> {
  const boot = (globalThis as { __sipatBoot?: Record<string, Promise<Response> | undefined> }).__sipatBoot;
  const pending = boot?.[name];
  if (!boot || !pending) return undefined;
  boot[name] = undefined;
  try { return await read(await pending); } catch { return undefined; }
}
const okJson = async <T,>(response: Response): Promise<T | undefined> => (response.ok ? await response.json() as T : undefined);

export function getCompanyAdministrationId(): string | null {
  return companyAdministrationId;
}

/**
 * Runs one company-administration call for a company, from the operation's own list (which is in no company). The
 * call reads the company as it starts, so `action` must make a single request; chain several with one call each.
 */
export function inCompany<T>(companyId: string, action: () => Promise<T>): Promise<T> {
  const previous = companyAdministrationId;
  companyAdministrationId = companyId;
  try { return action(); } finally { companyAdministrationId = previous; }
}

async function readError(response: Response): Promise<ApiError> {
  let message = `Não foi possível concluir a solicitação (HTTP ${response.status}).`;

  let code: string | undefined;
  let plan: CompanyPlan | undefined;
  let feature: string | undefined;
  try {
    const problem = (await response.json()) as { detail?: string; title?: string; code?: string; plan?: CompanyPlan; feature?: string };
    message = problem.detail ?? problem.title ?? message;
    code = problem.code;
    if (response.status === 403) ({ plan, feature } = problem);
  } catch (error) {
    if (!(error instanceof SyntaxError)) {
      throw error;
    }
  }

  return new ApiError(message, response.status, code, plan, feature);
}

/** Said on the window when the server refuses a change because of the company's plan (see plans/PlanContext). */
export const planRequired = 'sipat:plan-required';
export interface PlanRefusal { plan: CompanyPlan; feature?: string }

async function getAntiforgeryToken(): Promise<string> {
  const response = await fetch('/api/identity/antiforgery', {
    credentials: 'include',
    headers: { Accept: 'application/json' },
  });

  if (!response.ok) {
    throw await readError(response);
  }

  const payload = (await response.json()) as { requestToken?: string };
  if (!payload.requestToken) {
    throw new Error('A API não retornou o token antifalsificação.');
  }

  return payload.requestToken;
}

/** Reused across writes: one GET /antiforgery per session instead of one per save. */
let cachedAntiforgeryToken: string | null = null;

/** The next write fetches a fresh token (the signed-in person changed or the session ended). */
export function forgetAntiforgeryToken(): void {
  cachedAntiforgeryToken = null;
}

async function currentAntiforgeryToken(): Promise<string> {
  return cachedAntiforgeryToken ?? (cachedAntiforgeryToken = await getAntiforgeryToken());
}

const antiforgeryRejectionTitle = 'Token antifalsificação inválido.';

async function isAntiforgeryRejection(response: Response): Promise<boolean> {
  if (response.status !== 400 || typeof response.clone !== 'function') return false;
  try {
    const problem = (await response.clone().json()) as { title?: string };
    return problem?.title === antiforgeryRejectionTitle;
  } catch {
    return false;
  }
}

async function request(
  path: string,
  init: RequestInit = {},
): Promise<Response> {
  const method = (init.method ?? 'GET').toUpperCase();
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json');
  const company = path.startsWith('/api/admin/chat/') && chatCompanyId ? chatCompanyId : path.startsWith('/api/admin/') ? adminCompany()
    : path.startsWith('/api/tenant/branding') || path.startsWith('/api/tenant/certificate-template') ? companyAdministrationId : null;
  if (company) headers.set('X-Sipat-Company', company);

  const writes = method !== 'GET' && method !== 'HEAD' && method !== 'OPTIONS';
  if (writes) {
    headers.set('X-CSRF-TOKEN', await currentAntiforgeryToken());
  }

  if (
    init.body &&
    !headers.has('Content-Type') &&
    !(typeof FormData !== 'undefined' && init.body instanceof FormData)
  ) {
    headers.set('Content-Type', 'application/json');
  }

  const send = async (): Promise<Response> => {
    try {
      return await fetch(path, {
        ...init,
        method,
        credentials: 'include',
        headers: new Headers(headers),
      });
    } catch (error) {
      reportFailedRequest(method, path, error);
      throw error;
    }
  };
  let response = await send();

  // The token is tied to the signed-in person: after a login, logout or expired session it is stale.
  // Fetch a fresh one and send once more.
  if (writes && await isAntiforgeryRejection(response)) {
    cachedAntiforgeryToken = null;
    headers.set('X-CSRF-TOKEN', await currentAntiforgeryToken());
    response = await send();
  }

  if (response.status >= 500) reportFailedRequest(method, path, response.status);
  if (!response.ok) {
    const error = await readError(response);
    // only for what someone tried to do: a page that merely reads what it has not shows its own locked face
    if (writes && error.plan) window.dispatchEvent(new CustomEvent<PlanRefusal>(planRequired, { detail: { plan: error.plan, feature: error.feature } }));
    throw error;
  }

  return response;
}

async function requestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const value = await (await request(path, init)).json() as T;
  // in a company's editor the links the server gives (cover, video file) go to the company's own routes
  return path.startsWith(`${trainingEditor}/`) ? companyEditorLinks(value) : value;
}

const platformCatalog = '/api/platform/catalog';
const trainingEditor = '/api/admin/training-editor';
let editorBase = platformCatalog;
/**
 * Where the video editor's calls go: the operation's catalog (Conteúdo), or the company's own training, which its
 * administrator edits inside what the plan allows. The page that opens the editor sets it and puts it back on leaving.
 */
export function setEditorScope(scope: 'platform' | 'company'): void {
  editorBase = scope === 'company' ? trainingEditor : platformCatalog;
}

/**
 * The links of the operation's catalog (cover, video file) as the company's own routes. The operation inside a
 * company keeps the catalog's links: an <img> or a <video> cannot send the company header the admin routes ask for.
 */
export function companyEditorLinks<T>(value: T): T {
  if (adminCompany()) return value;
  return JSON.parse(JSON.stringify(value).replaceAll(`${platformCatalog}/`, `${trainingEditor}/`)) as T;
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

/** What the company's plan lets it change in one of its trainings. */
export interface TrainingAccess { editDetails: boolean; editGrid: boolean; editActivities: boolean; uploadVideo: boolean; plan: string; /** False: it also reaches others, and is only seen. */ own?: boolean }
export interface TrainingEditorData { course: PlatformCourse; access: TrainingAccess; sipatId: string; sipatTitle: string; sipatStatus: string; unavailableVideoIds?: string[] }
/**
 * The cover of a company's training (PNG, JPEG or WebP, up to 2 MB), from its card or its page. It goes by the
 * company's own route, which the operation also uses while inside the company.
 */
export async function setTrainingCover(courseId: string, image: File): Promise<void> {
  const form = new FormData();
  // sent no larger than it is ever shown (see fitPicture): the cards and the participants' phones get a light picture
  form.append('cover', await fitPicture(image));
  await request(`${trainingEditor}/courses/${courseId}/cover`, { method: 'PUT', body: form });
}
export async function removeTrainingCover(courseId: string): Promise<void> {
  await request(`${trainingEditor}/courses/${courseId}/cover`, { method: 'DELETE' });
}

/** A company's training as its editor needs it: the content, and what the plan allows. */
export function getTrainingEditor(sipatId: string): Promise<TrainingEditorData> {
  return requestJson<TrainingEditorData>(`${trainingEditor}/sipats/${sipatId}`);
}

export async function getTenantBranding(): Promise<TenantBranding> {
  // the answer started with the page, unless the operator is inside a company (that one is asked with its header)
  const early = companyAdministrationId ? undefined : await takeBoot('branding', okJson<TenantBranding>);
  if (early) return early;
  // the same address answers as the operation or as the company the operator is inside (by a header): a copy kept by
  // the browser of one must never be served as the other
  return requestJson<TenantBranding>('/api/tenant/branding', { cache: 'no-store' });
}

export interface TenantAppearanceData {
  primaryColor: string;
  secondaryColor: string;
  logoBase64?: string | null;
  removeLogo?: boolean;
  bannerBase64?: string | null;
  removeBanner?: boolean;
}

/** The pictures of the company's certificate, each an address or null; `logoReference` is the logo the operation set. */
export interface CertificateTemplate {
  coverReference: string | null;
  emblemReference: string | null;
  footerReference: string | null;
  logoReference: string | null;
}

export interface CertificateTemplateData {
  coverBase64?: string | null; removeCover?: boolean;
  emblemBase64?: string | null; removeEmblem?: boolean;
  footerBase64?: string | null; removeFooter?: boolean;
}

/**
 * A file of the company as an address an image or a new tab can open. The operator inside a company reaches it by a
 * header, which neither can send: the file is fetched here and handed over as a local address.
 */
export async function companyFileAddress(path: string): Promise<string> {
  if (!adminCompany()) return path;
  return URL.createObjectURL(await (await request(path)).blob());
}

async function withCertificatePictures(template: CertificateTemplate): Promise<CertificateTemplate> {
  const address = (reference: string | null) => (reference ? companyFileAddress(reference) : Promise.resolve(null));
  const [coverReference, emblemReference, footerReference, logoReference] = await Promise.all([
    address(template.coverReference), address(template.emblemReference), address(template.footerReference), address(template.logoReference),
  ]);
  return { ...template, coverReference, emblemReference, footerReference, logoReference };
}

export async function getCertificateTemplate(): Promise<CertificateTemplate> {
  return withCertificatePictures(await requestJson<CertificateTemplate>('/api/tenant/certificate-template'));
}

export async function saveCertificateTemplate(data: CertificateTemplateData): Promise<CertificateTemplate> {
  return withCertificatePictures(
    await requestJson<CertificateTemplate>('/api/tenant/certificate-template', { method: 'PUT', body: JSON.stringify(data) }));
}

export function saveTenantAppearance(data: TenantAppearanceData): Promise<TenantBranding> {
  return requestJson<TenantBranding>('/api/tenant/branding/appearance', {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}
export async function getSession(platform = false): Promise<IdentitySession | null> {
  if (!platform) {
    // null: nobody signed in; undefined: no early answer, ask now
    const early = await takeBoot<IdentitySession | null>('session', async response => (response.status === 401 ? null : okJson<IdentitySession>(response)));
    if (early !== undefined) return early;
  }
  try {
    return await requestJson<IdentitySession>(
      platform ? '/api/platform/identity/session' : '/api/identity/session',
    );
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      return null;
    }

    throw error;
  }
}

export async function signIn(
  loginIdentifier: string,
  password: string,
  platform = false,
): Promise<void> {
  await request(platform ? '/api/platform/identity/login' : '/api/identity/login', {
    method: 'POST',
    body: JSON.stringify({ loginIdentifier, password }),
  });
  // the token is tied to who is signed in
  cachedAntiforgeryToken = null;
}

export async function signOut(platform = false): Promise<void> {
  try {
    await request(platform ? '/api/platform/identity/logout' : '/api/identity/logout', {
      method: 'POST',
    });
  } finally {
    cachedAntiforgeryToken = null;
  }
}

export function listPlatformCompanies(): Promise<PlatformCompany[]> {
  return requestJson<PlatformCompany[]>('/api/platform/companies');
}

export function getPlatformDashboard(): Promise<PlatformCompanyOverview[]> {
  return requestJson<PlatformCompanyOverview[]>('/api/platform/dashboard');
}

export interface PlatformEmployeeStatusChange { requested: number; changed: number }

/** The operator activates or deactivates participants of one company, one or many at a time. */
export async function changePlatformCompanyEmployeesStatus(companyId: string, userIds: string[], isActive: boolean): Promise<PlatformEmployeeStatusChange> {
  return registryChanged(await requestJson<PlatformEmployeeStatusChange>(`/api/platform/companies/${encodeURIComponent(companyId)}/employees/status`, {
    method: 'PUT', body: JSON.stringify({ userIds, isActive }),
  }));
}

export function getPlatformCompanyEmployees(
  companyId: string,
  options: { offset?: number; limit?: number; search?: string; includeInactive?: boolean; place?: Place } = {},
): Promise<PlatformCompanyEmployeePage> {
  const query = new URLSearchParams({
    offset: String(options.offset ?? 0),
    limit: String(options.limit ?? 50),
  });
  if (options.search?.trim()) query.set('search', options.search.trim());
  if (options.includeInactive) query.set('includeInactive', 'true');
  for (const [name, value] of Object.entries(placeParams(options.place))) query.set(name, value);
  return requestJson<PlatformCompanyEmployeePage>(
    `/api/platform/companies/${encodeURIComponent(companyId)}/employees?${query.toString()}`,
  );
}

/** The assuntos (a classification, like a genre) each library video is in. */
export interface VideoSubjects { videoId: string; subjectIds: string[] }
/** The fixed list of assuntos (a classification of the videos, only a filter). */
export interface VideoSubject { id: string; name: string }
export function listSubjects(): Promise<VideoSubject[]> {
  return requestJson<VideoSubject[]>('/api/platform/catalog/subjects');
}
export function createSubject(name: string): Promise<VideoSubject> {
  return requestJson<VideoSubject>('/api/platform/catalog/subjects', { method: 'POST', body: JSON.stringify({ name }) });
}
export function deleteSubject(subjectId: string): Promise<void> {
  return request(`/api/platform/catalog/subjects/${subjectId}`, { method: 'DELETE' }).then(() => undefined);
}
export function listVideoSubjects(): Promise<VideoSubjects[]> {
  return requestJson<VideoSubjects[]>('/api/platform/catalog/video-subjects');
}
export function setVideoSubjects(videoId: string, subjectIds: string[]): Promise<VideoSubjects> {
  return requestJson<VideoSubjects>(`/api/platform/catalog/videos/${videoId}/subjects`, { method: 'PUT', body: JSON.stringify({ subjectIds }) });
}

/** Many videos at once: `add` is put on every one, `remove` taken from every one, the rest stays. */
export interface BulkVideoChange { videoIds: string[]; add: string[]; remove: string[] }
/** The assuntos each game is filed under: the same list the videos use. */
export interface GameSubjects { moduleId: string; subjectIds: string[] }
export function listGameSubjects(): Promise<GameSubjects[]> {
  return requestJson<GameSubjects[]>('/api/platform/catalog/game-subjects');
}
export function setGameSubjects(moduleId: string, subjectIds: string[]): Promise<GameSubjects> {
  return requestJson<GameSubjects>(`/api/platform/catalog/modules/${moduleId}/subjects`, { method: 'PUT', body: JSON.stringify({ subjectIds }) });
}
/** A game's picture sent from the computer (PNG, JPEG or WebP, up to 2 MB); answers the address to keep in the game. */
export async function uploadGameImage(image: File): Promise<string> {
  const form = new FormData();
  form.append('image', image);
  return (await requestJson<{ imageUrl: string }>(`${editorBase}/game-images`, { method: 'POST', body: form })).imageUrl;
}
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

export function listPlatformCourses(): Promise<PlatformCourse[]> {
  return requestJson<PlatformCourse[]>('/api/platform/catalog/courses');
}

export function createPlatformCourse(data: PlatformCourseData): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>('/api/platform/catalog/courses', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function updatePlatformCourse(
  courseId: string,
  data: PlatformCourseUpdate,
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}

export function duplicatePlatformCourse(courseId: string): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`/api/platform/catalog/courses/${courseId}/duplicate`, {
    method: 'POST',
  });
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

export function setPlatformCourseStructure(
  courseId: string,
  lessons: CourseLessonDraft[],
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/structure`, {
    method: "PUT",
    body: JSON.stringify({ lessons }),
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

export async function setPlatformCourseCover(courseId: string, file: File): Promise<PlatformCourse> {
  const formData = new FormData();
  formData.append('cover', await fitPicture(file));
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/cover`, {
    method: 'PUT',
    body: formData,
  });
}

export function removePlatformCourseCover(courseId: string): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/cover`, {
    method: 'DELETE',
  });
}

export function listGameModules(): Promise<GameModule[]> {
  return requestJson<GameModule[]>(`${editorBase}/modules`);
}

export function createGameModule(data: GameModuleData): Promise<GameModule> {
  return requestJson<GameModule>(`${editorBase}/modules`, {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function updateGameModule(moduleId: string, data: GameModuleData): Promise<GameModule> {
  return requestJson<GameModule>(`${editorBase}/modules/${moduleId}`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}

/** The operation marks many games of the library at once as counting for the ranking, or not; says how many changed. */
export function setGamesRanking(ids: string[], counts: boolean): Promise<{ changed: number }> {
  return requestJson<{ changed: number }>(`${platformCatalog}/modules/ranking`, { method: 'PUT', body: JSON.stringify({ ids, counts }) });
}

export async function deleteGameModule(moduleId: string): Promise<void> {
  await request(`${editorBase}/modules/${moduleId}`, { method: 'DELETE' });
}

/** A copy of a game the company can use (the operation's, or its own), made the company's own so it can change it. */
export function duplicateCompanyGame(moduleId: string): Promise<GameModule> {
  return requestJson<GameModule>(`${trainingEditor}/modules/${moduleId}/duplicate`, { method: 'POST' });
}

export function setPlatformCourseModules(
  courseId: string,
  items: CourseModulePlacement[],
): Promise<PlatformCourse> {
  return requestJson<PlatformCourse>(`${editorBase}/courses/${courseId}/modules`, {
    method: 'PUT',
    body: JSON.stringify({ items }),
  });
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

export function changeCompanyPlan(companyId: string, plan: CompanyPlan): Promise<{ plan: CompanyPlan }> {
  return requestJson<{ plan: CompanyPlan }>(`/api/platform/companies/${companyId}/plan`, { method: 'PUT', body: JSON.stringify({ plan }) });
}

/** The operator sets how many participants the company may have; null takes the limit away. */
export function changePeopleLimit(companyId: string, maxPeople: number | null): Promise<{ maxPeople: number | null }> {
  return requestJson<{ maxPeople: number | null }>(`/api/platform/companies/${companyId}/people-limit`, { method: 'PUT', body: JSON.stringify({ maxPeople }) });
}

/** The operator turns the 3D character of a company's people off or back on; off, each avatar is its picture. */
export function changeCompanyAvatar3d(companyId: string, enabled: boolean): Promise<{ avatar3d: boolean }> {
  return requestJson<{ avatar3d: boolean }>(`/api/platform/companies/${companyId}/avatar-3d`, { method: 'PUT', body: JSON.stringify({ enabled }) });
}

/** The operator turns a company off (its address stops answering) or back on. */
export function changeCompanyStatus(companyId: string, isActive: boolean): Promise<{ isActive: boolean }> {
  return requestJson<{ isActive: boolean }>(`/api/platform/companies/${companyId}/status`, { method: 'PUT', body: JSON.stringify({ isActive }) });
}

/** What the company can do, and the plan that grants it. */
export interface CompanyCapabilities {
  customizeGrid: boolean; customBranding: boolean; customCertificate: boolean; quizzes: boolean; internalVideos: boolean;
  chat?: boolean; comments?: boolean; plan?: CompanyPlan | null;
}
/** Which assuntos each plan cannot use (everything not listed is available). */
export interface PlanSubjects {
  /** companyId is set on an assunto with one company's internal videos: only that company sees it, and only on Diamante. */
  courses: { id: string; title: string; description: string | null; videoCount: number; categoryId?: string | null; companyId?: string | null }[];
  excluded: Record<string, string[]>;
}
export function getPlanSubjects(): Promise<PlanSubjects> {
  return requestJson<PlanSubjects>('/api/platform/catalog/plan-subjects');
}
export async function setPlanSubjects(plan: CompanyPlan, excludedCourseIds: string[]): Promise<void> {
  await request(`/api/platform/catalog/plan-subjects/${plan}`, { method: 'PUT', body: JSON.stringify({ excludedCourseIds }) });
}
/** Makes an assunto the internal videos of one company (Diamante), or gives it back to every company (null). */
export async function setSubjectCompany(courseId: string, companyId: string | null): Promise<void> {
  await request(`/api/platform/catalog/plan-subjects/courses/${courseId}/company`, { method: 'PUT', body: JSON.stringify({ companyId }) });
}

export function getCompanyCapabilities(): Promise<CompanyCapabilities> {
  return requestJson<CompanyCapabilities>('/api/admin/capabilities');
}

export function createPlatformCompany(data: PlatformCompanyData): Promise<PlatformCompany> {
  return requestJson<PlatformCompany>('/api/platform/companies', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function createPlatformUser(data: PlatformUserProvisionData): Promise<PlatformUserSummary> {
  return requestJson<PlatformUserSummary>('/api/platform/users', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

/** What is asked for in place of a unit: the people who are of none. */
export const NO_UNIT = 'none';
/** Which people of the company: the ones of a unit (its id), the ones of none (`NO_UNIT`), or everyone (null). */
export type Place = string | null;
/** The place as the server's routes take it: `unitId`, or `unplaced`. */
const placeParams = (place: Place | undefined): { unitId?: string; unplaced?: string } =>
  (place === NO_UNIT ? { unplaced: 'true' } : place ? { unitId: place } : {});
/** The server sends only the people of the place (what was chosen at the top of the company's pages). */
const placeQuery = (place: Place | undefined, first: boolean) => {
  const text = new URLSearchParams(placeParams(place)).toString();
  return text ? `${first ? '?' : '&'}${text}` : '';
};

export function listParticipants(offset = 0, limit = 100, place?: Place): Promise<ParticipantAccountPage> {
  return requestJson<ParticipantAccountPage>(
    `/api/admin/users/participants?offset=${offset}&limit=${limit}${placeQuery(place, false)}`,
  );
}

export async function listAllParticipants(place?: Place): Promise<ParticipantAccount[]> {
  const participants: ParticipantAccount[] = [];
  let offset = 0;
  let totalCount = 1;

  // 1000 a page: a company of 5000 is 5 calls, not 50 in a row
  while (offset < totalCount) {
    const page = await (place ? listParticipants(offset, 1000, place) : listParticipants(offset, 1000));
    participants.push(...page.items);
    totalCount = page.totalCount;
    if (page.items.length === 0) break;
    offset += page.items.length;
  }

  return participants;
}

/** Someone of the company's administration, or who coordinates a unit of it. */
export interface TeamMember { id: string; name: string; login: string; isActive: boolean; unitId: string | null; unitName: string | null; picture: string | null }
/** A unit, how many people with access it has, and who coordinates it. */
export interface TeamUnit { id: string; name: string; isActive: boolean; people: number; coordinators: TeamMember[] }
/** One level that was given or taken: when, by whom, whose, and of which unit. */
export interface TeamEvent { at: string; what: 'admin.given' | 'admin.removed' | 'unit.given' | 'unit.removed'; by: string; whose: string; unit: string | null }
/** Who takes care of the company and of each unit of it; `appoints`: whoever asks chooses the administrators (the operation). */
export interface CompanyTeam { administrators: TeamMember[]; units: TeamUnit[]; history: TeamEvent[]; appoints: boolean }
export function getCompanyTeam(): Promise<CompanyTeam> {
  return requestJson<CompanyTeam>('/api/admin/team');
}
/** The units someone coordinates, in place of the ones they had; none takes the coordination from them. */
export async function setCoordination(userId: string, unitIds: string[]): Promise<{ userId: string; units: CoordinatedUnit[] }> {
  return registryChanged(await requestJson<{ userId: string; units: CoordinatedUnit[] }>(`/api/admin/users/${userId}/coordination`, { method: 'PUT', body: JSON.stringify({ unitIds }) }));
}
/** Units given to many at once, on top of what each already coordinates; with `own`, each one the unit they are of. Who cannot is left out, with the reason. */
export async function delegateCoordination(data: { userIds: string[]; unitIds?: string[]; own?: boolean }): Promise<{ delegated: number; kept: { id: string; name: string; reason: string }[] }> {
  return registryChanged(await requestJson<{ delegated: number; kept: { id: string; name: string; reason: string }[] }>('/api/admin/users/coordination', { method: 'POST', body: JSON.stringify(data) }));
}

export function createParticipant(data: CreateParticipantData): Promise<ParticipantAccount> {
  return requestJson<ParticipantAccount>('/api/admin/users', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function listTenantLearningTracks(): Promise<LearningTrackSummary[]> {
  return requestJson<LearningTrackSummary[]>('/api/admin/learning/tracks');
}

export interface LearningParticipantReport {
  participantId: string;
  loginIdentifier: string;
  displayName: string;
  tracks: LearningExperience[];
}

export function getLearningParticipantReport(participantId: string): Promise<LearningParticipantReport> {
  return requestJson<LearningParticipantReport>(`/api/admin/learning/participants/${participantId}/report`);
}

/** The administrator corrects the name of a collaborator of the company. */
export function renameUser(userId: string, displayName: string): Promise<ParticipantAccount> {
  return requestJson<ParticipantAccount>(`/api/admin/users/${userId}/display-name`, {
    method: 'PUT',
    body: JSON.stringify({ displayName }),
  });
}

/** The administrator changes the registration (login) a collaborator signs in with. */
export function changeEmployeeLogin(userId: string, loginIdentifier: string): Promise<{ loginIdentifier: string }> {
  return requestJson<{ loginIdentifier: string }>(`/api/admin/users/${userId}/login`, { method: 'PUT', body: JSON.stringify({ loginIdentifier }) });
}

/** The administrator sets a new password for a collaborator; `companyId`: the company the operator is looking at. */
export async function resetEmployeePassword(userId: string, newPassword: string, companyId?: string): Promise<void> {
  await request(`/api/admin/users/${userId}/password`, { method: 'PUT', body: JSON.stringify({ newPassword }), headers: forCompany(companyId) });
}

export async function changeUserStatus(userId: string, isActive: boolean): Promise<ParticipantAccount> {
  return registryChanged(await requestJson<ParticipantAccount>(`/api/admin/users/${userId}/status`, {
    method: 'PUT',
    body: JSON.stringify({ isActive }),
  }));
}

/** The collaborator starts administrating the company, with the same account. On the operation's pages, of the company in the address. */
export async function promoteToAdministrator(userId: string): Promise<void> {
  await request(`/api/admin/users/${userId}/administrator`, { method: 'PUT', body: '{}' });
}

export async function removeAdministrator(userId: string): Promise<void> {
  await request(`/api/admin/users/${userId}/administrator`, { method: 'DELETE' });
}

/** Who was deleted for good, and who could not be, with the reason. */
export interface DeletedUsers { deleted: number; kept: { id: string; name: string; reason: string }[] }

export async function deleteUsers(userIds: string[]): Promise<DeletedUsers> {
  return registryChanged(await requestJson<DeletedUsers>('/api/admin/users/delete', { method: 'POST', body: JSON.stringify({ userIds }) }));
}

export function listLearningParticipation(place?: Place): Promise<LearningParticipantProgress[]> {
  return requestJson<LearningParticipantProgress[]>(`/api/admin/learning/participation${placeQuery(place, true)}`);
}

export function getLearningTrackDraft(trackId: string): Promise<LearningTrackDraft> {
  return requestJson<LearningTrackDraft>(`/api/admin/learning/tracks/${trackId}/draft`);
}

export function createLearningTrack(
  sipatEventId: string,
  data: LearningTrackData,
): Promise<{ id: string }> {
  return requestJson<{ id: string }>(`/api/admin/sipats/${sipatEventId}/tracks`, {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function addLearningLesson(
  trackId: string,
  data: LearningLessonData,
): Promise<LearningLessonCreated> {
  return requestJson<LearningLessonCreated>(`/api/admin/learning/tracks/${trackId}/lessons`, {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function publishLearningTrack(trackId: string): Promise<void> {
  return requestJson<void>(`/api/admin/learning/tracks/${trackId}/publish`, {
    method: 'POST',
    body: JSON.stringify({}),
  });
}

export function assignLearningTrack(
  trackId: string,
  participantId: string,
): Promise<void> {
  return requestJson<void>(`/api/admin/learning/tracks/${trackId}/assignments`, {
    method: 'POST',
    body: JSON.stringify({ participantId }),
  });
}

export function listSipatEvents(offset = 0, limit = 20): Promise<SipatEventPage> {
  return requestJson<SipatEventPage>(
    `/api/admin/sipats?offset=${offset}&limit=${limit}`,
  );
}

export async function createSipatEvent(data: SipatEventData): Promise<SipatEvent> {
  return requestJson<SipatEvent>('/api/admin/sipats', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export async function updateSipatEvent(
  id: string,
  data: SipatEventData,
): Promise<SipatEvent> {
  return requestJson<SipatEvent>(`/api/admin/sipats/${id}`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}

export async function publishSipatEvent(id: string): Promise<SipatEvent> {
  return requestJson<SipatEvent>(`/api/admin/sipats/${id}/publish`, {
    method: 'POST',
    body: JSON.stringify({}),
  });
}

export async function reactivateSipatEvent(id: string): Promise<SipatEvent> {
  return requestJson<SipatEvent>(`/api/admin/sipats/${id}/reactivate`, {
    method: 'POST',
    body: JSON.stringify({}),
  });
}

export async function cancelSipatEvent(id: string): Promise<SipatEvent> {
  return requestJson<SipatEvent>(`/api/admin/sipats/${id}/cancel`, {
    method: 'POST',
    body: JSON.stringify({}),
  });
}

export function listAssignedLearningTracks(): Promise<LearningTrackCard[]> {
  return requestJson<LearningTrackCard[]>('/api/learning/tracks');
}

/** The participant's home in one answer: every day assigned, and each with its videos and the progress in them. */
export interface LearningHome { tracks: LearningTrackCard[]; experiences: LearningExperience[] }
export async function getLearningHome(): Promise<LearningHome> {
  const home = (await takeBoot('home', okJson<LearningHome>)) ?? await requestJson<LearningHome>('/api/learning/home');
  // anything that is not the home (an older server, a proxy's page) is refused, and the caller asks the older way
  if (!Array.isArray(home?.tracks) || !Array.isArray(home?.experiences)) throw new Error('A resposta do treinamento veio incompleta.');
  return home;
}

export function getAssignedLearningTrack(trackId: string): Promise<LearningExperience> {
  return requestJson<LearningExperience>(`/api/learning/tracks/${trackId}`);
}

export function startLearningPlayback(
  trackId: string,
  lessonId: string,
): Promise<LearningPlaybackSession> {
  return requestJson<LearningPlaybackSession>(
    `/api/learning/tracks/${trackId}/lessons/${lessonId}/playback`,
    { method: 'POST', body: JSON.stringify({}) },
  );
}

export async function primeAntiforgeryToken(): Promise<void> {
  try {
    await currentAntiforgeryToken();
  } catch {
    // The measurement must never disturb the video.
  }
}

/** The player's quality summary plus the lesson and the API playback session it belongs to. */
export interface PlaybackQualitySummary extends PlayerQualitySummary { lessonId: string; playbackSessionId: string }

export async function sendPlaybackQuality(
  trackId: string,
  summary: PlaybackQualitySummary,
): Promise<void> {
  const token = await currentAntiforgeryToken();
  const response = await fetch(`/api/learning/tracks/${trackId}/playback-quality`, {
    method: 'POST',
    keepalive: true,
    credentials: 'include',
    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
    body: JSON.stringify(summary),
  });
  // A rejected send may mean a stale token: the next send fetches a fresh one. No retry here.
  if (!response.ok) cachedAntiforgeryToken = null;
}

/**
 * The video's saves go with `keepalive`: the browser still delivers them after the page closes (the tab shut, the
 * phone's back button), which is when the player sends what was watched and not saved yet.
 */
export function saveLearningPosition(
  trackId: string,
  lessonId: string,
  positionMilliseconds: number,
): Promise<LearningProgress> {
  return requestJson<LearningProgress>(
    `/api/learning/tracks/${trackId}/lessons/${lessonId}/position`,
    {
      method: 'PUT',
      body: JSON.stringify({ positionMilliseconds }),
      keepalive: true,
    },
  );
}

export function recordLearningPlaybackRange(
  trackId: string,
  lessonId: string,
  sessionId: string,
  startMilliseconds: number,
  endMilliseconds: number,
  positionMilliseconds: number,
): Promise<LearningProgress> {
  return requestJson<LearningProgress>(
    `/api/learning/tracks/${trackId}/lessons/${lessonId}/ranges`,
    {
      method: 'POST',
      body: JSON.stringify({
        sessionId,
        startMilliseconds,
        endMilliseconds,
        positionMilliseconds,
      }),
      keepalive: true,
    },
  );
}

export interface CourseCategory { id: string; name: string; courseCount: number }

export function listCourseCategories(): Promise<CourseCategory[]> {
  return requestJson<CourseCategory[]>('/api/platform/catalog/categories');
}

export function createCourseCategory(name: string): Promise<CourseCategory> {
  return requestJson<CourseCategory>('/api/platform/catalog/categories', { method: 'POST', body: JSON.stringify({ name }) });
}

export async function renameCourseCategory(id: string, name: string): Promise<void> {
  await request(`/api/platform/catalog/categories/${id}`, { method: 'PUT', body: JSON.stringify({ name }) });
}

export async function deleteCourseCategory(id: string): Promise<void> {
  await request(`/api/platform/catalog/categories/${id}`, { method: 'DELETE' });
}

export async function setCourseReadySipat(courseId: string, ready: boolean): Promise<void> {
  await request(`/api/platform/catalog/courses/${courseId}/ready-sipat`, { method: 'PUT', body: JSON.stringify({ ready }) });
}

export async function setCourseCategory(courseId: string, categoryId: string | null): Promise<void> {
  await request(`/api/platform/catalog/courses/${courseId}/category`, { method: 'PUT', body: JSON.stringify({ categoryId }) });
}

export type QualityLevel = 'Good' | 'Attention' | 'Poor';
export interface QualityIndicator { value: number | null; level: QualityLevel | null }
export interface QualityIndicators {
  sessions: number; startedSessions: number; neverStartedPercent: QualityIndicator;
  stalledSessionsPercent: QualityIndicator; averageStartupMilliseconds: QualityIndicator; stalledTimePercent: QualityIndicator;
}
export interface QualityBreakdownItem { key: string | null; indicators: QualityIndicators }
export interface CompanyPlaybackQuality {
  companyId: string; companyName: string; companyKey: string;
  sipats: { id: string; title: string; startsAt: string }[]; sipatId: string | null; day: number | null; days: number[];
  indicators: QualityIndicators; byHour: { hour: number; sessions: number; stalledSessions: number }[];
  byConnection: QualityBreakdownItem[]; byDevice: QualityBreakdownItem[]; byQuality: QualityBreakdownItem[]; byDay: QualityBreakdownItem[];
  /** Which way the videos came: 'storage' (straight from it), 'server' (through ours) or null (before this was measured). */
  byDelivery?: QualityBreakdownItem[];
  videos: { videoId: string | null; title: string; indicators: QualityIndicators }[];
  people: { participantId: string; displayName: string; loginIdentifier: string; sessions: number; neverStarted: number; stalledTimePercent: number }[];
}
export interface QualityFilter { sipatId?: string | null; day?: number | null }

function qualityQuery(filter: QualityFilter = {}): string {
  const query = new URLSearchParams();
  if (filter.sipatId) query.set('sipatId', filter.sipatId);
  if (filter.day !== null && filter.day !== undefined) query.set('day', String(filter.day));
  const text = query.toString();
  return text ? `?${text}` : '';
}

export function getCompanyPlaybackQuality(companyId: string, filter: QualityFilter = {}): Promise<CompanyPlaybackQuality> {
  return requestJson<CompanyPlaybackQuality>(`/api/platform/companies/${encodeURIComponent(companyId)}/playback-quality${qualityQuery(filter)}`);
}

export function playbackQualitySummaryUrl(companyId: string, filter: QualityFilter = {}): string {
  return `/api/platform/companies/${encodeURIComponent(companyId)}/playback-quality/summary.pdf${qualityQuery(filter)}`;
}

export interface PlaybackQualityComparison {
  from: string; to: string;
  companies: { companyId: string; name: string; indicators: QualityIndicators }[];
}

export function getPlaybackQualityComparison(period: { from?: string; to?: string } = {}): Promise<PlaybackQualityComparison> {
  const query = new URLSearchParams();
  if (period.from) query.set('from', period.from);
  if (period.to) query.set('to', period.to);
  const text = query.toString();
  return requestJson<PlaybackQualityComparison>(`/api/platform/playback-quality${text ? `?${text}` : ''}`);
}

/** `peopleCount`: the collaborators with access that are in it. */
export interface RegistryItem { id: string; name: string; isActive: boolean; peopleCount: number }
export interface ProfileRules {
  requireRegistration: boolean; requireEmail: boolean; requirePhone: boolean; requireUnit: boolean; requireSector: boolean;
}
/** A sector that exists inside a unit (the HR of Minas), and how many people of that unit are in it. */
export interface UnitSector { unitId: string; sectorId: string; peopleCount: number }
export interface CompanyRegistry {
  units: RegistryItem[]; sectors: RegistryItem[]; rules: ProfileRules; unitSectors?: UnitSector[]; maxPeople?: number | null;
  /** The collaborators with access, and how many of them are of no unit (none, while the company has no unit in use). */
  people?: number; unplaced?: number;
  /** Who coordinates each unit; only for who reaches the whole company. */
  coordinators?: { unitId: string; userId: string; name: string }[] | null;
}
export type RegistryKind = 'units' | 'sectors';

/**
 * The header that runs one company-administration call for the company the platform operator is looking at, without
 * switching the whole portal into that company (the server accepts it only from the operator, on the platform host).
 */
const forCompany = (companyId?: string): HeadersInit | undefined =>
  companyId ? { 'X-Sipat-Company': companyId } : undefined;

export function getCompanyRegistry(companyId?: string): Promise<CompanyRegistry> {
  return requestJson<CompanyRegistry>('/api/admin/registry', { headers: forCompany(companyId) });
}

/** Tells the switcher at the top that the units, or who is in them, changed (see trainings/unitScope). */
const registryChanged = <T,>(value: T): T => { try { window.dispatchEvent(new Event('sipat:registry-changed')); } catch { /* no window: nothing to tell */ } return value; };

export async function addRegistryItems(kind: RegistryKind, names: string[]): Promise<CompanyRegistry> {
  return registryChanged(await requestJson<CompanyRegistry>(`/api/admin/registry/${kind}`, { method: 'POST', body: JSON.stringify({ names }) }));
}

export async function updateRegistryItem(kind: RegistryKind, id: string, change: { name?: string; isActive?: boolean }): Promise<RegistryItem> {
  return registryChanged(await requestJson<RegistryItem>(`/api/admin/registry/${kind}/${id}`, { method: 'PUT', body: JSON.stringify(change) }));
}

/** Makes sectors inside a unit; a name the company already has is that same sector, brought into the unit. */
export async function addUnitSectors(unitId: string, names: string[]): Promise<CompanyRegistry> {
  return registryChanged(await requestJson<CompanyRegistry>(`/api/admin/registry/units/${unitId}/sectors`, { method: 'POST', body: JSON.stringify({ names }) }));
}
/** Takes a sector out of a unit (refused while someone of the unit is in it); it stays in the company's list. */
export async function removeUnitSector(unitId: string, sectorId: string): Promise<CompanyRegistry> {
  return registryChanged(await requestJson<CompanyRegistry>(`/api/admin/registry/units/${unitId}/sectors/${sectorId}`, { method: 'DELETE' }));
}

/** Takes a unit or sector off the list: deleted when nobody uses it, only put away (`deleted: false`) when in use. */
export async function removeRegistryItem(kind: RegistryKind, id: string): Promise<{ deleted: boolean }> {
  return registryChanged(await requestJson<{ deleted: boolean }>(`/api/admin/registry/${kind}/${id}`, { method: 'DELETE' }));
}

/**
 * One group a training is for: a unit (`sectorId` null: all of it), a sector of a unit, or (`unitId` null) a sector in
 * every unit. A training with no group is for the whole company.
 */
export interface AudienceTarget { unitId: string | null; sectorId: string | null }
export interface TrainingAudience { targets: AudienceTarget[] }
const tidyAudience = (audience: Partial<TrainingAudience> | null | undefined): TrainingAudience => ({
  targets: (audience?.targets ?? []).map(target => ({ unitId: target.unitId ?? null, sectorId: target.sectorId ?? null })),
});
export async function getTrainingAudience(sipatId: string): Promise<TrainingAudience> {
  return tidyAudience(await requestJson<TrainingAudience>(`/api/admin/sipats/${sipatId}/audience`));
}
export async function saveTrainingAudience(sipatId: string, audience: TrainingAudience): Promise<TrainingAudience> {
  return tidyAudience(await requestJson<TrainingAudience>(`/api/admin/sipats/${sipatId}/audience`, { method: 'PUT', body: JSON.stringify(audience) }));
}
/** How many active participants an audience reaches, and how many it leaves out only for having no unit or sector. */
export function countAudience(audience: TrainingAudience): Promise<{ receiving: number; leftOutUnplaced: number }> {
  return requestJson<{ receiving: number; leftOutUnplaced: number }>('/api/admin/registry/audience-count', { method: 'POST', body: JSON.stringify(audience) });
}

export function saveProfileRules(rules: ProfileRules): Promise<ProfileRules> {
  return requestJson<ProfileRules>('/api/admin/registry/rules', { method: 'PUT', body: JSON.stringify(rules) });
}

export interface ParticipantProfile {
  id: string; registrationNumber: string | null; email: string | null; phone: string | null; unitId: string | null; sectorId: string | null;
  /** After the unit of someone who coordinates others was changed: the coordination did not change by itself. */
  moved?: MovedCoordinator | null;
}
export type ProfileChange = Omit<ParticipantProfile, 'id' | 'moved'>;
/** Someone who changed unit and coordinates some that is not the one they are of now. */
export interface MovedCoordinator { id: string; name: string; unitId: string | null; unitName: string | null; coordinates: CoordinatedUnit[] }

export function listParticipantProfiles(place?: Place): Promise<ParticipantProfile[]> {
  return requestJson<ParticipantProfile[]>(`/api/admin/users/participants/profiles${placeQuery(place, true)}`);
}

export async function saveParticipantProfile(userId: string, data: ProfileChange): Promise<ParticipantProfile> {
  return registryChanged(await requestJson<ParticipantProfile>(`/api/admin/users/${userId}/profile`, { method: 'PUT', body: JSON.stringify(data) }));
}

/** Moves many collaborators to one unit or sector at once; a null `valueId` takes them out of it. */
/** What moving people did: how many moved, the days of trainings they received and lost, and the trainings received. */
export interface PlacementResult { changed: number; added: number; removed: number; receivedTrainings: string[]; coordinators?: MovedCoordinator[] | null }
export async function changePlacement(userIds: string[], field: 'unit' | 'sector', valueId: string | null): Promise<PlacementResult> {
  return registryChanged(await requestJson<PlacementResult>('/api/admin/users/placement', { method: 'PUT', body: JSON.stringify({ userIds, field, valueId }) }));
}

export interface ImportRow {
  row: number; name?: string | null; login?: string | null; registrationNumber?: string | null; email?: string | null;
  phone?: string | null; unit?: string | null; sector?: string | null; password?: string | null;
}
export interface ImportResult {
  created: number; updated: number; unchanged: number;
  rejected: { row: number; login: string | null; message: string }[];
  credentials: { row: number; name: string; login: string }[];
  /** Units and sectors the sheet brings that the company did not have: the import adds them. */
  newUnits?: string[] | null; newSectors?: string[] | null;
  /** How many of the accepted people are left without a unit, in a company that has units. */
  unplaced?: number;
  /** Of the people who already existed, how many get the password of the sheet (it was not theirs). */
  passwordsChanged?: number;
}

/**
 * Reads the HR sheet on the server; with `dryRun` nothing is written. With `createOnly` (the form of one person) a line that
 * names someone who already exists is refused instead of updating them. `defaultUnitId`: where whoever is left without a unit goes.
 */
export async function importParticipants(dryRun: boolean, rows: ImportRow[], options?: { createOnly?: boolean; companyId?: string; defaultUnitId?: string | null }): Promise<ImportResult> {
  const result = await requestJson<ImportResult>('/api/admin/users/import', {
    method: 'POST',
    body: JSON.stringify({ dryRun, rows, createOnly: options?.createOnly ?? false, ...(options?.defaultUnitId ? { defaultUnitId: options.defaultUnitId } : {}) }),
    headers: forCompany(options?.companyId),
  });
  return dryRun ? result : registryChanged(result);
}

// ---------- Autocadastro: o link da empresa e a tela de login ----------

/** What a link asks of who signs up. */
export type SignupFieldRule = 'none' | 'optional' | 'required';
export interface SignupPlace { id: string; name: string }
export interface SignupUnit extends SignupPlace { sectors: SignupPlace[] }
/** The page of a link. A unit the link fixes comes alone in `units`, with its sectors unless the sector is fixed too. */
export interface SignupOpening {
  company: string; unit: SignupPlace | null; sector: SignupPlace | null; units: SignupUnit[];
  registration: SignupFieldRule; email: SignupFieldRule; phone: SignupFieldRule; picture: SignupFieldRule; rosterOnly: boolean;
}
export interface SignupForm {
  /** Drawn by the device: the same form sent twice is one person, and it is what the waiting screen asks with. */
  receipt: string;
  /** The key of the link; null is the login page's own way in. */
  key: string | null; name: string; registration: string | null; email: string | null; phone: string | null;
  unitId: string | null; sectorId: string | null; password: string; pictureBase64: string | null;
}
export type SignupStanding = 'pending' | 'approved' | 'refused';
export interface SignupReceipt { status: SignupStanding; login: string | null; name: string | null; unit: string | null; sector: string | null }

/** How one signs up in the company of this address, if at all: without a key, by the login page (`door`), or by a link (`links`). */
export interface SignupWays { available: boolean; door: boolean; links: boolean }
export function getSignupWays(): Promise<SignupWays> {
  return requestJson<SignupWays>('/api/signup/available');
}
/** The form of a link, by its key (it goes in the body: an address is written down in logs), or the login page's own, without one. */
export function openSignup(key: string | null): Promise<SignupOpening> {
  return requestJson<SignupOpening>('/api/signup/open', { method: 'POST', body: JSON.stringify(key === null ? { door: true } : { key }) });
}
export function sendSignup(form: SignupForm): Promise<SignupReceipt> {
  return requestJson<SignupReceipt>('/api/signup/register', { method: 'POST', body: JSON.stringify({ ...form, door: form.key === null }) });
}
export function getSignupStatus(receipt: string): Promise<SignupReceipt> {
  return requestJson<SignupReceipt>('/api/signup/status', { method: 'POST', body: JSON.stringify({ receipt }) });
}

export interface SignupLink {
  id: string; name: string;
  /** Null when it can no longer be shown: the link works, and changing its key shows a new one. */
  key: string | null;
  state: 'open' | 'closed' | 'expired' | 'full';
  unitId: string | null; sectorId: string | null; rosterOnly: boolean; maxPeople: number; usedCount: number; waiting: number;
  expiresAt: string; isOpen: boolean;
  registration: SignupFieldRule; email: SignupFieldRule; phone: SignupFieldRule; picture: SignupFieldRule; createdAt: string;
  /** How many gave a name and a registration that are not together on the HR list, since someone of the company last looked. */
  misses: number;
  /** Too many of them: the list lets nobody in by itself by this link, until someone looks. */
  guarded: boolean;
  /** Who is on the HR list is in at once, without anyone looking. Off unless the company turns it on. */
  instant: boolean;
  /** Whoever has the link is in at once, with the name, login and password they give. */
  direct: boolean;
}
export type SignupLinkChange = Pick<SignupLink, 'name' | 'unitId' | 'sectorId' | 'rosterOnly' | 'instant' | 'direct' | 'maxPeople' | 'expiresAt' | 'isOpen' | 'registration' | 'email' | 'phone' | 'picture'>;
/**
 * The door of the login page: who opens the company's address and has no access asks to come in from there, without a key,
 * and waits for a person. Every company has one, open until it says otherwise.
 */
export interface SignupDoor {
  /** Null while nobody used or changed it. */
  id: string | null;
  isOpen: boolean; rosterOnly: boolean;
  /** Who signs up by the login page is in at once. */
  direct: boolean;
  /** The form asks the unit and the sector, so whoever opens it sees their names. */
  askPlace: boolean;
  registration: SignupFieldRule; email: SignupFieldRule; phone: SignupFieldRule; picture: SignupFieldRule;
  waiting: number; usedCount: number;
  /** As many as may wait by it at the same time are waiting: nobody else asks until someone decides. */
  full: boolean;
}
export type SignupDoorChange = Pick<SignupDoor, 'isOpen' | 'rosterOnly' | 'askPlace' | 'registration' | 'email' | 'phone' | 'picture' | 'direct'>;
/** The HR list, the numbers of the company and the door of the login page are the administration's: a coordinator has none of them (`door` null). */
export interface SignupDesk {
  companyKey: string; primaryColor: string; links: SignupLink[]; waiting: number; rosterTotal: number; rosterClaimed: number; people: number; maxPeople: number | null; door: SignupDoor | null;
}
/** What does not match what the company knows about who is waiting. */
export type SignupAlert = 'off_list' | 'other_name' | 'claimed' | 'taken' | 'same_name';
export interface SignupWaiting {
  id: string; name: string; registration: string | null; email: string | null; phone: string | null; unitId: string | null; unit: string | null;
  sectorId: string | null; sector: string | null; login: string; link: string; createdAt: string; picture: string | null; alerts: SignupAlert[];
  /** The name the HR list has for that registration, when it is another. */
  listName: string | null;
  /** Asked at the login page, without a key. */
  atLogin: boolean;
}
/** `clean`: who is on the HR list as they said. Without a list (`listed`) nobody is, and each one is looked at. */
export interface SignupQueue { items: SignupWaiting[]; total: number; clean: number; listed: boolean }
export interface SignupOutcome { done: number; left: { id: string; name: string; reason: string }[] }
export interface SignupRosterRow { row: number; name: string; registration: string; unit?: string; sector?: string }
export interface SignupRosterResult { added: number; updated: number; unchanged: number; alreadyIn: number; refused: { row: number; message: string }[] }
export interface SignupRosterLine { id: string; name: string; registration: string; unit: string | null; sector: string | null; claimedAt: string | null }
export interface SignupRosterPage { items: SignupRosterLine[]; total: number; claimed: number }

const signupDesk = '/api/admin/signup';
const signupQuery = (values: Record<string, string | number | boolean | null | undefined>): string => {
  const query = new URLSearchParams();
  Object.entries(values).forEach(([name, value]) => { if (value !== null && value !== undefined && value !== '' && value !== false) query.set(name, String(value)); });
  const text = query.toString();
  return text ? `?${text}` : '';
};
export function getSignupDesk(): Promise<SignupDesk> {
  return requestJson<SignupDesk>(signupDesk);
}
/** How many wait and when the last one came: a light question, asked every few seconds. */
export function getSignupWaiting(): Promise<{ waiting: number; latest: string | null }> {
  return requestJson<{ waiting: number; latest: string | null }>(`${signupDesk}/waiting`);
}
export function createSignupLink(link: SignupLinkChange): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links`, { method: 'POST', body: JSON.stringify(link) });
}
export function changeSignupLink(id: string, link: SignupLinkChange): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links/${id}`, { method: 'PUT', body: JSON.stringify(link) });
}
/** A new key for the link, the one the company wrote or, without one, drawn: the old one stops opening it at once. */
export function changeSignupKey(id: string, key?: string): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links/${id}/key`, key ? { method: 'POST', body: JSON.stringify({ key }) } : { method: 'POST' });
}
/** The wrong guesses were of the company's own people: the HR list lets in by itself again. */
export function trustSignupLink(id: string): Promise<SignupLink> {
  return requestJson<SignupLink>(`${signupDesk}/links/${id}/trust`, { method: 'POST' });
}
export async function removeSignupLink(id: string): Promise<void> {
  await request(`${signupDesk}/links/${id}`, { method: 'DELETE' });
}
/** Opens or closes the door of the login page, and says what it asks. */
export function changeSignupDoor(door: SignupDoorChange): Promise<SignupDoor> {
  return requestJson<SignupDoor>(`${signupDesk}/door`, { method: 'PUT', body: JSON.stringify(door) });
}
export function listSignupRequests({ place, ...options }: { place?: Place; linkId?: string | null; q?: string; offset?: number } = {}): Promise<SignupQueue> {
  return requestJson<SignupQueue>(`${signupDesk}/requests${signupQuery({ ...placeParams(place), ...options })}`);
}
/** Everyone waiting with nothing against them, for "Liberar todos". */
export function listCleanSignups(place?: Place): Promise<{ ids: string[] }> {
  return requestJson<{ ids: string[] }>(`${signupDesk}/requests/clean${signupQuery(placeParams(place))}`);
}
export function approveSignups(ids: string[], withoutPicture = false): Promise<SignupOutcome> {
  return requestJson<SignupOutcome>(`${signupDesk}/requests/approve`, { method: 'POST', body: JSON.stringify({ ids, withoutPicture }) });
}
export function refuseSignups(ids: string[]): Promise<SignupOutcome> {
  return requestJson<SignupOutcome>(`${signupDesk}/requests/refuse`, { method: 'POST', body: JSON.stringify({ ids }) });
}
/** "Não é da minha unidade": they are of no unit any more, and only the administration still sees them. */
export function signupsNotMine(ids: string[]): Promise<SignupOutcome> {
  return requestJson<SignupOutcome>(`${signupDesk}/requests/not-mine`, { method: 'POST', body: JSON.stringify({ ids }) });
}
export async function correctSignup(id: string, change: { name: string; registration: string | null; unitId: string | null; sectorId: string | null }): Promise<void> {
  await request(`${signupDesk}/requests/${id}`, { method: 'PUT', body: JSON.stringify(change) });
}
export function listSignupRoster(options: { q?: string; missing?: boolean; offset?: number } = {}): Promise<SignupRosterPage> {
  return requestJson<SignupRosterPage>(`${signupDesk}/roster${signupQuery(options)}`);
}
export function addSignupRoster(rows: SignupRosterRow[], dryRun: boolean): Promise<SignupRosterResult> {
  return requestJson<SignupRosterResult>(`${signupDesk}/roster`, { method: 'POST', body: JSON.stringify({ dryRun, rows }) });
}
export async function removeSignupRosterLine(id: string): Promise<void> {
  await request(`${signupDesk}/roster/${id}`, { method: 'DELETE' });
}
export function clearSignupRoster(): Promise<{ removed: number }> {
  return requestJson<{ removed: number }>(`${signupDesk}/roster`, { method: 'DELETE' });
}

// ---------- Chat da empresa ----------

export interface ChatGroup { id: string; name: string; unread: number; lastId: number }
export interface ChatState {
  available: boolean; accepted: boolean; muted: boolean; moderates: boolean; operation: boolean;
  me: string; myName: string; myPicture: string | null; noticeVersion: number; reports: number; groups: ChatGroup[]; help: ChatHelp;
  /** Reads what was done in the chat of the whole company; a coordinator does not. */
  audits?: boolean;
}
/**
 * The help inside the chat, which every company has, with its groups on or off. `asks`: the person asks the administration
 * of the company; `answers`: they answer people (a coordinator does both, and has no support to ask: `support` is the
 * administration's). `waiting`: people who wait for an answer; `unread`: answers not read (the person's, or the company's
 * support); `open`: what was asked and is not over.
 */
export interface ChatHelp { asks: boolean; answers: boolean; waiting: number; unread: number; open: number; support?: boolean }
export interface ChatMessage {
  id: number; authorId: string; author: string; picture: string | null; mine: boolean; fromOperation: boolean;
  body: string | null; sentAt: string; removed: boolean;
  /** What whoever reads may do about it, and about who wrote it. */
  mayModerate?: boolean; mayMute?: boolean;
}
export interface ChatPage { messages: ChatMessage[]; removed: number[]; more: boolean }
export interface ChatReport {
  id: string; messageId: number; group: string; author: string; authorId: string; body: string; category: string;
  reason: string | null; createdAt: string; removed: boolean; hidden: boolean; mine: boolean; mayMute?: boolean;
}
export interface ChatMuted { userId: string; name: string; reason: string | null; mutedAt: string }
export interface ChatAuditLine { at: string; action: string; actor: string; subject: string }
/** `help`: the people of the company may ask its administration for help, whatever the plan. */
export interface ChatCompanySwitch {
  id: string; name: string; plan: string; inPlan: boolean; enabled: boolean; help: boolean;
  units: { id: string; name: string; enabled: boolean }[];
}
export interface ChatBlockedWord { id: string; word: string }

/** The operation reaches a company's chat through the company's admin routes; everyone else through the company's own address. */
const chatBase = (): string => (chatCompanyId || adminCompany() ? '/api/admin/chat' : '/api/chat');
let chatCompanyId: string | null = null;
/** The company whose chat the operation is reading on its own chat page (null: none). Only the chat's calls follow it. */
export function readChatOfCompany(companyId: string | null): void { chatCompanyId = companyId; }
const json = (method: string, body?: unknown): RequestInit => ({ method, body: JSON.stringify(body ?? {}) });

/** True while the operation is working inside a company (its chat is that company's). */
export function isInsideCompany(): boolean { return adminCompany() !== null; }

export const getChatState = (): Promise<ChatState> => requestJson<ChatState>(`${chatBase()}/state`);
export const acceptChatNotice = (): Promise<unknown> => request(`${chatBase()}/accept`, json('POST'));
export function getChatMessages(group: string, range: { after?: number; before?: number } = {}): Promise<ChatPage> {
  const query = new URLSearchParams({ group });
  if (range.after !== undefined) query.set('after', String(range.after));
  if (range.before !== undefined) query.set('before', String(range.before));
  return requestJson<ChatPage>(`${chatBase()}/messages?${query}`);
}
export const sendChatMessage = (group: string, text: string): Promise<ChatMessage> =>
  requestJson<ChatMessage>(`${chatBase()}/messages`, json('POST', { group, text }));
export const markChatRead = (group: string, lastId: number): Promise<unknown> => request(`${chatBase()}/read`, json('POST', { group, lastId }));
export const removeChatMessage = (id: number, reason?: string): Promise<unknown> => request(`${chatBase()}/messages/${id}/remove`, json('POST', { reason }));
export const reportChatMessage = (id: number, category: string): Promise<unknown> => request(`${chatBase()}/messages/${id}/report`, json('POST', { category }));
export const listChatReports = (): Promise<ChatReport[]> => requestJson<ChatReport[]>(`${chatBase()}/reports`);
export const dismissChatReport = (id: string): Promise<unknown> => request(`${chatBase()}/reports/${id}/dismiss`, json('POST'));
export const listChatMuted = (): Promise<ChatMuted[]> => requestJson<ChatMuted[]>(`${chatBase()}/muted`);
export const setChatMuted = (userId: string, muted: boolean, reason?: string): Promise<unknown> =>
  request(`${chatBase()}/muted/${userId}`, json('PUT', { muted, reason }));
export const listChatAudit = (): Promise<ChatAuditLine[]> => requestJson<ChatAuditLine[]>(`${chatBase()}/audit`);

// ---------- Perfil de cada pessoa ----------

/** Who is signed in, as their own profile page shows it; what the company did not fill in is null. */
export interface MyProfile {
  name: string; login: string; registration: string | null; email: string | null; phone: string | null; unit: string | null; sector: string | null;
  company: string | null; picture: string | null;
  /** The character they chose in Editar avatar, if any. */
  avatar?: string | null;
  /** The units they coordinate. */
  coordinates?: string[];
}
export const getMyProfile = (): Promise<MyProfile> => requestJson<MyProfile>('/api/profile');
/** Who administers the company takes down a picture that should not be there. */
export const removePictureOf = (userId: string): Promise<unknown> => request(`/api/admin/profile/pictures/${userId}`, { method: 'DELETE' });
export const saveProfilePicture = (pictureBase64: string): Promise<{ picture: string }> =>
  requestJson<{ picture: string }>('/api/profile/picture', json('PUT', { pictureBase64 }));
export const removeProfilePicture = (): Promise<unknown> => request('/api/profile/picture', { method: 'DELETE' });
export const saveAvatar = (look: string): Promise<{ avatar: string }> =>
  requestJson<{ avatar: string }>('/api/profile/avatar', json('PUT', { look }));
export const getMyDataPdf = async (): Promise<Blob> => (await request('/api/privacy/my-data.pdf')).blob();

// ---------- Comentários nos vídeos ----------

/** A comment under a video, with its first answers and how many there are (an answer has none of its own). */
export interface VideoComment {
  id: number; author: string; picture: string | null; mine: boolean; fromOperation: boolean; fromCompany: boolean;
  body: string; sentAt: string; replyCount: number; replies: VideoComment[];
  /** How many liked the comment, and whether the person did. */
  likes: number; liked: boolean;
}
/** `available` false: the company has its comments off, and nothing of them shows. */
export interface VideoCommentPage {
  available: boolean; muted: boolean; moderates: boolean; myName: string; myPicture: string | null; total: number; items: VideoComment[]; more: boolean;
}
const commentsOf = (trackId: string, lessonId: string): string => `/api/learning/tracks/${trackId}/lessons/${lessonId}/comments`;
/** The comments of a video, the newest first; with `before`, the ones older than that one. */
export const listVideoComments = (trackId: string, lessonId: string, before?: number): Promise<VideoCommentPage> =>
  requestJson<VideoCommentPage>(`${commentsOf(trackId, lessonId)}${before === undefined ? '' : `?before=${before}`}`);
export const sendVideoComment = (trackId: string, lessonId: string, text: string, parentId?: number): Promise<VideoComment> =>
  requestJson<VideoComment>(commentsOf(trackId, lessonId), json('POST', { text, parentId }));
export const listVideoCommentReplies = (id: number, after?: number): Promise<VideoComment[]> =>
  requestJson<VideoComment[]>(`/api/learning/comments/${id}/replies${after === undefined ? '' : `?after=${after}`}`);
export const removeVideoComment = (id: number): Promise<unknown> => request(`/api/learning/comments/${id}/remove`, json('POST'));
export const reportVideoComment = (id: number, category: string): Promise<unknown> => request(`/api/learning/comments/${id}/report`, json('POST', { category }));
/** Likes a comment (or an answer) or takes the like back; says how many like it now. */
export const likeVideoComment = (id: number, liked: boolean): Promise<{ liked: boolean; likes: number }> =>
  requestJson<{ liked: boolean; likes: number }>(`/api/learning/comments/${id}/like`, json('PUT', { liked }));

/**
 * The like beside a video (there is no dislike). `count`: how many people of the company liked it. `comment`: the
 * feedback of the person's like (the box after liking), apart from the comments under the video.
 */
export interface VideoLike { liked: boolean; count: number; comment: string | null }
const likeOf = (trackId: string, lessonId: string): string => `/api/learning/tracks/${trackId}/lessons/${lessonId}/like`;
export const getVideoLike = (trackId: string, lessonId: string): Promise<VideoLike> => requestJson<VideoLike>(likeOf(trackId, lessonId));
export const saveVideoLike = (trackId: string, lessonId: string, liked: boolean): Promise<VideoLike> =>
  requestJson<VideoLike>(likeOf(trackId, lessonId), json('PUT', { liked }));
/** Keeps the feedback of the like: only the person and the operation read it. */
export const saveVideoLikeComment = (trackId: string, lessonId: string, text: string): Promise<VideoLike> =>
  requestJson<VideoLike>(`${likeOf(trackId, lessonId)}/comment`, json('PUT', { text }));
/** A video the person liked, with the feedback of the like when they wrote one. */
export interface MyVideoReaction { lessonId: string; liked: boolean; comment: string | null; commentedAt: string | null }
export const listMyVideoReactions = (): Promise<MyVideoReaction[]> => requestJson<MyVideoReaction[]>('/api/learning/video-reactions');

/** The operation's view of the likes. `comments`: under the videos; `feedbacks`: of the likes (the box after liking). */
export interface VideoLikeCompany { id: string; name: string; likes: number }
export interface VideoLikeWords { author: string; company: string; body: string; sentAt: string; video: string | null; likes: number }
export interface VideoLikeRow {
  reference: string; title: string; picture: string | null; frame: string | null; provider: string; likes: number; viewers: number; rate: number;
  comments: number; feedbacks: number; lastLikedAt: string; companies: VideoLikeCompany[];
}
/** Everything said about one video: every feedback of its likes and every comment under it, with its answers. */
export interface VideoLikeThread { author: string; company: string; body: string; sentAt: string; replies: VideoLikeWords[]; likes: number }
export interface VideoLikeConversation { feedback: VideoLikeWords[]; comments: VideoLikeThread[] }
export const getVideoLikeConversation = (reference: string, companyId?: string): Promise<VideoLikeConversation> => {
  const query = new URLSearchParams({ reference });
  if (companyId) query.set('companyId', companyId);
  return requestJson<VideoLikeConversation>(`/api/platform/video-likes/conversation?${query.toString()}`);
};
/** A comment (or an answer) among the most liked, with the video it is under. */
export interface VideoLikeTopComment {
  author: string; company: string; body: string; sentAt: string; likes: number; answer: boolean; video: string; picture: string | null; frame: string | null;
}
export interface VideoLikeAttention { reference: string; title: string; picture: string | null; frame: string | null; viewers: number; likes: number; rate: number }
export interface VideoLikeReport {
  likes: number; previousLikes: number | null; videos: number; people: number; comments: number; replies: number; commentLikes: number; feedbacks: number; rate: number;
  days: { day: string; likes: number }[]; companies: VideoLikeCompany[]; rows: VideoLikeRow[]; attention: VideoLikeAttention[]; latestFeedback: VideoLikeWords[];
  topComments: VideoLikeTopComment[];
}
export const getVideoLikeReport = (companyId?: string, days?: number): Promise<VideoLikeReport> => {
  const query = new URLSearchParams();
  if (companyId) query.set('companyId', companyId);
  if (days) query.set('days', String(days));
  const text = query.toString();
  return requestJson<VideoLikeReport>(`/api/platform/video-likes${text ? `?${text}` : ''}`);
};

export type CommentView = 'all' | 'questions' | 'reported' | 'removed';
/** A comment as the company's moderation sees it; `reports`: what the open reports are about, never who reported; `removedBy`: null when the author took it back. */
export interface ModeratedComment {
  id: number; authorId: string; author: string; picture: string | null; unit: string | null; mine: boolean; fromOperation: boolean; fromCompany: boolean;
  muted: boolean; body: string; sentAt: string; video: string; training: string; removed: boolean; removedBy: string | null; hidden: boolean;
  preserved: boolean; reports: string[]; parent: { author: string; body: string } | null; replies: ModeratedComment[];
  /** Whoever reads may silence the author, and take their picture down. */
  mayMute?: boolean;
  /** Whoever reads may take it down. */
  mayModerate?: boolean;
}
export interface CommentDesk {
  enabled: boolean; operation: boolean; /** False: the company's plan has no comments. */ inPlan?: boolean; counts: Record<CommentView, number>; trainings: { id: string; title: string }[]; items: ModeratedComment[]; more: boolean;
}
export interface CommentMuted { userId: string; name: string; mutedAt: string }
export interface CommentQuery { view: CommentView; trainingId?: string | null; place?: Place; q?: string; before?: number }
const commentDesk = '/api/admin/comments';
export const listComments = ({ place, ...query }: CommentQuery): Promise<CommentDesk> =>
  requestJson<CommentDesk>(`${commentDesk}${rankingQuery({ ...query, ...placeParams(place) })}`);
/** What waits for someone of the company: comments reported, and questions nobody of it answered. */
export const getCommentAttention = (): Promise<{ reported: number; questions: number }> => requestJson(`${commentDesk}/attention`);
export const saveCommentSettings = (enabled: boolean): Promise<{ enabled: boolean }> => requestJson(`${commentDesk}/settings`, json('PUT', { enabled }));
export const replyToComment = (id: number, text: string): Promise<ModeratedComment> => requestJson<ModeratedComment>(`${commentDesk}/${id}/replies`, json('POST', { text }));
export const removeComment = (id: number): Promise<unknown> => request(`${commentDesk}/${id}/remove`, json('POST'));
export const keepComment = (id: number): Promise<unknown> => request(`${commentDesk}/${id}/keep`, json('POST'));
export const releaseComment = (id: number): Promise<unknown> => request(`${commentDesk}/${id}/release`, json('POST'));
export const listCommentMuted = (): Promise<CommentMuted[]> => requestJson<CommentMuted[]>(`${commentDesk}/muted`);
export const setCommentMuted = (userId: string, muted: boolean): Promise<unknown> => request(`${commentDesk}/muted/${userId}`, json('PUT', { muted }));

export const listChatCompanies = (): Promise<ChatCompanySwitch[]> => requestJson<ChatCompanySwitch[]>('/api/platform/chat/companies');
export const setChatCompany = (companyId: string, enabled: boolean): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}`, json('PUT', { enabled }));
export const setChatHelp = (companyId: string, enabled: boolean): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}/help`, json('PUT', { enabled }));
export const setChatUnit = (companyId: string, unitId: string, enabled: boolean): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}/units/${unitId}`, json('PUT', { enabled }));
export const listChatWords = (): Promise<ChatBlockedWord[]> => requestJson<ChatBlockedWord[]>('/api/platform/chat/words');
export const addChatWords = (words: string[]): Promise<ChatBlockedWord[]> => requestJson<ChatBlockedWord[]>('/api/platform/chat/words', json('POST', { words }));
export const removeChatWord = (id: string): Promise<unknown> => request(`/api/platform/chat/words/${id}`, { method: 'DELETE' });

export interface ChatExportLine { from: string; to: string; requestedBy: string; reason: string; messages: number; sha256: string; exportedBy: string; exportedAt: string }
export interface ChatExportRequest { from: string; to: string; group: string; requestedBy: string; reason: string; preserve: boolean }
export const listChatExports = (companyId: string): Promise<ChatExportLine[]> => requestJson<ChatExportLine[]>(`/api/platform/chat/companies/${companyId}/exports`);
export async function exportChat(companyId: string, body: ChatExportRequest): Promise<{ blob: Blob; name: string; sha256: string }> {
  const response = await request(`/api/platform/chat/companies/${companyId}/exports`, json('POST', body));
  return { blob: await response.blob(), name: `chat-${body.from}-a-${body.to}.xlsx`, sha256: response.headers.get('X-Content-SHA256') ?? '' };
}
export const releaseChatPreservation = (companyId: string, from: string, to: string): Promise<unknown> =>
  request(`/api/platform/chat/companies/${companyId}/release`, json('POST', { from, to }));

// ---------- No chat: ajuda (a pessoa pede à administração), suporte (a administração pede à operação) e perguntas frequentes ----------

/** Whose turn it is: of who answers, of who asked, or nobody's any more. */
export type HelpStatus = 'waiting' | 'answered' | 'closed';
/** `by`: who of the operation wrote it; only the operation knows. */
export interface HelpMessage {
  id: number; side: 'requester' | 'company' | 'operation'; author: string; picture: string | null; mine: boolean; body: string; sentAt: string; by: string | null;
}
export interface HelpReference { id: number; requester: string; subject: string; excerpt: string; status: HelpStatus }
/**
 * A request with its conversation. `asking`: who reads is on the side that asked. `canAnswer`: they are one of those who
 * answer it. `origin`: the person's request the support is about; `support`: what was asked the operation about this one.
 */
export interface HelpThread {
  id: number; subject: string; status: HelpStatus; toOperation: boolean; asking: boolean; canAnswer: boolean; openedAt: string; waitingSince: string | null;
  requester: string; picture: string | null; unit: string | null; sector: string | null; company: string | null; companyId: string;
  page: string | null; device: string | null; origin: HelpReference | null; support: HelpReference | null; articleId: string | null; messages: HelpMessage[];
}
/** A request in a list. `unread`: there is an answer the side that asked has not read. */
export interface HelpRow {
  id: number; subject: string; status: HelpStatus; excerpt: string; requester: string; picture: string | null; unit: string | null; company: string | null;
  companyId: string; toOperation: boolean; openedAt: string; lastMessageAt: string; waitingSince: string | null; unread: boolean;
}
export interface HelpArticle { id: string; question: string; answer: string; subject: string }
/** `page`: the address the person was at; the server keeps it by its name. */
export interface HelpAsk { subject: string; text: string; page?: string | null; device?: string | null; originId?: number | null }
export interface HelpHome { faq: HelpArticle[]; requests: HelpRow[] }

const personHelp = '/api/help';
export const getHelp = (): Promise<HelpHome> => requestJson<HelpHome>(personHelp);
export const askForHelp = (ask: HelpAsk): Promise<HelpThread> => requestJson<HelpThread>(`${personHelp}/requests`, json('POST', ask));
export const getHelpRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${personHelp}/requests/${id}`);
export const writeHelpRequest = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${personHelp}/requests/${id}/messages`, json('POST', { text }));
export const readHelpRequest = (id: number, lastId: number): Promise<unknown> => request(`${personHelp}/requests/${id}/read`, json('POST', { lastId }));
export const closeHelpRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${personHelp}/requests/${id}/close`, json('POST'));

/** What the people of the company asked; `operation`: who reads is the operation, inside the company. */
export interface HelpDesk { operation: boolean; counts: Record<HelpStatus, number>; items: HelpRow[]; more: boolean }
const helpDesk = '/api/admin/help';
export const listHelpDesk = (query: { view: HelpStatus | 'all'; subject?: string; q?: string; offset?: number }): Promise<HelpDesk> =>
  requestJson<HelpDesk>(`${helpDesk}/requests${rankingQuery({ ...query })}`);
export const getHelpDeskRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/requests/${id}`);
export const answerHelpDesk = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${helpDesk}/requests/${id}/messages`, json('POST', { text }));
export const closeHelpDesk = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/requests/${id}/close`, json('POST'));

/** What the company asked the operation, with the frequent questions of who administers a company. */
export interface CompanySupport { operation: boolean; faq: HelpArticle[]; items: HelpRow[]; more: boolean }
export const listCompanySupport = (query: { view?: 'open' | 'closed' | 'all'; offset?: number } = {}): Promise<CompanySupport> =>
  requestJson<CompanySupport>(`${helpDesk}/support${rankingQuery({ ...query })}`);
export const askForSupport = (ask: HelpAsk): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/support`, json('POST', ask));
export const getCompanySupport = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/support/${id}`);
export const writeCompanySupport = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${helpDesk}/support/${id}/messages`, json('POST', { text }));
export const readCompanySupport = (id: number, lastId: number): Promise<unknown> => request(`${helpDesk}/support/${id}/read`, json('POST', { lastId }));
export const closeCompanySupport = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${helpDesk}/support/${id}/close`, json('POST'));

/** The support every company asked for, and what their people asked them (`participants`, with how many of those wait). */
export interface SupportDesk {
  counts: Record<HelpStatus | 'participants', number>; companies: { id: string; name: string }[]; items: HelpRow[]; more: boolean;
}
export interface SupportQuery { view: HelpStatus | 'participants'; status?: HelpStatus | ''; companyId?: string; subject?: string; q?: string; offset?: number }
const platformHelp = '/api/platform/help';
export const listSupportDesk = (query: SupportQuery): Promise<SupportDesk> => requestJson<SupportDesk>(`${platformHelp}/requests${rankingQuery({ ...query })}`);
export const getSupportAttention = (): Promise<{ waiting: number }> => requestJson(`${platformHelp}/attention`);
export const getSupportRequest = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${platformHelp}/requests/${id}`);
export const answerSupport = (id: number, text: string): Promise<HelpThread> =>
  requestJson<HelpThread>(`${platformHelp}/requests/${id}/messages`, json('POST', { text }));
export const closeSupport = (id: number): Promise<HelpThread> => requestJson<HelpThread>(`${platformHelp}/requests/${id}/close`, json('POST'));

export type HelpAudience = 'everyone' | 'participants' | 'administration';
export interface HelpArticleRow extends HelpArticle { audience: HelpAudience; published: boolean; updatedAt: string }
export interface HelpArticleDraft { question: string; answer: string; subject: string; audience: HelpAudience; published: boolean; sourceRequestId?: number | null }
/** How much a subject is asked about, by people and by companies, and how many questions are published about it. */
export interface HelpDemand { subject: string; requests: number; fromPeople: number; fromCompanies: number; articles: number }
export interface HelpFaqDesk { items: HelpArticleRow[]; demand: HelpDemand[]; days: number }
export const getFaqDesk = (): Promise<HelpFaqDesk> => requestJson<HelpFaqDesk>(`${platformHelp}/faq`);
export const saveFaq = (id: string | null, draft: HelpArticleDraft): Promise<HelpArticleRow> =>
  requestJson<HelpArticleRow>(`${platformHelp}/faq${id ? `/${id}` : ''}`, json(id ? 'PUT' : 'POST', draft));
export const removeFaq = (id: string): Promise<unknown> => request(`${platformHelp}/faq/${id}`, { method: 'DELETE' });
export const orderFaq = (ids: string[]): Promise<unknown> => request(`${platformHelp}/faq/order`, json('PUT', { ids }));
