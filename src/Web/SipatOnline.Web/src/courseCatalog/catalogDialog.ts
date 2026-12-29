import type { GameModule, GamificationGameType } from '@/api';

export type CatalogDialog =
  | { kind: 'create' }
  | { kind: 'categories' }
  | { kind: 'game'; module: GameModule | null; type?: GamificationGameType; /** What a new game starts with, when it is made from another one. */ start?: GameModule }
