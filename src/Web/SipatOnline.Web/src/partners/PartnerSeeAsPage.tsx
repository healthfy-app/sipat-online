import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import { listPartners, type PartnerOverview } from './api';
import PartnerHomePage from './PartnerHomePage';

/**
 * The operation seeing a partner's panel as the partner does: everything it shows, and no way into its companies from
 * here (the operation goes into them by its own list).
 */
export default function PartnerSeeAsPage() {
  const { partnerId = '' } = useParams();
  const [partner, setPartner] = useState<PartnerOverview | null>(null);
  useEffect(() => { listPartners().then(list => setPartner(list.find(item => item.id === partnerId) ?? null), () => undefined); }, [partnerId]);
  return (
    <div className="grid gap-4">
      <aside aria-label="Vendo como o parceiro" className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-warning-soft px-4 py-3 text-sm text-warning" role="status">
        <span><strong>Vendo como {partner?.name ?? 'o parceiro'}</strong> · Só leitura: o painel como os gestores dele veem.</span>
        <Button asChild size="sm" variant="outline"><Link to="/platform/parceiros">Voltar aos parceiros</Link></Button>
      </aside>
      <PartnerHomePage logo={partner?.logoReference} seeAs={partnerId} />
    </div>
  );
}
