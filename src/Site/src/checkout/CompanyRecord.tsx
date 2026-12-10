import { Check, LoaderCircle, TriangleAlert } from 'lucide-react';
import { useEffect, useEffectEvent, useState } from 'react';
import { cnpjKey, isCnpj } from '../lib/forms';

export type Lookup = { state: 'idle' } | { state: 'loading' } | { state: 'failed' } | { state: 'found'; legal: string; status: string };

/** The part of the Receita's record the purchase uses, in BrasilAPI's names. */
type Answer = { razao_social?: string; nome_fantasia?: string | null; descricao_situacao_cadastral?: string };

/**
 * The Receita's record of the company, once the CNPJ adds up (VITE_CNPJ_LOOKUP in .env): its legal name and its
 * situation. onFound gets the legal name and the trade name, for a name to start from.
 */
export function useCompanyRecord(cnpj: string, onFound: (legal: string, trade: string | null) => void): Lookup {
  const [lookup, setLookup] = useState<Lookup>({ state: 'idle' });
  const found = useEffectEvent(onFound);

  useEffect(() => {
    if (!isCnpj(cnpj)) { setLookup({ state: 'idle' }); return; }
    const controller = new AbortController();
    setLookup({ state: 'loading' });
    fetch(`${import.meta.env.VITE_CNPJ_LOOKUP}${cnpjKey(cnpj)}`, { signal: controller.signal })
      .then(response => (response.ok ? response.json() : Promise.reject(new Error(String(response.status)))))
      .then((record: Answer) => {
        const legal = record.razao_social?.trim();
        if (!legal) throw new Error('sem razão social');
        setLookup({ state: 'found', legal, status: (record.descricao_situacao_cadastral ?? '').trim().toUpperCase() });
        found(legal, record.nome_fantasia ?? null);
      })
      .catch(() => { if (!controller.signal.aborted) setLookup({ state: 'failed' }); });
    return () => controller.abort();
  }, [cnpj]);

  return lookup;
}

/** What the Receita says about the CNPJ, while it is asked and after. A failure does not stop the purchase. */
export function CompanyRecord({ lookup }: { lookup: Lookup }) {
  if (lookup.state === 'idle') return null;
  if (lookup.state === 'loading') {
    return <p role="status" className="flex items-center gap-2 text-sm font-semibold text-muted"><LoaderCircle aria-hidden="true" className="size-4 motion-safe:animate-spin" />Buscando na Receita…</p>;
  }
  if (lookup.state === 'failed') {
    return <p role="status" className="text-sm text-muted motion-safe:animate-caption">Não conseguimos consultar a Receita agora. Pode seguir: confira o nome abaixo.</p>;
  }
  const active = lookup.status === 'ATIVA';
  return (
    <div role="status" className="flex flex-col gap-2 motion-safe:animate-caption">
      <p className="flex items-start gap-2.5 rounded-[14px] bg-mint-50 px-3.5 py-3 text-sm font-semibold text-leaf">
        <Check aria-hidden="true" className="mt-px size-[18px] shrink-0" />
        <span className="ph-no-capture">Encontramos: {lookup.legal}{lookup.status && ` · situação ${lookup.status.toLowerCase()}`}</span>
      </p>
      {!active && lookup.status && (
        <p className="flex items-start gap-2.5 rounded-[14px] bg-signal-soft px-3.5 py-3 text-sm font-semibold text-signal-ink">
          <TriangleAlert aria-hidden="true" className="mt-px size-[18px] shrink-0" />Na Receita, este CNPJ está como {lookup.status.toLowerCase()}. Confira antes de seguir.
        </p>
      )}
    </div>
  );
}
