import type { PlayerQualitySummary } from '@sipat/video-player';
import { currentAntiforgeryToken, forgetAntiforgeryToken } from './antiforgery';
import { requestJson } from './http';
import { readPart, type Part, type PartAsked } from './query';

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
  if (!response.ok) forgetAntiforgeryToken();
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

/** What the sessions behind a number of the page have in common. */
export type QualityTrait = 'connection' | 'device' | 'quality' | 'day' | 'delivery' | 'hour' | 'video';
/** The sessions behind a number: `of` is which one of the trait (none: the ones it is not known of), and `trouble` only the ones with it. */
export interface QualityCut { by?: QualityTrait; of?: string | null; trouble?: 'stalled' | 'neverStarted' }
/** Somebody behind a number of the page, and how the videos went for them. Without a name, the account is gone. */
export interface QualityViewer {
  id: string; person: string | null; login: string | null; unit: string | null; sessions: number; stalled: number; neverStarted: number; stalledTimePercent: number;
}
export const listQualityViewers = (companyId: string, filter: QualityFilter, cut: QualityCut, part: PartAsked): Promise<Part<QualityViewer>> =>
  readPart<Omit<QualityViewer, 'id'> & { personId: string }>(`/api/platform/companies/${encodeURIComponent(companyId)}/playback-quality/people`,
    { sipatId: filter.sipatId, day: filter.day, by: cut.by, of: cut.of, trouble: cut.trouble, ...part }, row => row.personId);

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
