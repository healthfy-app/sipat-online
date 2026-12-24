import { Link2 } from 'lucide-react';
import { useState } from 'react';
import { joinOrderToCompany, type EntryRow, type KnownCompany } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EntryChangeDialog } from './EntryChangeDialog';

/** What the join needs of an order, whether it comes from Pendentes or from the history of the site's orders. */
export interface JoinableOrder {
  id: string; number: string; company: string;
  /** The company the order itself created, if its buyer already created the password. */
  companyId: string | null;
  renewal: boolean;
  knownCompany: KnownCompany | null;
}

/** "Renovação · {empresa}" for another SIPAT of a company that exists, "CNPJ de cliente: {empresa}" for an order that could be one. */
export function OrderMarks({ order }: { order: Pick<JoinableOrder, 'company' | 'renewal' | 'knownCompany'> }) {
  if (order.renewal) return <Badge title="Outra SIPAT de uma empresa que já existe: não abre um portal novo" variant="default"><span>Renovação · <span data-no-translate>{order.company}</span></span></Badge>;
  if (order.knownCompany) return <Badge title="O CNPJ deste pedido já é de uma empresa da plataforma" variant="warning"><span>CNPJ de cliente: <span data-no-translate>{order.knownCompany.name}</span></span></Badge>;
  return null;
}

/** "Juntar à empresa {empresa}": always asks first, naming the company that will be turned off and the one the order joins. */
export function JoinToCompany({ order, onJoined }: { order: JoinableOrder; onJoined: (line: EntryRow, company: string) => void }) {
  const [asking, setAsking] = useState(false);
  const known = order.knownCompany;
  if (order.renewal || !known) return null;
  const own = order.companyId !== null && order.companyId !== known.id;
  return <>
    <Button aria-label={`Juntar à empresa ${known.name}: pedido ${order.number}`} onClick={() => setAsking(true)} size="sm" variant="outline"><Link2 aria-hidden="true" /><span>Juntar à empresa <span data-no-translate>{known.name}</span></span></Button>
    {asking && <EntryChangeDialog
      asking={{
        title: `Juntar à empresa ${known.name}?`,
        description: `O pedido ${order.number} vira outra SIPAT da ${known.name}, no endereço que ela já tem.`,
        points: [
          own ? `A empresa ${order.company}, criada por este pedido, será inativada. Nada dela é apagado nem copiado.` : 'Este pedido ainda não criou uma empresa nova: nada será inativado.',
          `A ${known.name} ganha a data nova, e o plano e o limite de pessoas passam a ser os desta compra.`,
          'Fica na história das empresas, e dá para ver quem fez.',
        ],
        confirm: `Juntar à empresa ${known.name}`, danger: own,
      }}
      onClose={() => setAsking(false)}
      onConfirm={async () => { onJoined(await joinOrderToCompany(order.id, known.id), known.name); setAsking(false); }} />}
  </>;
}
