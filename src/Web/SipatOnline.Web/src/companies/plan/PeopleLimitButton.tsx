import { Users } from 'lucide-react';
import { useState } from 'react';
import type { PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import PeopleLimitDialog from './PeopleLimitDialog';
import { whole } from '@/lib/format';

/** How many of the places the company bought are taken, for the operator: it opens the window where the limit is changed. */
export default function PeopleLimitButton({ company, onChanged }: { company: PlatformCompanyOverview; onChanged: () => void }) {
  const [open, setOpen] = useState(false);
  const limit = company.maxPeople ?? null;
  const used = company.employeeCount;
  return <>
    <Button className={limit !== null && used >= limit ? 'border-warning/50 text-warning' : undefined} onClick={() => setOpen(true)} size="sm" variant="outline">
      <Users /> {limit === null ? 'Sem limite de pessoas' : `${whole(used)} de ${whole(limit)} pessoas`}
    </Button>
    {open && <PeopleLimitDialog company={company} onChanged={() => { setOpen(false); onChanged(); }} onClose={() => setOpen(false)} />}
  </>;
}
