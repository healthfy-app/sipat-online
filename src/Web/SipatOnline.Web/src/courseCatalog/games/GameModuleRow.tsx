import { Building2 } from 'lucide-react';
import type { GameModule, LibraryGameMetric } from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { gameTypeLabel } from '@/courseEditor/courseTrack';
import { DrillText } from '@/drill/DrillNumber';
import type { DrillStep } from '@/drill/drillSteps';
import { levelLabel, levelOf } from '@/games/difficulty';
import { playedStep, usedStep } from './drill/gameSteps';
import GameMetricLine from './GameMetricLine';
import GameRowActions, { type GameRowHandlers } from './GameRowActions';
import { GameTypeIcon } from './GameTypeGrid';

/** One game of the list: what it is, how it goes with the participants and what can be done with it. */
export default function GameModuleRow({ module, metric, owner, subjects, showType, canChange: changeable, busy, onEdit, onTest, onDelete, onDuplicate, onVersion, onRemake, onToggleRanking, onOpen }: GameRowHandlers & {
  module: GameModule; metric: LibraryGameMetric | undefined; owner: string | null | undefined;
  /** The names of the assuntos it is filed under. */
  subjects: string;
  showType: boolean; canChange: boolean; busy: boolean;
  onOpen?: (step: DrillStep) => void;
}) {
  const detail = [
    showType ? gameTypeLabel(module) : '',
    levelLabel(levelOf(module)),
    module.questions.length > 0 ? pluralize(module.questions.length, 'pergunta', 'perguntas') : '',
  ].filter(Boolean).join(' · ');
  const used = module.usageCount === 0 ? 'não usado em treinamentos' : `usado ${module.usageCount}×`;
  return (
    <li
      // rows far from the screen are not laid out or painted until they come near
      className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3.5 border-b border-border px-4 py-3 transition-colors [contain-intrinsic-size:auto_4rem] [content-visibility:auto] last:border-0 hover:bg-muted/60 max-sm:grid-cols-[auto_minmax(0,1fr)]"
    >
      <GameTypeIcon type={module.gameType} />
      <div className="grid min-w-0 gap-0.5">
        <strong className="flex min-w-0 items-center gap-2 text-[0.9375rem] font-semibold">
          <span className="truncate" data-no-translate>{module.title}</span>
          {owner && <span className="inline-flex shrink-0 items-center gap-1 rounded-[0.3125rem] bg-accent px-1.5 text-[0.6875rem] font-bold text-primary"><Building2 aria-hidden="true" className="size-3" /><span data-no-translate>{owner}</span></span>}
        </strong>
        <span className="truncate text-[0.8125rem] text-muted-foreground" title={[detail, used, subjects].filter(Boolean).join(' · ')}>
          {detail} · {onOpen && module.usageCount > 0 ? <DrillText onOpen={() => onOpen(usedStep(module.id))} says="Ver em quais treinamentos">{used}</DrillText> : used}
          {subjects && <> · <span data-no-translate>{subjects}</span></>}
        </span>
        {metric && metric.players > 0 && <GameMetricLine metric={metric} onPlayers={onOpen && (() => onOpen(playedStep(module.id)))} />}
      </div>
      <GameRowActions busy={busy} changeable={changeable} module={module} onDelete={onDelete} onDuplicate={onDuplicate} onEdit={onEdit} onRemake={onRemake} onTest={onTest} onToggleRanking={onToggleRanking} onVersion={onVersion} />
    </li>
  );
}
