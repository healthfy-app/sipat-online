import { json, okJson, request, requestJson, takeBoot } from './http';
import { readPart, type Part, type PartAsked } from './query';

// ---------- the prize draw at the end of each training

export type DrawMode = 'Company' | 'Unit';
export type DrawRule = 'Completed' | 'Half' | 'Everyone';
export type DrawChances = 'One' | 'PerDay';
/** Scheduled: set ahead on a day and an hour; the platform draws and publishes it at that hour. */
export type DrawStatus = 'Running' | 'Published' | 'Cancelled' | 'Scheduled';

export interface DrawSummary {
  id: string; status: DrawStatus; mode: DrawMode; unitNames: string[]; people: number; createdAt: string; publishedAt: string | null;
  /** A draw set ahead: its name, the position of its day (from 1) and the moment it is drawn. */
  name?: string | null; dayNumber?: number | null; scheduledAt?: string | null; prizes?: number;
}
/** A training of the company, with the draws made at its end. */
export interface DrawTraining { id: string; title: string; startsAt: string; endsAt: string; draws: DrawSummary[] }
/** A unit before the draw starts; a null id is who has no unit. */
export interface DrawPreviewUnit { unitId: string | null; name: string; people: number; eligible: number; chances: number }
/** A prize: its place, its name when given, the address of its photo when it has one. */
export interface DrawPrize { prize: number; name: string | null; photo: string | null }
export interface DrawWinner { personId: string; name: string; unitName: string | null; sectorName: string | null; daysDone: number; prize: number; prizeName: string | null; picture?: string | null }
/** A day of a training as a draw set ahead sees it. */
export interface DrawDay { id: string; number: number; title: string; date: string | null }
/** The urn as it would be, unit by unit, and the days of the training, in order, for the draw to be put on one. */
export interface DrawPreview { wholeCompany: boolean; units: DrawPreviewUnit[]; days: DrawDay[] }
/** Someone of the urn, as the show passes them by; a null picture shows their initials. */
export interface DrawFace { personId: string; name: string; unitName: string | null; picture: string | null }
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
  unitIds: string[];
  /** A draw set ahead: its name, day, hour ("HH:mm") and the moment it is drawn. */
  name?: string | null; day?: DrawDay | null; time?: string | null; scheduledAt?: string | null;
}
/** A draw made now, by hand; its name is optional. */
export interface DrawStart { sipatEventId: string; mode: DrawMode; rule: DrawRule; chances: DrawChances; prizes: number; unitIds: string[]; prizeNames: string[]; prizePhotos: (string | null)[]; name?: string }

/** A draw set ahead, new (no id) or changed while it waits; a photo "keep:N" keeps the photo the prize N had. With no day it is kept to be put on one later. */
export interface DrawSchedule {
  sipatEventId: string; id: string | null; name: string; dayId: string | null; time: string; mode: DrawMode; rule: DrawRule; chances: DrawChances;
  unitIds: string[]; prizeNames: string[]; prizePhotos: (string | null)[];
}

export const listDrawTrainings = (): Promise<DrawTraining[]> => requestJson<DrawTraining[]>('/api/admin/draws');
export const previewDraw = (sipatEventId: string, rule: DrawRule, chances: DrawChances, dayId?: string): Promise<DrawPreview> =>
  requestJson<DrawPreview>(`/api/admin/draws/preview?sipatEventId=${sipatEventId}&rule=${rule}&chances=${chances}${dayId ? `&dayId=${dayId}` : ''}`);
/** The draws set ahead on the days of a training, in the order they happen. */
export const listScheduledDraws = (sipatEventId: string): Promise<Draw[]> => requestJson<Draw[]>(`/api/admin/draws/schedule?sipatEventId=${sipatEventId}`);
export const saveScheduledDraw = (draw: DrawSchedule): Promise<Draw> => requestJson<Draw>('/api/admin/draws/schedule', json('POST', draw));
export const deleteScheduledDraw = (id: string): Promise<unknown> => request(`/api/admin/draws/schedule/${id}`, json('DELETE'));
export const startDraw = (start: DrawStart): Promise<Draw> => requestJson<Draw>('/api/admin/draws', json('POST', start));
export const getDraw = (id: string): Promise<Draw> => requestJson<Draw>(`/api/admin/draws/${id}`);
/** Draws the winner of a round on the server; `absent`: the person just drawn who is not there, so someone else is drawn. */
export const pickDrawWinner = (id: string, round: number, absent?: string): Promise<Draw> =>
  requestJson<Draw>(`/api/admin/draws/${id}/rounds/${round}/pick${absent ? `?absent=true&personId=${absent}` : ''}`, json('POST'));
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

/** Someone in an urn, as its list shows them. Who is not active any more stays in the urn of a draw that started, without a name. */
export interface UrnPerson { id: string; person: string; unit: string | null; sector: string | null; daysDone: number; chances: number; isActive: boolean }
type SentUrnPerson = Omit<UrnPerson, 'id'> & { personId: string };
/** Who is in the urn of a draw that started; with a round, who can still be drawn in it. */
export const listDrawUrn = (id: string, round: number | null, part: PartAsked): Promise<Part<UrnPerson>> =>
  readPart<SentUrnPerson>(`/api/admin/draws/${id}/urn`, { round, ...part }, row => row.personId);
/** A draw that is only being chosen: its rules, the day it is counted on and its units (none: the whole company). */
export type DrawChosen = Pick<DrawStart, 'sipatEventId' | 'rule' | 'chances' | 'unitIds'> & { dayId: string | null };
/** Who the urn of such a draw would have now. */
export const listUrnAhead = ({ unitIds, ...chosen }: DrawChosen, part: PartAsked): Promise<Part<UrnPerson>> =>
  readPart<SentUrnPerson>(`/api/admin/draws/preview/urn`, { ...chosen, unitIds, ...part }, row => row.personId);

export type MyDrawStage = 'Waiting' | 'Running' | 'Published';
/** The draw of one of the participant's trainings, as they see it. */
export interface MyDraw {
  sipatEventId: string; title: string; endsAt: string; daysDone: number; daysTotal: number; stage: MyDrawStage;
  inUrn: boolean; chances: number; unitName: string | null; won: boolean; prize: number | null; prizeName: string | null; publishedAt: string | null; winners: DrawWinner[];
  /** The fingerprint of the urn and how many were in it, to check against the record. */
  urnCode: string | null; urnPeople: number; prizeList: DrawPrize[];
  /** The draw (none: the training has no draw yet), and of a draw set ahead its name, day and the moment it is drawn. */
  drawId?: string | null; name?: string | null; dayNumber?: number | null; scheduledAt?: string | null;
}
export const listMyDraws = async (): Promise<MyDraw[]> => (await takeBoot('draws', okJson<MyDraw[]>)) ?? await requestJson<MyDraw[]>('/api/learning/draws');

/** What the draw is for the one looking at its screen: their days, whether they are in the urn, and what they won. */
export interface DrawLiveMine { daysDone: number; daysTotal: number; inUrn: boolean; chances: number; prize: number | null; prizeName: string | null; unitName: string | null }
/**
 * The draw as its screen shows it, the same for everyone looking: `now` is the server's clock when it answered, `scheduledAt`
 * the moment it is drawn, and `revealAt` (once published) the moment every screen starts to show the winners. The faces
 * come in the same order to all, so the same ones pass on every screen.
 */
export interface DrawLive {
  id: string; sipatEventId: string; trainingTitle: string; name: string | null; status: DrawStatus; mode: DrawMode; rule: DrawRule; chances: DrawChances;
  now: string; dayNumber: number | null; scheduledAt: string | null; revealAt: string | null; people: number; urnCode: string | null;
  prizeList: DrawPrize[]; winners: DrawWinner[]; faces: DrawFace[]; mine?: DrawLiveMine | null;
}
/** The screen of a draw for who manages it (the big screen). */
export const getDrawLive = (id: string): Promise<DrawLive> => requestJson<DrawLive>(`/api/admin/draws/${id}/live`);
/** The screen of a draw for a participant of its training. */
export const getMyDrawLive = (id: string): Promise<DrawLive> => requestJson<DrawLive>(`/api/learning/draws/${id}/live`);
