import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import type { LearningParticipantProgress } from './api';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import UnplacedNotice from './collaborators/UnplacedNotice';
import FirstCoordinationCard from './coordination/FirstCoordinationCard';
import DashboardHeader from './dashboard/DashboardHeader';
import IndicatorCards from './dashboard/IndicatorCards';
import PeoplePanel from './dashboard/PeoplePanel';
import PresenceSection from './dashboard/PresenceSection';
import ProgressSection from './dashboard/ProgressSection';
import { stripOf } from './dashboard/stripOf';
import TrainingStrip from './dashboard/TrainingStrip';
import UnitSection from './dashboard/UnitSection';
import { useCompanyOverview } from './dashboard/useCompanyOverview';
import { useDashboardNumbers } from './dashboard/useDashboardNumbers';
import { useExcelExport } from './dashboard/useExcelExport';
import { useTrainingAudiences } from './dashboard/useTrainingAudiences';
import { usePeopleFilter } from './dashboard/usePeopleFilter';
import DrawBanner from './draws/DrawBanner';
import { useDrawMoment } from './draws/useDrawMoment';
import LoadingState from './LoadingState';
import PlanStrip from './plans/PlanStrip';
import { TrainingSelect } from './trainings/TrainingSelect';
import { useUnitScope } from './trainings/unitScope';
import { useTrainingFilter } from './trainings/useTrainingFilter';

const noRows: LearningParticipantProgress[] = [];

export default function TenantLearningDashboardPage({
  companyName = 'Empresa',
  brandColor,
  personId,
}: { companyName?: string; brandColor?: string; /** Who is looking: a coordinator's first time is theirs alone. */ personId?: string }) {
  // with a unit chosen at the top, every number is about its people (where each one is comes apart: without it, the whole company)
  const unitScope = useUnitScope();
  const { place } = unitScope;
  const read = useCompanyOverview(place);
  const { loaded, registry, placement, coordinators, isLoading, error, setError, refresh, placedPeople } = read;
  const training = useTrainingFilter(loaded?.participation ?? noRows);
  const navigate = useNavigate();
  const [notice, setNotice] = useState('');
  const { data, certificatesByPerson, byTraining, standing, watched, unitRows } = useDashboardNumbers(read, training, unitScope);
  const { audienceOf, audience, audienceText } = useTrainingAudiences(registry, unitScope, training.current?.id);
  const { moment: draw } = useDrawMoment();
  const { exportState, exportExcel } = useExcelExport(data, { companyName, brandColor, placement, audienceText, trainingName: training.selected?.title, unitScope });

  const afterPlacing = async (message: string) => { setNotice(message); await placedPeople(); };

  const overview = data?.overview;
  const { steps, filter, selected, peopleRef, chooseFilter, toggleFilter, clearFilter } = usePeopleFilter(standing, training.selectedId, place);
  const countOf = (status: string) => overview?.participantDistribution.find(item => item.status === status)?.count ?? 0;
  const people = overview?.participantCount ?? 0;
  const strip = stripOf({ data, unit: unitScope.unit, standing, current: training.current, watched });

  return (
    <PageContent>
      <Page>
        <DashboardHeader canExport={!!data} exporting={exportState.busy} loading={isLoading} onExport={() => void exportExcel()} onRefresh={() => void refresh()} unitScope={unitScope} />
        <DrawBanner moment={draw} part="card" />
        {/* the training on screen in one line: which, for whom, where it is today, and the draw's mark */}
        <TrainingSelect audience={audience} onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId}>
          {!isLoading && strip.length > 0 && <TrainingStrip draw={draw} parts={strip} unitFirst={!!unitScope.unit} />}
        </TrainingSelect>

        <DoneNote>{notice}</DoneNote>
        {exportState.message && (
          <p aria-live="polite" className="m-0 text-sm text-muted-foreground" role="status">{exportState.message}</p>
        )}
        {error && (
          <ErrorNote retry={refresh}>{error}</ErrorNote>
        )}

        {personId && <FirstCoordinationCard personId={personId} />}
        <UnplacedNotice onPlaced={afterPlacing} onSee={() => navigate('/admin/learning')} />
        <PlanStrip />

        {isLoading ? (
          <LoadingState>Carregando o progresso...</LoadingState>
        ) : data && overview && (
          <>
            <IndicatorCards countOf={countOf} oneTraining={!!training.current} onPending={() => toggleFilter('group:behind')}
              pendingPressed={selected === 'group:behind'} people={people} standing={standing} />

            {standing && people > 0 && <PresenceSection onSelect={toggleFilter} people={people} selected={selected} standing={standing} />}

            <UnitSection coordinators={coordinators} onError={setError} onPlaced={afterPlacing} standing={standing} unitRows={unitRows} />

            <ProgressSection audienceOf={audienceOf} byTraining={byTraining} onOpenTraining={training.setSelectedId} onSelectStep={chooseFilter}
              participation={data.participation} people={overview.participantCount} selected={selected} steps={steps}
              trainingId={training.selectedId} trainings={training.trainings} />

            <div className="grid min-w-0 scroll-mt-4" ref={peopleRef}>
            <PeoplePanel certificates={certificatesByPerson} filter={filter} onClear={clearFilter} outside={data.outside} people={overview.participantCount}
              rows={data.rows} title={unitScope.mine ? 'Colaboradores' : `Colaboradores da ${companyName}`} />
            </div>
          </>
        )}
      </Page>
    </PageContent>
  );
}
