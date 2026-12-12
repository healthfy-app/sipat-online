import { Link } from 'react-router-dom';
import type { CompanyComments } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Badge } from '@/components/ui/badge';
import { buttonVariants } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { commentTime } from './commentText';

const waitingIn = (company: CompanyComments) => company.questions + company.reported;

/** What waits for someone, in yellow; nothing waiting is a quiet zero. */
function Waiting({ count }: { count: number }) {
  return count > 0 ? <Badge className="tabular-nums" variant="warning">{count.toLocaleString('pt-BR')}</Badge> : <span className="text-muted-foreground">0</span>;
}

/** Every company with its comments in numbers, the ones with something waiting first; reading and answering is inside each one. */
export function CompanyCommentsList({ companies }: { companies: CompanyComments[] }) {
  if (companies.length === 0) return <EmptyState title="Nenhuma empresa cadastrada" />;
  const sorted = [...companies].sort((a, b) => waitingIn(b) - waitingIn(a) || b.comments - a.comments || a.name.localeCompare(b.name, 'pt-BR'));
  return <div className="ops-table"><Table aria-label="Comentários por empresa">
    <TableHeader><TableRow>
      <TableHead scope="col">Empresa</TableHead>
      <TableHead className="text-right" scope="col">Sem resposta</TableHead>
      <TableHead className="text-right" scope="col">Denunciados</TableHead>
      <TableHead className="text-right max-md:hidden" scope="col">Comentários</TableHead>
      <TableHead className="max-lg:hidden" scope="col">Último</TableHead>
      <TableHead scope="col"><span className="sr-only">Abrir</span></TableHead>
    </TableRow></TableHeader>
    <TableBody>{sorted.map(company => <TableRow key={company.id}>
      <TableCell><span className="flex min-w-0 items-center gap-3">
        <CompanyAvatar className="max-sm:hidden" name={company.name} />
        <span className="grid justify-items-start gap-1">
          <strong className="font-medium wrap-anywhere">{company.name}</strong>
          {!company.isActive ? <Badge variant="neutral">Inativa</Badge> : !company.enabled && <Badge variant="neutral">Comentários desligados</Badge>}
        </span>
      </span></TableCell>
      <TableCell className="text-right tabular-nums"><Waiting count={company.questions} /></TableCell>
      <TableCell className="text-right tabular-nums"><Waiting count={company.reported} /></TableCell>
      <TableCell className="text-right tabular-nums max-md:hidden">{company.comments.toLocaleString('pt-BR')}</TableCell>
      <TableCell className="whitespace-nowrap text-muted-foreground max-lg:hidden">{company.lastAt ? commentTime(company.lastAt) : '—'}</TableCell>
      <TableCell className="text-right">{company.isActive && <Link aria-label={`Abrir os comentários da ${company.name}`} className={buttonVariants({ size: 'sm', variant: 'outline' })} to={`/platform/companies/${company.id}/comentarios`}>Abrir</Link>}</TableCell>
    </TableRow>)}</TableBody>
  </Table></div>;
}
