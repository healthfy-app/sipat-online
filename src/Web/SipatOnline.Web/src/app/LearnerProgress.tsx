import type { LearningSummary } from '@/learning/LearningPage';
import { countOf } from '../learning/trainings';

const radius = 22;
const around = 2 * Math.PI * radius;

/** How far the person is, at the foot of their menu; the phone's strip has no room for it. */
export function LearnerProgress({ summary }: { summary: LearningSummary }) {
  return (
    <div className="mt-auto flex items-center gap-3.5 max-[901px]:ml-auto max-[861px]:hidden">
      <svg aria-hidden="true" className="size-14 flex-[0_0_3.5rem]" viewBox="0 0 56 56">
        <circle className="fill-none stroke-border [stroke-width:6]" cx="28" cy="28" r={radius} />
        <circle
          className="origin-center fill-none stroke-action [stroke-linecap:round] [stroke-width:6] [transform:rotate(-90deg)] [transition:stroke-dashoffset_300ms_ease]"
          cx="28" cy="28" r={radius}
          strokeDasharray={around}
          strokeDashoffset={around * (1 - summary.percentage / 100)}
        />
        {summary.percentage === 100 && (
          <text className="fill-forest text-[1rem] font-extrabold" dominantBaseline="central" textAnchor="middle" x="28" y="28">
            ✓
          </text>
        )}
      </svg>
      <div>
        <strong className="block text-[0.9rem] text-forest">{summary.percentage}% concluído</strong>
        <span className="block text-[0.8rem] text-muted-foreground">{summary.completed} de {countOf(summary.total, summary.word)}</span>
      </div>
    </div>
  );
}
