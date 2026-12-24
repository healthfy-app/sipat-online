import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getPaymentAccount } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/page';

/** Nobody bought by boleto yet: either it is a matter of time, or the boletos are turned off. */
export function NoEntries() {
  const [isOff, setIsOff] = useState<boolean>();
  useEffect(() => {
    let current = true;
    const tell = (off: boolean) => { if (current) setIsOff(off); };
    getPaymentAccount().then(account => tell(!account.ways?.boleto), () => tell(false));
    return () => { current = false; };
  }, []);
  // one answer, and not one that turns into the other
  if (isOff === undefined) return null;
  return isOff
    ? <EmptyState action={<Button asChild><Link to="/platform/financeiro?aba=recebimento">Ligar em Recebimento</Link></Button>} description="Com ele ligado, quem comprar por boleto no site cria a senha na hora e aparece aqui para você liberar." title="O boleto ainda está desligado" />
    : <EmptyState description="Quem comprar por boleto no site aparece aqui assim que o boleto for gerado, antes mesmo de pagar." title="Nenhuma empresa pendente" />;
}
