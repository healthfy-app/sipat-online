import { MapPin, Pencil } from 'lucide-react';
import type { LastLetter, PlatformCompanyOverview, UnitPlace } from '@/api';
import { Button } from '@/components/ui/button';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { CompanyName } from '@/companies/CompanyName';
import type { City } from './cities';
import { ContactLines } from './ContactLines';
import { plural } from '@/lib/format';

/** A client in the list beside the map: one of its units or the company itself, with its city, its contact and its address. */
export function ClientRow({ company, unit, city, last, onPlace, onWrite }: {
  company: PlatformCompanyOverview; unit: UnitPlace | null; city: City | null; last?: LastLetter; onPlace: () => void; onWrite: () => void;
}) {
  return <li className="grid gap-1.5 py-3">
    <div className="flex min-w-0 items-center gap-3">
      <CompanyAvatar className="size-8 text-xs" logo={company.logoReference} name={company.name} />
      <span className="grid min-w-0 flex-1 gap-0.5">
        <CompanyName company={company} />
        <span className="truncate text-xs text-muted-foreground">
          {unit && <>Unidade <span data-no-translate>{unit.name}</span> · </>}{city && city.name !== unit?.name && <><span data-no-translate>{city.name}</span> · </>}{plural(company.employeeCount, 'pessoa', 'pessoas')}{company.plan ? ` · ${company.plan}` : ''}{company.isActive ? '' : ' · inativa'}
        </span>
      </span>
      {city
        ? <Button aria-label={`Mudar o lugar da ${company.name}${unit ? `, unidade ${unit.name}` : ''}`} onClick={onPlace} size="icon" title="Mudar cidade, contato e endereço" variant="ghost"><Pencil aria-hidden="true" /></Button>
        : <Button onClick={onPlace} size="sm" variant="outline"><MapPin aria-hidden="true" />Definir cidade</Button>}
    </div>
    {city && <div className="pl-11"><ContactLines address={unit ? unit.address : company.address} contact={unit?.contact ?? company.contact} last={last} name={company.name} onWrite={onWrite} /></div>}
  </li>;
}
