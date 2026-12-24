import type { GameMetric } from '@/api';
import { cn } from '@/lib/utils';
import { percent } from './companyRankingText';
import { whole } from '@/lib/format';

export default function RankingQuestion({ question }: { question: GameMetric['questions'][number] }) {
  const rate = percent(question.correct, question.answered);
  const tone = question.answered === 0 ? 'text-muted-foreground' : rate >= 80 ? 'text-success' : rate >= 50 ? 'text-warning' : 'text-destructive';
  return <li className="grid gap-2.5 rounded-lg bg-card p-4 shadow-card">
    <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-1">
      <p className="m-0 min-w-0 flex-[1_1_18rem] text-sm font-semibold text-foreground [overflow-wrap:anywhere]">{question.index + 1}. <span data-no-translate>{question.text}</span></p>
      <p className={cn('m-0 text-sm font-semibold tabular-nums', tone)}>
        {question.answered === 0 ? 'Ninguém respondeu ainda' : `${rate}% acertaram de primeira (${whole(question.correct)} de ${whole(question.answered)})`}
      </p>
    </div>
    <ul className="m-0 grid list-none gap-1.5 p-0">
      {question.options.map((option, index) => {
        const share = percent(option.count, question.answered);
        return <li className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-3 gap-y-1 text-[0.8125rem]" key={index}>
          <span className={cn('min-w-0 [overflow-wrap:anywhere]', option.correct ? 'font-semibold text-success' : 'text-muted-foreground')}>
            <span data-no-translate>{option.text}</span>{option.correct && ' (correta)'}
          </span>
          <span className="tabular-nums text-muted-foreground">{whole(option.count)} · {share}%</span>
          <span aria-hidden="true" className="col-span-2 h-1.5 overflow-hidden rounded-full bg-muted">
            <span className={cn('block h-full rounded-full transition-[width] duration-700 ease-out', option.correct ? 'bg-success' : 'bg-moss-188')} style={{ width: `${share}%` }} />
          </span>
        </li>;
      })}
    </ul>
  </li>;
}
