import { Link } from 'react-router-dom';
import type { CompanyCertificate } from '../api';
import { buttonVariants } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import type { ParticipantRow } from './companyDashboardData';
import DashboardPanel from './DashboardPanel';
import { pluralize } from './dashboardText';
import { ParticipantsTable } from './ParticipantsTable';

/** Everyone who receives the training. */
export default function PeoplePanel({ people, outside, title, rows, certificates, onOpen }: {
  people: number; outside: number; title: string; rows: ParticipantRow[]; certificates: Map<string, CompanyCertificate[]> | undefined;
  onOpen: (personId: string) => void;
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
        <ParticipantsTable certificates={certificates} onOpen={onOpen} rows={rows} />
      )}
    </DashboardPanel>
  );
}
