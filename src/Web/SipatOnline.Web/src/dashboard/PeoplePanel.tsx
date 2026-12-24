import { Link } from 'react-router-dom';
import type { CompanyCertificate } from '../api';
import { Button, buttonVariants } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import type { ParticipantRow } from './companyDashboardData';
import DashboardPanel from './DashboardPanel';
import { pluralize } from './dashboardText';
import { ParticipantsTable } from './ParticipantsTable';

/** The list of who receives the training, whole or only who the filter chose. */
export default function PeoplePanel({ people, outside, title, rows, certificates, filter, onClear }: {
  people: number; outside: number; title: string; rows: ParticipantRow[]; certificates: Map<string, CompanyCertificate[]> | undefined;
  filter: { key: string; label: string; people: ReadonlySet<string> } | null; onClear: () => void;
}) {
  return (
    <DashboardPanel count={pluralize(people, 'colaborador', 'colaboradores')} id="company-participants-title" title={title}>
      {people === 0 && outside > 0 ? (
        <EmptyState
          action={<Link className={buttonVariants({ variant: 'outline' })} to="/admin/learning">Ver os colaboradores</Link>}
          description="Quem receber um treinamento publicado aparece aqui, com o andamento de cada um."
          title="Ninguém recebe um treinamento ainda"
        />
      ) : people === 0 ? (
        <EmptyState
          action={<Link className={buttonVariants({ variant: 'outline' })} to="/admin/learning">Adicionar colaboradores</Link>}
          description="Cadastre ou importe os colaboradores para acompanhar o progresso."
          title="Ainda não há colaboradores"
        />
      ) : (
        <>
          {filter && <p className="m-0 flex flex-wrap items-center gap-3 rounded-md bg-muted px-3 py-2 text-sm" role="status">
            <span className="inline-flex flex-wrap gap-1"><span>Mostrando só:</span><strong className="font-semibold">{filter.label}</strong></span>
            <Button onClick={onClear} size="sm" variant="outline">Ver todos</Button>
          </p>}
          <ParticipantsTable certificates={certificates} key={filter?.key ?? 'all'}
            rows={filter ? rows.filter(row => filter.people.has(row.id)) : rows} />
        </>
      )}
    </DashboardPanel>
  );
}
