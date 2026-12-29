import { editorBase } from './catalog';
import { request, requestJson, trainingEditor } from './http';

export type GamificationGameType = 'Quiz' | 'RiskSpotting' | 'Puzzle' | 'Memory' | 'Scenario' | 'Ordering' | 'SafeOrRisky'
  | 'Sorting' | 'FillGap' | 'WordSearch' | 'SecretWord' | 'RiskCut';

/** How hard a game plays; medium is how every game was before the levels. */
export type GameDifficulty = 'Easy' | 'Medium' | 'Hard';

export interface GameQuestion {
  text: string;
  options: string[];
  correctIndex: number;
  /** Which question of the game it is, for its answers to stay with it when the questions change places; absent on a new one. */
  number?: number | null;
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
  /** In the memory game, a pair with a picture shows it on the first card and the text on the other. */
  pairs: { first: string; second: string; imageUrl?: string | null }[] | null;
  risks: { label: string; x: number; y: number; width: number; height: number }[] | null;
  columns: number;
  /** Seguro ou arriscado and Corta o risco: situations the participant judges. */
  cards?: GameCard[] | null;
  /** Separa certo: the groups, each with its cards. */
  groups?: GameGroup[] | null;
}

export interface GameGroup { label: string; items: string[] }

export interface GameCard { text: string; safe: boolean; explanation: string | null; number?: number | null }

export interface GameModuleData {
  title: string;
  gameType: GamificationGameType;
  questions: GameQuestion[];
  content?: GameContent | null;
  /** Absent on a save: the game keeps what it had. */
  countsForRanking?: boolean;
  difficulty?: GameDifficulty;
}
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

export async function deleteGameModule(moduleId: string): Promise<void> {
  await request(`${editorBase}/modules/${moduleId}`, { method: 'DELETE' });
}

/** A copy of a game the company can use (the operation's, or its own), made the company's own so it can change it. */
export function duplicateCompanyGame(moduleId: string): Promise<GameModule> {
  return requestJson<GameModule>(`${trainingEditor}/modules/${moduleId}/duplicate`, { method: 'POST' });
}
