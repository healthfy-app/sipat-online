import { useMemo, type ComponentProps } from 'react';
import type { GameModule } from '@/api';
import type { PlanLock } from '@/plans/offers';
import type { Catalog, Subject } from '@/sipatBuilder/model';
import ThemeTray from './ThemeTray';

/** The lists above the board, fed with the whole catalog and what of it is already on the days. */
export default function BoardTray({ catalog, themes, canCustomizeGrid, canEditThemes, gamesEditable, usedIn, gamesUsedIn, lacks, draws, moreDisabled, onLocked, onMore, onUpload, onOpenGame }: {
  catalog: Catalog; themes: Subject[]; canCustomizeGrid: boolean; canEditThemes: boolean; gamesEditable: boolean;
  usedIn: Map<string, string>; gamesUsedIn: Map<string, string>; lacks?: { videos: boolean; games: boolean }; draws: ComponentProps<typeof ThemeTray>['draws'];
  moreDisabled?: boolean; onLocked?: (lock: PlanLock) => void; onMore?: () => void; onUpload?: () => void; onOpenGame: (game: GameModule) => void;
}) {
  const videos = useMemo(() => [...catalog.videos.values()].sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')), [catalog]);
  const games = useMemo(() => [...catalog.games.values()].sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')), [catalog]);
  return <ThemeTray moreDisabled={moreDisabled} onMore={onMore} onLockedGames={lacks?.games && onLocked ? () => onLocked('games') : undefined} canCustomizeGrid={canCustomizeGrid} canEditThemes={canEditThemes} onUpload={onUpload} subjects={themes}
    games={gamesEditable ? games : []} gamesUsedIn={gamesUsedIn} onOpenGame={onOpenGame}
    usedIn={canCustomizeGrid ? usedIn : undefined} videos={videos} draws={draws} />;
}
