import type { PlanLock } from '@/plans/offers';

/** What cannot be changed in the editor: the names and cover, the grid of videos, the games and questions. */
export interface EditorLocks {
  details: boolean; grid: boolean; activities: boolean; plan?: string;
  /** Offers the upgrade that has the games: what adds one shows with a lock, and calls it. */
  onLockedGames?: () => void;
  /** The plan holds the training as it is: the editor opens to be tried, and what would be kept offers the upgrade. */
  onLocked?: (lock: PlanLock) => void;
}
export const noLocks: EditorLocks = { details: false, grid: false, activities: false };

export interface OutlineActions {
  onSelect: (key: string) => void;
  onTitle: (title: string) => void;
  onAddLesson: () => void;
  onAddVideo: (lessonId: string) => void;
  onRenameLesson: (lessonId: string, title: string) => void;
  onMoveLesson: (lessonId: string, offset: -1 | 1) => void;
  onRemoveLesson: (lessonId: string) => void;
  onRenameVideo: (videoId: string, title: string) => void;
  onMoveVideo: (videoId: string, offset: -1 | 1) => void;
  onRemoveVideo: (videoId: string) => void;
  /** Opens the choice of a game that comes after that many videos (the end of a título); the arrows take it from there. */
  onAddActivity: (afterVideoCount: number) => void;
  /** Moves an activity (by its placement) one step in the participant's order. */
  onMoveActivity: (placementIndex: number, delta: -1 | 1) => void;
  /** Takes an activity (by its placement) out of the training; the game stays in the list of games. */
  onRemoveActivity: (placementIndex: number) => void;
  onDuplicate: () => void;
}
