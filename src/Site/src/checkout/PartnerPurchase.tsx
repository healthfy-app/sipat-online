import { Handshake, TriangleAlert } from 'lucide-react';
import { useEffect, useState } from 'react';
import { sellAt } from '../plans';
import { resalePrices } from '../resale';
import { readPartnerPurchase } from './payment';

/**
 * A new company bought by a partner: the link of the partner's panel carries a ticket (`?parceiro=`), and the server says
 * whose it is. While the partner is known the page sells at the partner's table; `ticket` is what goes with the order, and
 * it is null for a link the server did not take, which buys at the site's price like anyone.
 */
export function usePartnerPurchase(asked: string | null) {
  const [partner, setPartner] = useState<string | null>(null);
  const [refused, setRefused] = useState(false);
  useEffect(() => {
    if (!asked) return;
    let current = true;
    readPartnerPurchase(asked).then(name => {
      if (!current) return;
      sellAt('revenda', resalePrices);
      setPartner(name);
    }, () => { if (current) setRefused(true); });
    return () => { current = false; sellAt('cliente'); };
  }, [asked]);
  return { ticket: partner ? asked : null, notice: asked ? <PartnerNotice partner={partner} refused={refused} /> : null };
}

function PartnerNotice({ partner, refused }: { partner: string | null; refused: boolean }) {
  if (refused) {
    return (
      <p role="alert" className="flex items-start gap-3 rounded-[18px] bg-signal-soft p-4 text-sm leading-relaxed text-signal-ink">
        <TriangleAlert aria-hidden="true" className="mt-0.5 size-5 shrink-0" />
        <span><strong>Este link de compra do parceiro venceu.</strong> Peça outro no painel do parceiro: por aqui a compra sai pelo preço do site e a empresa não entra no seu painel.</span>
      </p>
    );
  }
  if (!partner) return null;
  return (
    <p role="status" className="flex items-center gap-3 rounded-[18px] bg-forest-900 p-4 text-sm leading-relaxed text-white motion-safe:animate-caption">
      <span className="grid size-10 shrink-0 place-items-center rounded-2xl bg-signal text-forest-900"><Handshake aria-hidden="true" className="size-5" /></span>
      <span><strong className="block text-[15px]">Compra do parceiro {partner}</strong><span className="text-[#c9dbd2]">Preços da tabela de revenda. Preencha os dados do seu cliente: a empresa nasce no seu painel.</span></span>
    </p>
  );
}
