import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import type { LearningParticipantProgress } from '@/api';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import UnplacedNotice from '@/collaborators/UnplacedNotice';
import FirstCoordinationCard from '@/coordination/FirstCoordinationCard';
import { personStep } from '@/collaborators/person/personStep';
import { useDrill } from '@/drill/useDrill';
import DashboardHeader from './DashboardHeader';
import OverviewDrill from './drill/OverviewDrill';
import IndicatorCards from './IndicatorCards';
import PeoplePanel from './PeoplePanel';
import PresenceSection from './PresenceSection';
import ProgressSection from './ProgressSection';
import { stripOf } from './stripOf';
import TrainingStrip from './TrainingStrip';
import UnitSection from './units/UnitSection';
import { useCompanyOverview } from './useCompanyOverview';
import { useDashboardNumbers } from './useDashboardNumbers';
import { useExcelExport } from './excel/useExcelExport';
import { useTrainingAudiences } from './useTrainingAudiences';
import DrawBanner from '@/draws/DrawBanner';
import { useDrawMoment } from '@/draws/useDrawMoment';
import LoadingState from '@/components/LoadingState';
import PlanStrip from '@/plans/PlanStrip';
import { TrainingSelect } from '@/trainings/TrainingSelect';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { useTrainingFilter } from '@/trainings/useTrainingFilter';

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
  const { data, certificatesByPerson, byTraining, standing, watched, pace, unitRows, groups } = useDashboardNumbers(read, training, unitScope);
  const drill = useDrill();
  const openGroup = (key: string) => drill.open({ kind: key });
  const { audienceOf, audience, audienceText } = useTrainingAudiences(registry, unitScope, training.current?.id);
  const { moment: draw } = useDrawMoment();
  const { exportState, exportExcel } = useExcelExport(data, { companyName, brandColor, placement, audienceText, trainingName: training.selected?.title, unitScope });

  const afterPlacing = async (message: string) => { setNotice(message); await placedPeople(); };

  const people = data?.overview.participantCount ?? 0;
  const strip = stripOf({ data, unit: unitScope.unit, standing, current: training.current, watched });

  return (
    <PageContent>
      <Page>
        <DashboardHeader canExport={!!data} exporting={exportState.busy} loading={isLoading} onExport={() => void exportExcel()} onRefresh={() => void refresh()} unitScope={unitScope} />
        <DrawBanner moment={draw} part="card" />
        {/* the training on screen in one line: which, for whom, where it is today, and the draw's mark */}
        <TrainingSelect audience={audience} onChange={training.setSelectedId} trainings={training.trainings} value={training.selectedId}>
          {!isLoading && strip.length > 0 && <TrainingStrip draw={draw} onOpen={openGroup} parts={strip} unitFirst={!!unitScope.unit} />}
        </TrainingSelect>

        <DoneNote>{notice}</DoneNote>
        {exportState.message && (
          <p aria-live="polite" className="m-0 text-sm text-muted-foreground" role="status">{exportState.message}</p>
        )}
        <ErrorNote retry={refresh}>{error}</ErrorNote>

        {personId && <FirstCoordinationCard personId={personId} />}
        <UnplacedNotice onPlaced={afterPlacing} onSee={() => navigate('/admin/learning')} />
        <PlanStrip />

        {isLoading ? (
          <LoadingState>Carregando o progresso...</LoadingState>
        ) : data && (
          <>
            <IndicatorCards groups={groups} onOpen={openGroup} people={people} standing={standing} />

            {standing && people > 0 && <PresenceSection onOpen={openGroup} people={people} standing={standing} />}

            <UnitSection coordinators={coordinators} onError={setError} onOpen={openGroup} onPlaced={afterPlacing} standing={standing} unitRows={unitRows} />

            <ProgressSection audienceOf={audienceOf} byTraining={byTraining} onOpen={openGroup} onOpenTraining={training.setSelectedId}
              pace={pace} participation={data.participation} people={people} steps={standing?.steps ?? []}
              trainingId={training.selectedId} trainings={training.trainings} />

            <PeoplePanel certificates={certificatesByPerson} onOpen={id => drill.open(personStep(id))} outside={data.outside.length} people={people}
              rows={data.rows} title={unitScope.mine ? 'Colaboradores' : `Colaboradores da ${companyName}`} />

            <OverviewDrill drill={drill} groups={groups} outside={data.outside} placement={place === null ? placement : undefined} rows={data.rows} trainingId={training.selectedId} />
          </>
        )}
      </Page>
    </PageContent>
  );
}
