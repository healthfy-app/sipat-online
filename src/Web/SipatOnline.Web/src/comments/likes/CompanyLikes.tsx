import { ChevronDown, Heart } from 'lucide-react';
import { useState } from 'react';
import type { CompanyComments, VideoLikeCompany } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { cn } from '@/lib/utils';
import { cascade, lift } from '@/ui/motion';
import { plural, whole } from '@/lib/format';
import { heartRed } from '@/comments/commentStyles';

const FIRST = 12;

/** Every company with its likes since the beginning, the ones with none too; choosing one narrows the page to it. */
export function CompanyLikes({ companies, likes, onChoose }: { companies: CompanyComments[]; likes: VideoLikeCompany[]; onChoose: (companyId: string) => void }) {
  const [everyone, setEveryone] = useState(false);
  const counts = new Map(likes.map(item => [item.id, item.likes]));
  const rows = companies.map(company => ({ id: company.id, name: company.name, likes: counts.get(company.id) ?? 0 }))
    .sort((a, b) => b.likes - a.likes || a.name.localeCompare(b.name, 'pt-BR'));
  const top = Math.max(1, ...rows.map(row => row.likes));
  const shown = everyone ? rows : rows.slice(0, FIRST);
  return <section aria-labelledby="likes-companies" className="grid gap-3">
    <h2 className="m-0 text-base font-semibold" id="likes-companies">Curtidas por empresa <span className="font-normal text-muted-foreground">· desde o início</span></h2>
    <ul className={cn('m-0 grid list-none gap-3 p-0 sm:grid-cols-2 xl:grid-cols-3', cascade)}>
      {shown.map(row => <li key={row.id}>
        <button aria-label={`Ver só a ${row.name}: ${plural(row.likes, 'curtida', 'curtidas')}`} className={cn('m-0 flex w-full cursor-pointer items-center gap-3 rounded-lg border-0 bg-card p-3 text-left shadow-card focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', lift)}
          onClick={() => onChoose(row.id)} type="button">
          <CompanyAvatar name={row.name} />
          <span className="grid min-w-0 flex-1 gap-1.5">
            <strong className="truncate text-sm font-semibold text-foreground" data-no-translate="name" title={row.name}>{row.name}</strong>
            <span aria-hidden="true" className="block h-1.5 overflow-hidden rounded-full bg-muted"><span className="block h-full rounded-full bg-heart" style={{ width: `${row.likes / top * 100}%` }} /></span>
          </span>
          <span className={cn('flex items-center gap-1 text-base font-semibold tabular-nums', row.likes === 0 && 'text-muted-foreground')}><Heart aria-hidden="true" className="size-4" fill={row.likes ? heartRed : 'none'} stroke={row.likes ? heartRed : 'currentColor'} />{whole(row.likes)}</span>
        </button>
      </li>)}
    </ul>
    {rows.length > FIRST && <button aria-expanded={everyone} className="m-0 inline-flex w-max cursor-pointer items-center gap-1.5 rounded-md border-0 bg-transparent px-1 py-1 text-[0.8125rem] font-medium text-muted-foreground hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
      onClick={() => setEveryone(!everyone)} type="button">
      <ChevronDown aria-hidden="true" className={cn('size-4 transition-transform duration-200', everyone && 'rotate-180')} />{everyone ? 'Mostrar menos' : `Ver todas as ${whole(rows.length)} empresas`}
    </button>}
  </section>;
}
