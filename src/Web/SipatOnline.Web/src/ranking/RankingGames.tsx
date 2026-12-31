import { ChevronDown, Star, ThumbsDown, ThumbsUp, Trophy } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import type { GameMetric } from '@/api';
import { Badge } from '@/components/ui/badge';
import { EmptyState } from '@/components/ui/page';
import { gameTypeOptions } from '@/games/gamificationGames';
import LoadingState from '@/components/LoadingState';
import { ErrorNote } from '@/components/ui/note';
import { DrillNumber } from '@/drill/DrillNumber';
import { openRow, rowName } from '@/drill/openRow';
import { cn } from '@/lib/utils';
import RankingQuestion from './RankingQuestion';
import { percent } from './companyRankingText';
import { plural, whole } from '@/lib/format';

/** How each game went, one line each: how many played opens who they are, and the rest of the line its questions. */
export default function Games({ games, down, load, onPlayers }: { games: GameMetric[] | null; down: string; load: () => void; onPlayers: (gameId: string) => void }) {
  const [open, setOpen] = useState<string | null>(null);
  if (!games) return down ? <ErrorNote retry={load}>{down}</ErrorNote> : <LoadingState>Carregando os jogos...</LoadingState>;
  if (games.length === 0) return <EmptyState description="Quando os participantes concluírem jogos, aparece aqui como cada jogo e cada pergunta foi." title="Nenhum jogo concluído ainda" />;
  return <ul className="m-0 grid list-none gap-3 p-0">
    {games.map(game => <Game expanded={open === game.id} game={game} key={game.id} onPlayers={() => onPlayers(game.id)} onToggle={() => setOpen(open === game.id ? null : game.id)} />)}
  </ul>;
}

function Game({ game, expanded, onToggle, onPlayers }: { game: GameMetric; expanded: boolean; onToggle: () => void; onPlayers: () => void }) {
  const asks = game.questions.length > 0;
  const voted = game.likes + game.dislikes;
  const asked = game.questions.filter(question => question.answered > 0);
  const right = asked.length ? Math.round(asked.reduce((sum, question) => sum + percent(question.correct, question.answered), 0) / asked.length) : null;
  const title = <strong className="font-semibold [overflow-wrap:anywhere]" data-no-translate>{game.title}</strong>;
  return <li className="overflow-hidden rounded-lg bg-card shadow-card">
    <div className={cn('flex flex-wrap items-center gap-x-5 gap-y-2 px-5 py-4 transition-colors', asks && 'cursor-pointer hover:bg-muted/60')} onClick={asks ? event => openRow(event, onToggle) : undefined}>
      <div className="grid min-w-0 flex-[1_1_16rem] gap-1">
        <div className="flex min-w-0 flex-wrap items-center gap-2 text-[0.9375rem] text-foreground">
          {asks ? <button aria-expanded={expanded} className={cn(rowName, 'w-auto')} onClick={onToggle} type="button">{title}</button> : title}
          {game.countsForRanking && <Badge variant="warning"><Trophy aria-hidden="true" />Vale para o ranking</Badge>}
        </div>
        <span className="text-[0.8125rem] text-muted-foreground">
          {gameTypeOptions.find(option => option.value === game.gameType)?.label ?? 'Jogo'} · <DrillNumber onOpen={onPlayers} value={game.players}>{plural(game.players, 'pessoa jogou', 'pessoas jogaram')}</DrillNumber>
        </span>
      </div>
      <Figure label="Estrelas"><Star aria-hidden="true" className="size-4 text-gold-193" fill="currentColor" />{game.averageStars.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })}</Figure>
      <Figure label="Pontos">{whole(game.averagePoints)}</Figure>
      <Figure label="Acertos">{right === null ? '—' : `${right}%`}</Figure>
      <Figure label={voted ? `${plural(voted, 'opinião', 'opiniões')}` : 'Sem opiniões'}>
        <ThumbsUp aria-hidden="true" className="size-4 text-success" />{voted ? `${percent(game.likes, voted)}%` : '—'}
        {game.dislikes > 0 && <span className="ml-1 inline-flex items-center gap-1 text-[0.8125rem] font-medium text-muted-foreground"><ThumbsDown aria-hidden="true" className="size-3.5" />{game.dislikes}</span>}
      </Figure>
      {asks && <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />}
    </div>
    {expanded && <ol className="m-0 grid list-none gap-4 border-t border-border bg-muted/40 p-5">
      {game.questions.map(question => <RankingQuestion key={question.index} question={question} />)}
    </ol>}
  </li>;
}

function Figure({ label, children }: { label: string; children: ReactNode }) {
  return <span className="grid min-w-20 gap-0.5">
    <span className="flex items-center gap-1 text-base font-semibold tabular-nums text-foreground">{children}</span>
    <span className="text-xs text-muted-foreground">{label}</span>
  </span>;
}
