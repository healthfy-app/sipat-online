import { ArrowLeft } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Hero } from '@/components/ui/hero';
import { saveFile } from '@/lib/saveFile';
import AudienceRow from '@/trainings/audience/AudienceRow';
import { periodLabel } from '@/trainings/trainingFormat';
import HeroActions from './HeroActions';
import HeroSummary from './HeroSummary';
import TrainingDates from './TrainingDates';
import type { BuilderFacts } from '@/sipatBuilder/builderFacts';
import { planToCsv } from '@/sipatBuilder/csv';
import type { Catalog } from '@/sipatBuilder/model';
import type { SipatBuilder } from '@/sipatBuilder/useSipatBuilder';
import { slug } from '@/lib/fileName';

function download(name: string, text: string) {
  saveFile(new Blob([text], { type: 'text/csv;charset=utf-8' }), name);
}

/** The top of the board: the way back, who it is for, what is done with it, its name and its dates. */
export default function BuilderHero({ builder, facts, catalog }: { builder: SipatBuilder; facts: BuilderFacts; catalog: Catalog }) {
  const { basePath, addressSaysAudience, unitScope, ask, readOnly, explain, state, capabilities, mode, totals, dates, issues, checkIssues, edits, ready,
    store, canAutoSave, rename, actions, setCopying, setConfirmingLaunch, setConfirmingEnd, setPreviewing, setUsing } = builder;
  const { sipat, stage, name, days, dirty, busy, doing, undelivered, autoSave, showIssues, opensByDay, setLimit, setOpensByDay, setNotice } = state;
  const { held, fixed, watched, cancelled } = mode;
  const { canCopy, emptyDraft, canRename, label } = facts;
  const { firstDate, lastDate } = dates;
  const exportCsv = () => download(`${slug(name) || 'sipat'}.csv`, planToCsv(days, catalog));

  return (
    <Hero className="short:gap-y-1 short:py-2 max-[760px]:gap-4 max-[760px]:px-4 max-[760px]:pt-3 max-[760px]:pb-4">
      {/* two rows on the computer, so the days start high on a notebook: where it is and what is done with it, then its name and its dates */}
      <div className="flex w-full flex-wrap items-center justify-between gap-x-6 gap-y-2 max-[760px]:contents">
        <div className="flex min-w-0 flex-wrap items-center gap-x-5 gap-y-1 max-[760px]:w-full">
          <Link className="group m-0 inline-flex flex-none items-center gap-[0.4rem] text-[0.875rem] font-semibold text-ink-soft no-underline hover:text-forest max-[760px]:min-h-11" to={basePath}><ArrowLeft aria-hidden="true" className="size-4 transition-transform duration-200 ease-[ease] group-hover:-translate-x-[3px]" /> Todos os treinamentos</Link>
          {/* who it is for: the whole company, or the units and sectors marked */}
          {stage === 'grid' && sipat && !cancelled && <AudienceRow canEdit={!watched} company={watched} onLocked={held && !watched ? () => ask('audience') : undefined} openAtStart={addressSaysAudience} sipatId={sipat.id} whole={!unitScope.mine} />}
        </div>
        {stage === 'grid' && <HeroActions ask={ask} busy={busy} canCopy={canCopy} dirty={dirty} doing={doing} emptyDraft={emptyDraft} explain={explain} hasSipat={!!sipat} mode={mode}
          noDays={days.length === 0} onCopy={() => setCopying(true)} onCover={() => actions.coverPicker.current?.click()} onEdit={() => void actions.editWeek()} onEnd={() => setConfirmingEnd(true)}
          onExport={exportCsv} onMakeMine={() => void actions.makeMine()} onPreview={() => setPreviewing(true)} onPublish={() => { if (checkIssues()) setConfirmingLaunch(true); }}
          onSave={() => void store()} onShare={() => void actions.share()} onUse={() => setUsing(true)} readOnly={readOnly} ready={!!ready} units={unitScope.units.length} />}
      </div>
      <div className="flex w-full flex-wrap items-center justify-between gap-x-6 gap-y-3 short:gap-x-2">
      <HeroSummary ask={ask} autoSave={autoSave} canAutoSave={canAutoSave} canRename={canRename} capabilities={capabilities} days={days.length} dirty={dirty} label={label} mode={mode}
        name={name} nameMissing={showIssues && !!issues.name} onRename={rename} ready={!!ready} stage={stage} totals={totals} undelivered={undelivered} />
      {stage === 'grid' && <TrainingDates busy={busy} days={days} editable={!fixed && !watched} firstDate={firstDate} lastDate={lastDate} limit={dates.shownLimit}
        onChangeLocked={watched ? undefined : () => ask('stage')} onLimit={value => { setLimit(value); edits.touch(); }} onOpensByDay={value => { setOpensByDay(value); edits.touch(); setNotice(''); }}
        onStart={edits.moveStart} opensByDay={opensByDay} period={sipat && firstDate ? periodLabel(sipat.startsAt, sipat.endsAt) : null} />}
      </div>
    </Hero>
  );
}
