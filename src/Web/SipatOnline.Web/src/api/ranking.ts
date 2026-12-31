import type { GamificationGameType } from './games';
import { okJson, platformCatalog, requestJson, takeBoot } from './http';
import { type Place, placeParams } from './people';
import { type Part, type PartAsked, queryString, readPart } from './query';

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
  /** The three of the podium only: the character they made, by its name (learning/buddy/look.ts), if any. */
  avatar?: string | null }
export interface RankingGroup { position: number; name: string; within: string | null; members: number; players: number; average: number; isMine?: boolean }
/** The participant's ranking. `visible: false`: the company closed it. The lists bring the first ten and, further down, this person and their neighbours. */
export type ParticipantRanking =
  | { visible: false }
  | {
    visible?: undefined; head: RankingHead; ranked: number; participants?: number;
    /** The participant's own card; no position while they have no points. */
    me?: { position: number | null; points: number; stars: number; games: number;
      /** The character they made, by its name (learning/buddy/look.ts), if any. */
      avatar?: string | null; ahead: { name: string; points: number } | null } | null;
    people?: RankingPerson[];
    best?: number; myGroup?: RankingGroup | null; groups?: RankingGroup[];
  };

/**
 * `top`: how many of the first ones come; the participant opens more by tapping the dots. `asOperation`: the same
 * ranking for the operation entered in a company as its administrator (no card of its own: it plays in no company).
 */
export function getRanking(by: RankingBy = 'people', scope: RankingScope = 'all', period: RankingPeriod = 'all', top = 10, asOperation = false): Promise<ParticipantRanking> {
  const path = asOperation ? '/api/admin/learning/ranking/as-participant' : '/api/learning/ranking';
  return requestJson<ParticipantRanking>(`${path}?by=${by}&scope=${scope}&period=${period}&top=${top}`);
}

/** Only the person's own place, for the badge over their trainings: none of the first ones is asked for. */
export const getMyStanding = async (): Promise<ParticipantRanking> =>
  (await takeBoot('standing', okJson<ParticipantRanking>)) ?? await getRanking('people', 'all', 'all', 0);

export interface CompanyRankingPerson { position: number; id: string; name: string; unit: string | null; sector: string | null; games: number; stars: number; points: number }
export interface CompanyRankingGroup { position: number; unitId: string | null; sectorId: string | null; name: string; within: string | null; members: number; players: number; points: number; average: number }
/**
 * The company's ranking: its numbers, one page of the people in order, and every sector and unit. `players` finished a
 * game, with a point or without, and are the ones the groups count too; `ranked` made a point, and so have a place.
 */
export interface CompanyRanking {
  participants: number; players: number; ranked: number; games: number; stars: number; points: number; found: number;
  people: CompanyRankingPerson[]; sectors: CompanyRankingGroup[]; units: CompanyRankingGroup[];
}
/** The columns the list of the people of the ranking is put in order by, on the server; unasked, the order of the dispute. */
export type RankingPeopleColumn = 'position' | 'name' | 'unit' | 'sector' | 'games' | 'stars' | 'points';
export interface CompanyRankingQuery { place?: Place; sectorId?: string | null; period?: RankingPeriod; q?: string; skip?: number; take?: number; sort?: RankingPeopleColumn; descending?: boolean }

export function getCompanyRanking(query: CompanyRankingQuery = {}): Promise<CompanyRanking> {
  const { place, descending, ...rest } = query;
  // the direction only goes with a column: unasked, the order is the dispute's
  return requestJson<CompanyRanking>(`/api/admin/learning/ranking${queryString({ ...placeParams(place), ...rest, descending: rest.sort ? String(descending ?? false) : undefined })}`);
}

/** Which people a number of the ranking counts; unsaid, everyone, played or not. */
export type RankingHeadcount = 'players' | 'pointless';
/** Whose the numbers of the page are: the people of the place and of the sector, and what they made in the period. */
export interface RankingCut { place?: Place; sectorId?: string | null; period?: RankingPeriod }
/** Somebody a number of the ranking counts, with what they made in the games that count. */
export interface CountedPerson { id: string; person: string; unit: string | null; sector: string | null; games: number; stars: number; points: number }
export const listRankingPeople = ({ place, sectorId, period }: RankingCut, who: RankingHeadcount | undefined, part: PartAsked): Promise<Part<CountedPerson>> =>
  readPart<Omit<CountedPerson, 'id'> & { personId: string }>('/api/admin/learning/ranking/people', { ...placeParams(place), sectorId, period, who, ...part }, row => row.personId);

export interface QuestionMetric { index: number; text: string; answered: number; correct: number; options: { text: string; count: number; correct: boolean }[] }
/** How a game went for the company: who played, how well, whether they liked it, and each of its questions at the first try. */
export interface GameMetric {
  id: string; title: string; gameType: GamificationGameType; countsForRanking: boolean; players: number; averageStars: number;
  averagePoints: number; likes: number; dislikes: number; questions: QuestionMetric[];
}
export function getCompanyGameMetrics(place?: Place, sectorId?: string | null): Promise<GameMetric[]> {
  return requestJson<GameMetric[]>(`/api/admin/learning/ranking/games${queryString({ ...placeParams(place), sectorId })}`);
}

/** Somebody who finished a game: the best they made of it, and when they last did. Without a name, the account is gone. */
export interface GamePlayer { id: string; person: string | null; login: string | null; unit: string | null; sector: string | null; stars: number; points: number; playedAt: string }
/** The people `players` counts, once each. */
export const listGamePlayers = (gameId: string, { place, sectorId }: RankingCut, part: PartAsked): Promise<Part<GamePlayer>> =>
  readPart<Omit<GamePlayer, 'id'> & { personId: string }>(`/api/admin/learning/ranking/games/${gameId}/people`, { ...placeParams(place), sectorId, ...part }, row => row.personId);

/** How a game of the library goes in every company together (the operation's list). */
export interface LibraryGameMetric { id: string; players: number; averageStars: number; likes: number; dislikes: number }
export function getLibraryGameMetrics(): Promise<LibraryGameMetric[]> {
  return requestJson<LibraryGameMetric[]>(`${platformCatalog}/modules/metrics`);
}

/** Somebody of any company who finished a game of the library; without a name, the account is gone. */
export interface LibraryGamePlayer { id: string; person: string | null; login: string | null; companyId: string; company: string | null; stars: number; points: number; playedAt: string }
export const listLibraryGamePlayers = (gameId: string, part: PartAsked): Promise<Part<LibraryGamePlayer>> =>
  readPart<Omit<LibraryGamePlayer, 'id'> & { personId: string }>(`${platformCatalog}/modules/${gameId}/people`, { ...part }, row => row.personId);

/** What the company lets its participants see of the ranking. */
export interface RankingSettings { visible: boolean; showGroups: boolean; firstNameOnly: boolean; prize: string | null }
export function getRankingSettings(): Promise<RankingSettings> {
  return requestJson<RankingSettings>('/api/admin/learning/ranking/settings');
}
export function saveRankingSettings(settings: RankingSettings): Promise<RankingSettings> {
  return requestJson<RankingSettings>('/api/admin/learning/ranking/settings', { method: 'PUT', body: JSON.stringify(settings) });
}

/** The operation marks many games of the library at once as counting for the ranking, or not; says how many changed. */
export function setGamesRanking(ids: string[], counts: boolean): Promise<{ changed: number }> {
  return requestJson<{ changed: number }>(`${platformCatalog}/modules/ranking`, { method: 'PUT', body: JSON.stringify({ ids, counts }) });
}
