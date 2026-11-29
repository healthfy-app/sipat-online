import { ArrowLeft, Clock, Play, Plus, Search } from 'lucide-react';
import { useDeferredValue, useMemo, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import GameStage from '@/games/GameStage';
import LazyGamePlayer from '@/games/LazyGamePlayer';
import { gameTypeOptions } from '@/gamificationGames';
import { levelLabel, levelOf } from '@/games/difficulty';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';
import type { GameModule, GamificationGameType } from '../api';
import GameModuleForm from '../courseCatalog/GameModuleForm';
import GameTypeGrid, { GameTypeIcon } from '../courseCatalog/GameTypeGrid';
import { pluralize } from './courseFormat';
import { gameTypeLabel } from './courseTrack';

/**
 * Where the chosen game goes: after a number of videos, or at a moment of one video. `taken` are the games that place
 * already has (the título for the first, the video for the second): a game sits there once, as on the board of days.
 */
export type GameTarget =
  | { kind: 'after'; position: number; label: string; taken: string[]; takenNote: string }
  | { kind: 'during'; videoId: string; videoTitle: string; durationSeconds: number; startSeconds: number; taken: string[] };

const clock = (seconds: number) => `${String(Math.floor(seconds / 60)).padStart(2, '0')}:${String(Math.floor(seconds % 60)).padStart(2, '0')}`;
const fold = (text: string) => text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();

/**
 * Choosing a game for a place of the training, in the order one thinks of it: the kind of game, then the game.
 * A search finds a game of any kind at once, and a new one is created here and goes straight to the place.
 * For a game in the middle of a video, the moment is chosen here too, starting from where the preview was.
 */
export default function GamePickerDialog({ modules, target, busy, error, onPick, onClose }: {
  modules: GameModule[];
  target: GameTarget;
  busy: boolean;
  error: string;
  /** The game chosen, and for a game during a video, the moment in milliseconds. */
  onPick: (moduleId: string, timeMilliseconds?: number) => void;
  onClose: () => void;
}) {
  const [type, setType] = useState<GamificationGameType | null>(null);
  const [query, setQuery] = useState('');
  const [creating, setCreating] = useState(false);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState<GameModule | null>(null);
  const lastSecond = target.kind === 'during' ? Math.max(1, Math.floor(target.durationSeconds) - 1) : 1;
  const [seconds, setSeconds] = useState(() => (target.kind === 'during' ? Math.min(lastSecond, Math.max(1, Math.round(target.startSeconds))) : 0));
  // typing stays instant; the list catches up right after
  const term = fold(useDeferredValue(query).trim());
  const shown = useMemo(
    () => modules.filter((module) => (term ? fold(module.title).includes(term) : module.gameType === type)),
    [modules, term, type],
  );
  const taken = useMemo(() => new Set(target.taken), [target.taken]);
  const takenNote = target.kind === 'after' ? target.takenNote : 'Já está neste vídeo';
  const pick = (moduleId: string) => onPick(moduleId, target.kind === 'during' ? seconds * 1000 : undefined);
  const listing = term !== '' || type !== null;
  const typeLabel = gameTypeOptions.find((option) => option.value === type)?.label;

  // the game on test takes the screen by itself: a dialog open under it would keep every click and the focus for itself.
  // Closing it brings the choice back as it was (the kind, the search, the moment).
  if (testing) {
    return (
      <GameStage label={testing.title} onClose={() => setTesting(null)}>
        <LazyGamePlayer module={testing} onClose={() => setTesting(null)} />
      </GameStage>
    );
  }

  if (creating) {
    return (
      <Dialog busy={saving} onClose={onClose} size="lg" title="Novo jogo">
        <GameModuleForm
          initialType={type ?? undefined}
          module={null}
          onBusyChange={setSaving}
          onCancel={() => setCreating(false)}
          onSaved={(_message, saved) => {
            // back to the list, where an error of the placement would show
            setCreating(false);
            pick(saved.id);
          }}
        />
      </Dialog>
    );
  }

  return (
    <Dialog
      description={target.kind === 'after' ? target.label : `No meio de “${target.videoTitle}”: o vídeo pausa, a pessoa joga e o vídeo continua.`}
      onClose={onClose} size="lg" title="Adicionar jogo"
    >
      <div className="grid gap-4">
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}

        {target.kind === 'during' && (
          <div className="grid gap-2 rounded-lg bg-muted/60 px-3.5 py-3">
            <label className="flex items-center justify-between gap-3 text-sm font-semibold" htmlFor="game-moment">
              <span className="flex items-center gap-2"><Clock aria-hidden="true" className="size-4 text-primary" /> Em que momento o jogo aparece</span>
              <output className="rounded-md bg-card px-2 py-0.5 font-mono text-sm tabular-nums shadow-card">{clock(seconds)}</output>
            </label>
            <input
              aria-valuetext={clock(seconds)} className="m-0 h-6 w-full cursor-pointer accent-[var(--brand-primary)]" id="game-moment" max={lastSecond} min={1}
              onChange={(event) => setSeconds(Number(event.target.value))} step={1} type="range" value={seconds}
            />
            <span className="flex justify-between text-xs tabular-nums text-muted-foreground"><span>00:01</span><span>{clock(lastSecond)}</span></span>
          </div>
        )}

        <label className="relative flex items-center text-muted-foreground">
          <Search className="pointer-events-none absolute left-3 size-4" />
          <Input aria-label="Buscar jogo" className="pl-9" data-autofocus onChange={(event) => setQuery(event.target.value)} placeholder="Buscar jogo por nome, em todos os tipos" type="search" value={query} />
        </label>

        {!listing ? (
          <GameTypeGrid compact disabled={busy} modules={modules} onPick={setType} />
        ) : (
          <div className="grid gap-3 motion-safe:animate-arrive" key={term ? 'search' : type}>
            <div className="flex flex-wrap items-center justify-between gap-2">
              {term
                ? <span className="text-sm text-muted-foreground">{pluralize(shown.length, 'jogo encontrado', 'jogos encontrados')}</span>
                : <Button onClick={() => setType(null)} size="sm" variant="ghost"><ArrowLeft /> Tipos de jogo</Button>}
              <Button disabled={busy} onClick={() => setCreating(true)} size="sm" variant="outline">
                <Plus /> {type && !term ? `Criar ${typeLabel}` : 'Criar jogo'}
              </Button>
            </div>
            {shown.length === 0 ? (
              <p className="m-0 rounded-md border border-dashed border-input p-4 text-sm text-muted-foreground">
                {term ? 'Nenhum jogo com esse nome.' : 'Ainda não há jogos deste tipo. Crie o primeiro aqui mesmo.'}
              </p>
            ) : (
              <ul className={cn('m-0 grid max-h-[min(24rem,50dvh)] list-none gap-1.5 overflow-y-auto p-0.5', cascade)}>
                {shown.map((module) => (
                  <li className="flex items-stretch gap-1.5 [contain-intrinsic-size:auto_3.25rem] [content-visibility:auto]" key={module.id}>
                    <button
                      aria-label={taken.has(module.id) ? `${module.title}: ${takenNote}` : `Adicionar ${module.title}`}
                      className="m-0 flex min-h-0 min-w-0 flex-1 cursor-pointer items-center gap-3 rounded-md border border-border bg-card px-3 py-2 text-left transition-[border-color,background-color,scale] hover:border-primary hover:bg-accent active:scale-[0.99] disabled:cursor-default disabled:opacity-50"
                      disabled={busy || taken.has(module.id)}
                      onClick={() => pick(module.id)}
                      type="button"
                    >
                      <GameTypeIcon className="size-8" type={module.gameType} />
                      <span className="grid min-w-0 gap-0.5">
                        <strong className="truncate text-sm font-semibold">{module.title}</strong>
                        <span className="truncate text-xs text-muted-foreground">
                          {[term ? gameTypeLabel(module) : '', `nível ${levelLabel(levelOf(module)).toLowerCase()}`, module.questions.length > 0 ? pluralize(module.questions.length, 'pergunta', 'perguntas') : '', module.countsForRanking ? 'vale para o ranking' : '']
                            .filter(Boolean).join(' · ') || gameTypeLabel(module)}
                        </span>
                      </span>
                      <span className={cn('ml-auto shrink-0 text-xs font-semibold', taken.has(module.id) ? 'text-muted-foreground' : 'text-primary')}>{taken.has(module.id) ? takenNote : 'Adicionar'}</span>
                    </button>
                    <Button aria-label={`Testar jogo ${module.title}`} className="h-auto" onClick={() => setTesting(module)} size="sm" title="Testar antes de adicionar" variant="ghost"><Play /></Button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
      </div>
    </Dialog>
  );
}
