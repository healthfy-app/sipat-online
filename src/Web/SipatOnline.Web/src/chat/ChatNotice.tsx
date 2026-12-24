import { useState } from 'react';
import { Link } from 'react-router-dom';
import { acceptChatNotice } from '@/api';
import { Button } from '@/components/ui/button';
import { sayError as message } from '@/lib/errorMessage';

/** What the person confirms before the first group: who reads it, what is kept and what is not allowed. */
export function ChatNotice({ onAccepted }: { onAccepted: () => Promise<unknown> }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const accept = async () => {
    setBusy(true);
    try { await acceptChatNotice(); await onAccepted(); } catch (failure) { setError(message(failure)); setBusy(false); }
  };
  return (
    <div className="flex flex-1 flex-col gap-4 overflow-y-auto p-5">
      <h2 className="m-0 text-lg font-semibold tracking-tight">Antes de começar</h2>
      <ul className="m-0 grid list-none gap-3 p-0 text-sm leading-relaxed text-foreground">
        <li><strong>Quem lê:</strong> os colegas do grupo, a administração da sua empresa e a equipe da SIPAT Online, que moderam o chat. Se a sua empresa contratou por um parceiro da SIPAT Online, a equipe desse parceiro também lê.</li>
        <li><strong>O que fica guardado:</strong> suas mensagens ficam guardadas por 180 dias e depois são apagadas. Uma mensagem removida some do grupo, mas a moderação ainda a vê nesse prazo. Mensagens de um caso em apuração ficam até ele terminar e podem ser exportadas para quem apura.</li>
        <li><strong>Respeito:</strong> racismo, discriminação, assédio e ameaça são proibidos e podem ser crime. Viu algo? Toque nos três pontos da mensagem e em <em>Denunciar</em>. Seu nome não é mostrado a ninguém.</li>
        <li><strong>Cuidado:</strong> não escreva senha, documento, dado de saúde nem informação de outra pessoa.</li>
      </ul>
      <p className="m-0 text-xs text-muted-foreground">Seus direitos e o contato para pedidos estão no <Link className="text-primary underline underline-offset-2" to="/privacidade">aviso de privacidade</Link>.</p>
      {error && <p className="m-0 text-sm text-destructive" role="alert">{error}</p>}
      <Button className="mt-auto" disabled={busy} onClick={accept} size="lg">{busy ? 'Confirmando…' : 'Li e quero usar o chat'}</Button>
    </div>
  );
}
