import { Hourglass, MessageCircle } from 'lucide-react';
import type { RefObject } from 'react';
import { button } from '../components/ui';
import { serviceHours, whatsapp } from '../lib/contact';
import { Facts } from './Facts';
import type { Order } from './payment';
import { Title } from './Title';
import { Waiting } from './Waiting';

/** Whether the company of this order is kept at the door: it waits for the operation, or the operation did not let it in. */
export const isShut = (order: Order) => order.entry === 'Blocked' || (order.opened && order.entry === 'Waiting');

/**
 * The company exists and its portal is not open yet: a purchase by boleto comes in when the operation lets it in, or when
 * the bank confirms the payment, whichever happens first.
 */
export function Door({ order, heading }: { order: Order; heading?: RefObject<HTMLHeadingElement | null> }) {
  const refused = order.entry === 'Blocked';
  const paid = order.status === 'Paid' || order.status === 'Active';
  return (
    <div className="flex flex-col gap-6 motion-safe:animate-step-next">
      <div className="flex flex-col gap-5">
        <span className="grid size-[60px] place-items-center rounded-full bg-signal-soft text-signal-ink motion-safe:animate-pop">
          {refused ? <MessageCircle aria-hidden="true" className="size-7" /> : <Hourglass aria-hidden="true" className="size-7" />}
        </span>
        <div>
          <Title heading={heading}>{refused ? 'A entrada ainda não foi liberada' : 'Senha criada. Agora é com a gente.'}</Title>
          <p className="mt-1.5 text-base leading-relaxed text-muted">
            {refused
              ? `${paid ? 'O pagamento está confirmado, mas o' : 'O'} portal da ${order.company} está fechado por enquanto. Fale com a gente e resolvemos com você.`
              : <>A nossa equipe confere o pedido e libera o portal da <strong className="text-ink">{order.company}</strong>. Assim que abrir, avisamos no e-mail <strong className="[overflow-wrap:anywhere] text-ink">{order.email}</strong>.</>}
          </p>
        </div>
      </div>
      {!refused && <Waiting>Aguardando a liberação</Waiting>}
      {/* kept out before the password, there is no address nor user yet */}
      {order.opened && <Facts order={order} />}
      <div className="flex flex-col items-start gap-2.5">
        <a href={whatsapp(`Oi, sou da ${order.company} e fiz o pedido ${order.number}. ${refused ? 'Quero resolver a liberação do portal.' : 'Quero saber da liberação do portal.'}`)}
          target="_blank" rel="noopener noreferrer" className={button(refused ? 'signal' : 'outline', refused ? 'md' : 'sm')}>
          <MessageCircle aria-hidden="true" className="size-[18px]" />Falar com a gente
        </a>
        <p className="text-sm text-muted">{serviceHours}</p>
      </div>
    </div>
  );
}
