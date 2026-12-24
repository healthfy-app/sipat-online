import { ChevronDown, Star, ThumbsDown, ThumbsUp, Trophy } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { getCompanyGameMetrics, type GameMetric, type Place } from '@/api';
import { Badge } from '@/components/ui/badge';
import { EmptyState } from '@/components/ui/page';
import { gameTypeOptions } from '@/gamificationGames';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import RankingQuestion from './RankingQuestion';
import { percent } from './companyRankingText';
import { plural, whole } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

export default function Games({ place, sectorId }: { place: Place; sectorId: string | null }) {
  const [games, setGames] = useState<GameMetric[] | null>(null);
  const [error, setError] = useState('');
  const [open, setOpen] = useState<string | null>(null);
  useEffect(() => {
    let current = true;
    setGames(null); setError('');
    getCompanyGameMetrics(place, sectorId).then(
      loaded => { if (current) setGames(loaded); },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar os jogos.')); });
    return () => { current = false; };
  }, [place, sectorId]);

  if (error) return <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>;
  if (!games) return <LoadingState>Carregando os jogos...</LoadingState>;
  if (games.length === 0) return <EmptyState description="Quando os participantes concluírem jogos, aparece aqui como cada jogo e cada pergunta foi." title="Nenhum jogo concluído ainda" />;
  return <ul className="m-0 grid list-none gap-3 p-0">
    {games.map(game => {
      const expanded = open === game.id;
      const voted = game.likes + game.dislikes;
      const asked = game.questions.filter(question => question.answered > 0);
      const right = asked.length ? Math.round(asked.reduce((sum, question) => sum + percent(question.correct, question.answered), 0) / asked.length) : null;
      return <li className="overflow-hidden rounded-lg bg-card shadow-card" key={game.id}>
        <button aria-expanded={expanded} className="m-0 flex w-full cursor-pointer flex-wrap items-center gap-x-5 gap-y-2 border-0 bg-transparent px-5 py-4 text-left transition-colors hover:bg-muted/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring"
          disabled={game.questions.length === 0} onClick={() => setOpen(expanded ? null : game.id)} type="button">
          <span className="grid min-w-0 flex-[1_1_16rem] gap-1">
            <strong className="flex min-w-0 flex-wrap items-center gap-2 text-[0.9375rem] font-semibold text-foreground">
              <span className="[overflow-wrap:anywhere]">{game.title}</span>
              {game.countsForRanking && <Badge variant="warning"><Trophy aria-hidden="true" />Vale para o ranking</Badge>}
            </strong>
            <span className="text-[0.8125rem] text-muted-foreground">
              {gameTypeOptions.find(option => option.value === game.gameType)?.label ?? 'Jogo'} · {plural(game.players, 'pessoa jogou', 'pessoas jogaram')}
            </span>
          </span>
          <Figure label="Estrelas"><Star aria-hidden="true" className="size-4 text-gold-193" fill="currentColor" />{game.averageStars.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })}</Figure>
          <Figure label="Pontos">{whole(game.averagePoints)}</Figure>
          <Figure label="Acertos">{right === null ? '—' : `${right}%`}</Figure>
          <Figure label={voted ? `${plural(voted, 'opinião', 'opiniões')}` : 'Sem opiniões'}>
            <ThumbsUp aria-hidden="true" className="size-4 text-success" />{voted ? `${percent(game.likes, voted)}%` : '—'}
            {game.dislikes > 0 && <span className="ml-1 inline-flex items-center gap-1 text-[0.8125rem] font-medium text-muted-foreground"><ThumbsDown aria-hidden="true" className="size-3.5" />{game.dislikes}</span>}
          </Figure>
          {game.questions.length > 0 && <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />}
        </button>
        {expanded && <ol className="m-0 grid list-none gap-4 border-t border-border bg-muted/40 p-5">
          {game.questions.map(question => <RankingQuestion key={question.index} question={question} />)}
        </ol>}
      </li>;
    })}
  </ul>;
}

function Figure({ label, children }: { label: string; children: ReactNode }) {
  return <span className="grid min-w-20 gap-0.5">
    <span className="flex items-center gap-1 text-base font-semibold tabular-nums text-foreground">{children}</span>
    <span className="text-xs text-muted-foreground">{label}</span>
  </span>;
}
