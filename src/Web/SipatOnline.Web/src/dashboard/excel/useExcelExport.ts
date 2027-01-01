import { useState } from 'react';
import { unplacedName, type UnitScope } from '@/trainings/audience/unitScope';
import type { CompanyExcelReportInput } from './companyExcelReport';
import type { DashboardData } from '@/dashboard/useDashboardNumbers';
import { getSipatCatalog, getSipatPlan, type LearningParticipantProgress } from '@/api';
import { trainingsOfRows } from '@/trainings/useTrainingFilter';
import { scheduleDays, type TrainingSchedule } from './schedule';

/** What the report is about, besides its numbers: whose it is and what it is of. */
interface About extends Pick<CompanyExcelReportInput, 'companyName' | 'brandColor' | 'placement'> {
  audienceText: () => string | undefined;
  trainingName: string | undefined;
  unitScope: UnitScope;
}

/** The spreadsheet of what is on screen. */
export function useExcelExport(data: DashboardData | null, { audienceText, trainingName, unitScope, ...company }: About) {
  const [exportState, setExportState] = useState<{ busy: boolean; message: string }>({ busy: false, message: '' });

  const exportExcel = async () => {
    if (!data) return;
    setExportState({ busy: true, message: '' });
    try {
      const { downloadCompanyExcelReport } = await import('./companyExcelReport');
      const fileName = await downloadCompanyExcelReport({
        ...company, ...data, outside: data.outside.length, audience: audienceText(), schedule: await readSchedule(data.participation),
        trainingTitle: [trainingName, unitScope.unplaced ? unplacedName : unitScope.unit?.name].filter(Boolean).join(' · ') || undefined,
      });
      setExportState({ busy: false, message: `Relatório ${fileName} baixado.` });
    } catch (exportError) {
      setExportState({
        busy: false,
        message: exportError instanceof Error ? `Não foi possível gerar o Excel: ${exportError.message}` : 'Não foi possível gerar o Excel.',
      });
    }
  };

  return { exportState, exportExcel };
}

/**
 * The days of the trainings the report is about, as they were planned. Who may not read the plan gets the report without
 * the tab: it is asked for at the click, and the numbers do not wait on it.
 */
async function readSchedule(participation: readonly LearningParticipantProgress[]): Promise<TrainingSchedule[] | undefined> {
  const trainings = trainingsOfRows(participation);
  if (trainings.length === 0) return undefined;
  try {
    const [content, plans] = await Promise.all([getSipatCatalog(), Promise.all(trainings.map(training => getSipatPlan(training.id)))]);
    return trainings.map((training, index) => ({
      trainingId: training.id, title: training.title, startsAt: training.startsAt, endsAt: training.endsAt, days: scheduleDays(plans[index], content),
    }));
  } catch {
    return undefined;
  }
}
