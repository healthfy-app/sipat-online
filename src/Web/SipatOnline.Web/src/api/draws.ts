import { request, requestJson } from './http';

// ---------- the prize draw at the end of each training

export type DrawMode = 'Company' | 'Unit';
export type DrawRule = 'Completed' | 'Half' | 'Everyone';
export type DrawChances = 'One' | 'PerDay';
export type DrawStatus = 'Running' | 'Published' | 'Cancelled';

export interface DrawSummary { id: string; status: DrawStatus; mode: DrawMode; unitNames: string[]; people: number; createdAt: string; publishedAt: string | null }
/** A training of the company, with the draws made at its end. */
export interface DrawTraining { id: string; title: string; startsAt: string; endsAt: string; draws: DrawSummary[] }
/** A unit before the draw starts; a null id is who has no unit. */
export interface DrawPreviewUnit { unitId: string | null; name: string; people: number; eligible: number; chances: number }
export interface DrawPreview { wholeCompany: boolean; units: DrawPreviewUnit[] }
/** A prize: its place, its name when given, the address of its photo when it has one. */
export interface DrawPrize { prize: number; name: string | null; photo: string | null }
export interface DrawWinner { personId: string; name: string; unitName: string | null; sectorName: string | null; daysDone: number; prize: number; prizeName: string | null }
export interface DrawRound {
  index: number; prize: number; prizeName: string | null; unitId: string | null; unitName: string | null; left: number; leftChances: number;
  winner: DrawWinner | null; skipped: boolean; absent: string[];
}
export interface Draw {
  id: string; sipatEventId: string; trainingTitle: string; mode: DrawMode; rule: DrawRule; chances: DrawChances; prizes: number;
  status: DrawStatus; createdAt: string; publishedAt: string | null; unitNames: string[]; people: number; chancesTotal: number;
  /** The round of the moment; null when every one has its winner or was skipped. */
  currentRound: number | null; rounds: DrawRound[];
  /** Every prize in order, with its name and the address of its photo. */
  prizeList: DrawPrize[];
  /** The fingerprint of the urn when it started, and whether the urn still gives it. */
  urnCode: string; urnIntact: boolean;
}
export interface DrawStart { sipatEventId: string; mode: DrawMode; rule: DrawRule; chances: DrawChances; prizes: number; unitIds: string[]; prizeNames: string[]; prizePhotos: (string | null)[] }

const json = (method: string, body?: unknown): RequestInit => ({ method, body: body === undefined ? undefined : JSON.stringify(body) });

export const listDrawTrainings = (): Promise<DrawTraining[]> => requestJson<DrawTraining[]>('/api/admin/draws');
export const previewDraw = (sipatEventId: string, rule: DrawRule, chances: DrawChances): Promise<DrawPreview> =>
  requestJson<DrawPreview>(`/api/admin/draws/preview?sipatEventId=${sipatEventId}&rule=${rule}&chances=${chances}`);
export const startDraw = (start: DrawStart): Promise<Draw> => requestJson<Draw>('/api/admin/draws', json('POST', start));
export const getDraw = (id: string): Promise<Draw> => requestJson<Draw>(`/api/admin/draws/${id}`);
/** Draws the winner of a round on the server; `absent`: the one just drawn is not there, and someone else is drawn. */
export const pickDrawWinner = (id: string, round: number, absent = false): Promise<Draw> =>
  requestJson<Draw>(`/api/admin/draws/${id}/rounds/${round}/pick${absent ? '?absent=true' : ''}`, json('POST'));
export const skipDrawRound = (id: string, round: number): Promise<Draw> => requestJson<Draw>(`/api/admin/draws/${id}/rounds/${round}/skip`, json('POST'));
export const publishDraw = (id: string): Promise<Draw> => requestJson<Draw>(`/api/admin/draws/${id}/publish`, json('POST'));
export const cancelDraw = (id: string): Promise<unknown> => request(`/api/admin/draws/${id}/cancel`, json('POST'));

/** Someone in the urn as the record lists them, in the order the tickets are counted. */
export interface DrawRecordEntry { name: string; unitName: string | null; sectorName: string | null; daysDone: number; chances: number }
export type DrawPickKind = 'Winner' | 'Absent' | 'Skipped';
/** One thing that happened, in order; a winner with the ticket drawn (from 1) among the round's tickets. */
export interface DrawRecordEvent {
  order: number; at: string; prize: number; prizeName: string | null; unitName: string | null; kind: DrawPickKind;
  personName: string | null; ticket: number | null; tickets: number | null; by: string;
}
export interface DrawRecord { draw: Draw; createdBy: string; urn: DrawRecordEntry[]; events: DrawRecordEvent[] }
export const getDrawRecord = (id: string): Promise<DrawRecord> => requestJson<DrawRecord>(`/api/admin/draws/${id}/record`);

export type MyDrawStage = 'Waiting' | 'Running' | 'Published';
/** The draw of one of the participant's trainings, as they see it. */
export interface MyDraw {
  sipatEventId: string; title: string; endsAt: string; daysDone: number; daysTotal: number; stage: MyDrawStage;
  inUrn: boolean; chances: number; unitName: string | null; won: boolean; prize: number | null; prizeName: string | null; publishedAt: string | null; winners: DrawWinner[];
  /** The fingerprint of the urn and how many were in it, to check against the record. */
  urnCode: string | null; urnPeople: number; prizeList: DrawPrize[];
}
export const listMyDraws = (): Promise<MyDraw[]> => requestJson<MyDraw[]>('/api/learning/draws');
