import { FileSpreadsheet } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Button, buttonVariants } from '@/components/ui/button';
import { PageHeader } from '@/components/ui/page';
import type { UnitScope } from '@/trainings/audience/unitScope';

/** The title of the page, saying whose progress it is, with reading again and the spreadsheet. */
export default function DashboardHeader({ unitScope, loading, canExport, exporting, onRefresh, onExport }: {
  unitScope: UnitScope; loading: boolean; canExport: boolean; exporting: boolean; onRefresh: () => void; onExport: () => void;
}) {
  return (
    <PageHeader
      actions={(
        <>
          <Button disabled={loading} onClick={onRefresh} variant="outline">Atualizar</Button>
          <Button disabled={loading || !canExport || exporting} onClick={onExport} variant="outline">
            <FileSpreadsheet />
            {exporting ? 'Gerando Excel...' : 'Baixar relatório Excel'}
          </Button>
          <Link className={buttonVariants()} to="/admin/learning">Ver colaboradores</Link>
        </>
      )}
      description={unitScope.mine ? `Acompanhe o progresso de quem é ${unitScope.units.length === 1 ? 'da sua unidade' : 'das suas unidades'} em cada treinamento.` : 'Acompanhe o progresso dos colaboradores em cada treinamento da sua empresa.'}
      eyebrow={unitScope.mine ? (unitScope.units.length > 1 ? 'GESTÃO DAS UNIDADES' : 'GESTÃO DA UNIDADE') : 'GESTÃO DA EMPRESA'}
      title="Visão geral"
    />
  );
}
