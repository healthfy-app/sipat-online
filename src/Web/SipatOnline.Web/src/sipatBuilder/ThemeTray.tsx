import { CloudUpload, Film, Gamepad2, Gift, Layers, Pencil, Search } from 'lucide-react';
import { opsCard } from '@/components/ui/card';
import { useMemo, useState, type ReactNode } from 'react';
import { isExternal, type GameModule } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input, NativeSelect } from '@/components/ui/input';
import { ExternalVideoFrame } from '@/ExternalVideoPreview';
import { cn } from '@/lib/utils';
import VideoPreview from '@/VideoPreview';
import { LockTag } from '@/plans/PlanPieces';
import GameCard from './GameCard';
import { normalize, type CatalogVideo, type Subject } from './model';
import TrayCard from './TrayCard';
import VideoCard, { videoTime } from './VideoCard';

/**
 * The shelves of videos, games and subjects scroll sideways, and a box that scrolls cuts what goes past its edges: they
 * keep room around the cards for a card that lifts under the pointer, its border and its shadow, and take that room back
 * with negative margins, so the cards stay where they were.
 */
const shelf = 'm-0 -mx-1.5 -mt-1.5 flex list-none gap-2 overflow-x-auto px-1.5 pt-1.5 pb-2 [scrollbar-width:thin]';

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
  const [mode, setMode] = useState<'videos' | 'games' | 'draws'>('videos');
  const current = draws && mode === 'draws' ? 'draws' : !canCustomizeGrid ? 'subjects' : hasGames && mode === 'games' ? 'games' : 'videos';
  const shownSubjects = useMemo(() => subjects.filter(subject => normalize(subject.title).includes(normalize(query))), [subjects, query]);
  const filterIds = subjects.find(item => item.id === filter)?.videoIds;
  const shownVideos = useMemo(() => videos.filter(video => normalize(video.title).includes(normalize(query)) && (!filterIds || filterIds.includes(video.id))), [videos, query, filterIds]);
  const shownGames = useMemo(() => games.filter(game => normalize(game.title).includes(normalize(query))), [games, query]);
  const empty = shownVideos.length === 0;
  const search = current === 'videos' ? 'Buscar vídeo' : current === 'games' ? 'Buscar jogo' : 'Buscar assunto';

  const hint = current === 'draws' ? 'Arraste um sorteio para um dia; um toque abre o sorteio.' : current === 'subjects' ? 'Arraste para um dia e ele traz todos os vídeos e jogos.'
    : current === 'games' ? 'Arraste um jogo para um dia; lá as setas mudam onde ele entra.' : 'Arraste um vídeo para um dia.';

  return <section aria-label={current === 'videos' ? 'Biblioteca de vídeos' : current === 'games' ? 'Jogos' : 'Assuntos do acervo'} className={cn(opsCard, 'grid gap-2.5 px-4 py-3 max-[760px]:hidden short:gap-1 short:pt-2 short:pb-1')}>
    <div className="flex flex-wrap items-center gap-2">
      {canCustomizeGrid || draws
        ? <>
          {hasGames || draws
            ? <div aria-label="O que pôr nos dias" className="inline-flex shrink-0 items-center gap-0.5 rounded-full bg-muted p-1" role="group">
              {([canCustomizeGrid ? ['videos', Film, 'Vídeos', shownVideos.length] : ['videos', Layers, 'Assuntos', shownSubjects.length], ...(hasGames ? [['games', Gamepad2, 'Jogos', shownGames.length]] : []), ...(draws ? [['draws', Gift, 'Sorteios', draws.count]] : [])] as [typeof mode, typeof Film, string, number][]).map(([value, Icon, label, count]) =>
                <button aria-pressed={(current === 'subjects' ? 'videos' : current) === value} className={cn('inline-flex h-8 min-h-0 cursor-pointer items-center gap-1.5 rounded-full border-0 px-3.5 text-sm font-bold transition-[background-color,color,box-shadow] duration-150',
                  (current === 'subjects' ? 'videos' : current) === value ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
                key={value} onClick={() => setMode(value)} type="button">
                  <Icon aria-hidden="true" className="size-4" />{label}
                  <span className="text-xs font-semibold tabular-nums text-muted-foreground">{count}</span>
                </button>)}
            </div>
            : <h2 className="m-0 flex items-center gap-2 text-base font-extrabold tracking-[-0.01em] text-foreground"><Film aria-hidden="true" className="size-4" /> Lista completa
              <span className="text-xs font-normal tabular-nums text-muted-foreground">{shownVideos.length}</span></h2>}
          {canCustomizeGrid && onLockedGames && !hasGames && <button className="m-0 inline-flex h-8 min-h-0 cursor-pointer items-center gap-1.5 rounded-full border border-dashed border-border bg-transparent px-3 text-sm font-semibold text-muted-foreground transition-colors hover:border-primary hover:text-foreground" onClick={onLockedGames} type="button">
            <Gamepad2 aria-hidden="true" className="size-4" />Jogos <LockTag lock="games" />
          </button>}
          {current === 'videos' && <NativeSelect aria-label="Filtrar por assunto" className="h-9 w-auto max-w-64" onChange={event => setFilter(event.target.value)} value={filter}>
            <option value="">Filtrar por assunto</option>
            {subjects.map(item => <option data-no-translate key={item.id} value={item.id}>{item.title} ({item.videoIds.length})</option>)}
          </NativeSelect>}
        </>
        : <h2 className="m-0 flex items-center gap-2 text-base font-extrabold tracking-[-0.01em] text-foreground"><Layers aria-hidden="true" className="size-4" /> Assuntos do acervo</h2>}
      {onMore && <Button className="rounded-full border-primary/35 bg-primary/10 px-4 font-bold text-primary hover:bg-primary/15 hover:text-primary" disabled={moreDisabled} onClick={onMore} title="Abrir a edição completa: títulos, vídeos, perguntas e capa" variant="outline"><Pencil /> Mais opções</Button>}
      <p className="@container m-0 min-w-0 flex-1 basis-0 text-xs text-muted-foreground"><span className="block truncate @max-[10rem]:hidden" title={hint}>{hint}</span></p>
      <div className="ml-auto flex shrink-0 items-center gap-2">
        {/* sending a video is right here, on top of the list it will join */}
        {onUpload && <Button onClick={onUpload} size="sm" variant="outline"><CloudUpload /> Enviar vídeo</Button>}
        {canEditThemes && <a aria-label="Gerenciar biblioteca" className="grid size-9 place-items-center rounded-md text-muted-foreground hover:bg-accent hover:text-primary" href="/platform/videos" rel="noreferrer" target="_blank" title="Biblioteca de vídeos: marcar os assuntos e as empresas de cada vídeo">
          <Layers aria-hidden="true" className="size-4" />
        </a>}
        <label className={cn('relative', current === 'draws' && 'hidden')}>
          <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input aria-label={search} className="h-9 w-44 pl-8 max-[640px]:w-full" onChange={event => setQuery(event.target.value)}
            placeholder={search} value={query} />
        </label>
      </div>
    </div>
    {current === 'draws' ? draws?.body : current === 'games'
      ? shownGames.length === 0
        ? <p className="m-0 py-3 text-sm text-muted-foreground">Nenhum jogo encontrado.</p>
        : <ul className={shelf}>
          {shownGames.map(game => <li className="shrink-0" key={game.id}><GameCard game={game} onOpen={onOpenGame} place={gamesUsedIn?.get(game.id)} /></li>)}
        </ul>
    : current === 'videos'
      ? empty
        ? <p className="m-0 py-3 text-sm text-muted-foreground">{videos.length === 0 ? 'A biblioteca ainda não tem vídeos prontos. Envie em Biblioteca de vídeos.'
          : 'Nenhum vídeo encontrado.'}</p>
          : <ul className={shelf}>
            {shownVideos.map(video => <li className="shrink-0" key={video.id}><VideoCard onPlay={setPlaying} place={usedIn?.get(video.id)} video={video} /></li>)}
          </ul>
      : shownSubjects.length === 0
        ? <p className="m-0 py-3 text-sm text-muted-foreground">{subjects.length === 0 ? 'Ainda não há assuntos no acervo. Crie em Conteúdo.' : 'Nenhum assunto encontrado.'}</p>
        : <ul className={shelf}>{shownSubjects.map(subject => <li className="shrink-0" key={subject.id}><TrayCard subject={subject} /></li>)}</ul>}
    {playing?.source && <Dialog description={<>{videoTime(playing)}{usedIn?.get(playing.id) && <> · já está no {usedIn.get(playing.id)}</>}</>} named onClose={() => setPlaying(null)} size="lg" title={playing.title}>
      <div className="aspect-video overflow-hidden rounded-xl bg-moss-780 [&_.video-preview]:size-full [&_video]:size-full [&_video]:object-contain">
        {isExternal(playing.source)
          ? <ExternalVideoFrame title={playing.title} video={playing.source} />
          : <VideoPreview preload="metadata" src={playing.source.fileUrl} title={playing.title} versions={playing.source} />}
      </div>
    </Dialog>}
  </section>;
}
