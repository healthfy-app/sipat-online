import type { GameModule, GamificationGameType } from '@/api';

export type CatalogDialog =
  | { kind: 'create' }
  | { kind: 'categories' }
  | { kind: 'game'; module: GameModule | null; type?: GamificationGameType }
