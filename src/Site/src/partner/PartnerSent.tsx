import { BadgeCheck } from 'lucide-react';
import { button } from '../components/ui';
import { portalDomain } from '../lib/address';

/** What happens once the request is in: who approves it, and where the portal will be. */
export function PartnerSent({ sent, onClose }: { sent: { email: string; key: string }; onClose: () => void }) {
  return (
    <div className="flex flex-col gap-5 p-6 sm:p-8">
      <div className="flex items-start gap-3.5 rounded-[18px] bg-mint-50 p-4.5 motion-safe:animate-caption">
        <BadgeCheck aria-hidden="true" className="mt-0.5 size-6 shrink-0 text-brand" />
        <div className="flex flex-col gap-1.5 text-[15px] leading-relaxed">
          <p className="font-extrabold">A SIPAT Online aprova cada parceiro.</p>
          <p className="text-muted">Recebemos o seu pedido e vamos analisar. Assim que for aprovado, você recebe um e-mail em <strong className="break-words text-ink">{sent.email}</strong> e o seu portal abre.</p>
        </div>
      </div>
      <dl className="flex flex-col gap-2 text-[15px]">
        <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Seu portal:</dt><dd className="font-bold [overflow-wrap:anywhere]">{sent.key}.{portalDomain()}</dd></div>
        <div className="flex flex-wrap gap-x-2"><dt className="text-muted">Você entra com:</dt><dd className="font-bold [overflow-wrap:anywhere]">{sent.email} e a senha que acabou de criar</dd></div>
      </dl>
      <button type="button" onClick={onClose} className={button('dark', 'md')}>Entendi</button>
    </div>
  );
}
