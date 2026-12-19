import { Check, Hourglass, X } from 'lucide-react';
import { useState } from 'react';
import { companyAddress } from '@/companies/CompanyAddress';
import { Button } from '@/components/ui/button';
import { cnpjText } from '@/finance/format';
import type { PartnerOverview } from './api';

const day = (iso: string) => new Date(iso).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric' });

/**
 * Who asked on the site to be a partner and waits for the operation's answer: one card each, with who asked and how to
 * reach them, and the two answers. Approved, the partner's portal opens and its manager is told by e-mail; refused, it
 * stays turned off and leaves this list.
 */
export default function PartnerRequests({ waiting, onDecide }: { waiting: PartnerOverview[]; onDecide: (partner: PartnerOverview, approve: boolean) => Promise<void> }) {
  const [busy, setBusy] = useState<string | null>(null);
  const decide = async (partner: PartnerOverview, approve: boolean) => {
    if (!approve && !window.confirm(`Recusar o pedido da ${partner.name}? O portal dela continua fechado.`)) return;
    setBusy(partner.id);
    try { await onDecide(partner, approve); } finally { setBusy(null); }
  };
  return (
    <section aria-label="Pedidos de parceria" className="grid gap-3 rounded-2xl border border-warning/30 bg-warning-soft/60 p-5 max-sm:p-4">
      <div className="flex items-center gap-2.5">
        <span className="grid size-8 place-items-center rounded-full bg-warning text-white"><Hourglass aria-hidden="true" className="size-4" /></span>
        <h2 className="m-0 text-base font-semibold tracking-tight">{waiting.length === 1 ? '1 pedido de parceria esperando a sua aprovação' : `${waiting.length} pedidos de parceria esperando a sua aprovação`}</h2>
      </div>
      {waiting.map(partner => (
        <article aria-label={`Pedido da ${partner.name}`} className="flex flex-wrap items-center gap-x-6 gap-y-3 rounded-xl bg-card p-4 shadow-card" key={partner.id}>
          <div className="grid min-w-0 flex-[1_1_16rem] gap-0.5">
            <h3 className="m-0 truncate text-base font-semibold tracking-tight">{partner.name}</h3>
            <p className="m-0 truncate text-sm text-muted-foreground">
              {companyAddress(partner.key).replace(/^https?:\/\//, '')}{partner.cnpj && ` · CNPJ ${cnpjText(partner.cnpj)}`}
            </p>
          </div>
          <dl className="m-0 grid min-w-0 flex-[1_1_16rem] gap-0.5 text-sm">
            <div className="flex gap-1.5"><dt className="text-muted-foreground">Quem pediu:</dt><dd className="m-0 truncate font-medium">{partner.managerName ?? '-'}</dd></div>
            <div className="flex gap-1.5"><dt className="text-muted-foreground">Contato:</dt><dd className="m-0 truncate">{[partner.managerLogin, partner.contact].filter(Boolean).join(' · ') || '-'}</dd></div>
            <div className="flex gap-1.5"><dt className="text-muted-foreground">Pedido em:</dt><dd className="m-0">{day(partner.createdAt)}</dd></div>
          </dl>
          <div className="flex gap-2 max-sm:w-full max-sm:[&>*]:flex-1">
            <Button disabled={busy !== null} onClick={() => void decide(partner, false)} variant="outline"><X aria-hidden="true" />Recusar</Button>
            <Button disabled={busy !== null} onClick={() => void decide(partner, true)}><Check aria-hidden="true" />{busy === partner.id ? 'Aprovando...' : 'Aprovar'}</Button>
          </div>
        </article>
      ))}
    </section>
  );
}
