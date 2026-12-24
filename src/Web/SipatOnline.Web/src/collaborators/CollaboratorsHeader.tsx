import { Lock, UserPlus } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { PageHeader } from '@/components/ui/page';

/** The title of the list, with the report to download and the way to add people. */
export function CollaboratorsHeader({ mine, readOnly, reportEmpty, onReport, onAdd }: {
  /** Whoever looks takes care of their units only. */
  mine: boolean;
  readOnly: boolean; reportEmpty: boolean; onReport: () => void; onAdd: () => void;
}) {
  return <PageHeader
    actions={<>
      <Button disabled={reportEmpty} onClick={onReport} variant="outline">Baixar relatório (CSV)</Button>
      <Button onClick={onAdd} variant={readOnly ? 'outline' : 'default'}>{readOnly ? <Lock /> : <UserPlus />} Adicionar colaboradores</Button>
    </>}
    description={mine ? 'As pessoas da sua unidade e até onde cada uma chegou em cada treinamento.' : 'Todos os colaboradores da empresa e até onde cada um chegou em cada treinamento.'}
    eyebrow={mine ? 'Gestão da unidade' : 'Gestão da empresa'}
    title="Colaboradores"
  />;
}
