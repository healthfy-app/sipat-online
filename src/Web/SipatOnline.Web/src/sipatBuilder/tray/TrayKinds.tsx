import { Film, Gamepad2, Layers } from 'lucide-react';
import { NativeSelect } from '@/components/ui/input';
import { LockTag } from '@/plans/PlanPieces';
import type { Subject } from '@/sipatBuilder/model';
import TrayModeSwitch from './TrayModeSwitch';
import type { TrayMode, TrayShown } from './trayModes';

/** The start of the list's head: which list this is, the other kinds there are to put on the days and the filter of the videos. */
export default function TrayKinds({ canCustomizeGrid, current, hasGames, videos, shownSubjects, games, draws, subjects, filter, onMode, onFilter, onLockedGames }: {
  canCustomizeGrid: boolean; current: TrayShown; hasGames: boolean;
  /** How many of each there are to show. */
  videos: number; shownSubjects: number; games: number; draws: number | undefined;
  subjects: Subject[]; filter: string; onMode: (mode: TrayMode) => void; onFilter: (subjectId: string) => void; onLockedGames?: () => void;
}) {
  return canCustomizeGrid || draws !== undefined
    ? <>
      {hasGames || draws !== undefined
        ? <TrayModeSwitch canCustomizeGrid={canCustomizeGrid} current={current} draws={draws} games={hasGames ? games : undefined} onMode={onMode}
          subjects={shownSubjects} videos={videos} />
        : <h2 className="m-0 flex items-center gap-2 text-base font-extrabold tracking-[-0.01em] text-foreground"><Film aria-hidden="true" className="size-4" /> Lista completa
          <span className="text-xs font-normal tabular-nums text-muted-foreground">{videos}</span></h2>}
      {canCustomizeGrid && onLockedGames && !hasGames && <button className="m-0 inline-flex h-8 min-h-0 cursor-pointer items-center gap-1.5 rounded-full border border-dashed border-border bg-transparent px-3 text-sm font-semibold text-muted-foreground transition-colors hover:border-primary hover:text-foreground" onClick={onLockedGames} type="button">
        <Gamepad2 aria-hidden="true" className="size-4" />Jogos <LockTag lock="games" />
      </button>}
      {current === 'videos' && <NativeSelect aria-label="Filtrar por assunto" className="h-9 w-auto max-w-64" onChange={event => onFilter(event.target.value)} value={filter}>
        <option value="">Filtrar por assunto</option>
        {subjects.map(item => <option data-no-translate key={item.id} value={item.id}>{item.title} ({item.videoIds.length})</option>)}
      </NativeSelect>}
    </>
    : <h2 className="m-0 flex items-center gap-2 text-base font-extrabold tracking-[-0.01em] text-foreground"><Layers aria-hidden="true" className="size-4" /> Assuntos do acervo</h2>;
}
