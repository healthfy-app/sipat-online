import { Pencil } from 'lucide-react';
import { opsCard } from '@/components/ui/card';
import { useMemo, useState, type ReactNode } from 'react';
import type { GameModule } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { normalize, type CatalogVideo, type Subject } from '@/sipatBuilder/model';
import TrayKinds from './TrayKinds';
import { shownTray, trayLabels, type TrayMode } from './trayModes';
import TrayShelf from './TrayShelf';
import TrayTools from './TrayTools';
import TrayVideoDialog from './TrayVideoDialog';

/**
 * What goes onto the days. A plan that personalizes the grid sees the complete list of videos, narrowed by an assunto
 * (a filter), and, when its plan has games, the list of games beside it; Bronze sees the ready trainings, each one a
 * whole day.
 */
export default function ThemeTray({ subjects, videos = [], games = [], canCustomizeGrid = false, canEditThemes = false, usedIn, gamesUsedIn, onUpload, onOpenGame, onLockedGames, onMore, moreDisabled, draws }: {
  /** The draws of the training, in a list of their own beside the others: dragged onto the days too. */ draws?: { count: number; body: ReactNode };
  /** Opens this training in the full editor: títulos, player, questions and cover. */
  onMore?: () => void;
  moreDisabled?: boolean;
  /** The plan has no games: their list shows beside the videos with a lock, and offers the upgrade. */
  onLockedGames?: () => void;
  /** Opens the sending of videos, for who may send them; they join this list when ready. */
  onUpload?: () => void;
  subjects: Subject[]; videos?: CatalogVideo[]; canCustomizeGrid?: boolean; canEditThemes?: boolean;
  /** The games that can go onto the days (the plan has games). */
  games?: GameModule[];
  /** Where each video already is, as "Dia 2", so the operator sees what is placed. */
  usedIn?: Map<string, string>;
  /** Where each game already is, as "Dia 2". */
  gamesUsedIn?: Map<string, string>;
  /** Opens a game (to see or edit its texts), from the joystick of its card. */
  onOpenGame?: (game: GameModule) => void;
}) {
  const [query, setQuery] = useState('');
  const [filter, setFilter] = useState('');
  const [playing, setPlaying] = useState<CatalogVideo | null>(null);
  const hasGames = canCustomizeGrid && games.length > 0;
  const [mode, setMode] = useState<TrayMode>('videos');
  const current = shownTray(mode, { hasDraws: !!draws, canCustomizeGrid, hasGames });
  const shownSubjects = useMemo(() => subjects.filter(subject => normalize(subject.title).includes(normalize(query))), [subjects, query]);
  const filterIds = subjects.find(item => item.id === filter)?.videoIds;
  const shownVideos = useMemo(() => videos.filter(video => normalize(video.title).includes(normalize(query)) && (!filterIds || filterIds.includes(video.id))), [videos, query, filterIds]);
  const shownGames = useMemo(() => games.filter(game => normalize(game.title).includes(normalize(query))), [games, query]);
  const { section, search, hint } = trayLabels(current);

  return <section aria-label={section} className={cn(opsCard, 'grid gap-2.5 px-4 py-3 max-[760px]:hidden short:gap-1 short:pt-2 short:pb-1')}>
    <div className="flex flex-wrap items-center gap-2">
      <TrayKinds canCustomizeGrid={canCustomizeGrid} current={current} draws={draws?.count} filter={filter} games={shownGames.length} hasGames={hasGames} onFilter={setFilter}
        onLockedGames={onLockedGames} onMode={setMode} shownSubjects={shownSubjects.length} subjects={subjects} videos={shownVideos.length} />
      {onMore && <Button className="rounded-full border-primary/35 bg-primary/10 px-4 font-bold text-primary hover:bg-primary/15 hover:text-primary" disabled={moreDisabled} onClick={onMore} title="Abrir a edição completa: títulos, vídeos, perguntas e capa" variant="outline"><Pencil /> Mais opções</Button>}
      <p className="@container m-0 min-w-0 flex-1 basis-0 text-xs text-muted-foreground"><span className="block truncate @max-[10rem]:hidden" title={hint}>{hint}</span></p>
      <TrayTools canEditThemes={canEditThemes} current={current} onQuery={setQuery} onUpload={onUpload} query={query} search={search} />
    </div>
    {current === 'draws'
      ? draws?.body
      : <TrayShelf current={current} games={shownGames} gamesUsedIn={gamesUsedIn} libraryEmpty={videos.length === 0} noSubjects={subjects.length === 0} onOpenGame={onOpenGame}
        onPlay={setPlaying} subjects={shownSubjects} usedIn={usedIn} videos={shownVideos} />}
    {playing?.source && <TrayVideoDialog onClose={() => setPlaying(null)} place={usedIn?.get(playing.id)} source={playing.source} video={playing} />}
  </section>;
}
