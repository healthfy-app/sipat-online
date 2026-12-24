import { useState } from 'react';
import { unplacedName, type UnitScope } from '@/trainings/audience/unitScope';
import type { CompanyExcelReportInput } from './companyExcelReport';
import type { DashboardData } from '@/dashboard/useDashboardNumbers';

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
        ...company, ...data, audience: audienceText(),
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
