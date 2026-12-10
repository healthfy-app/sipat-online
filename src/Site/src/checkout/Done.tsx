import { ArrowRight, Check, Info } from 'lucide-react';
import type { RefObject } from 'react';
import { button } from '../components/ui';
import { demonstration } from './payment';

/** The end of the purchase: the portal's address, the user and where the password went, and what to do next. */
export function Done({ company, address, email, portal, onRestart, onMail, heading }:
  { company: string; address: string; email: string; portal: string; onRestart: () => void; onMail: () => void; heading: RefObject<HTMLHeadingElement | null> }) {
  const row = 'flex flex-wrap justify-between gap-x-4 gap-y-1 border-b border-line py-3.5 last:border-b-0';
  return (
    <div className="flex flex-col gap-6">
      <div className="relative size-[76px]">
        <span className="absolute inset-0 rounded-full border-[3px] border-brand opacity-0 motion-safe:animate-ring" />
        <span className="absolute inset-0 grid place-items-center rounded-full bg-brand text-white motion-safe:animate-pop dark:text-forest-950"><Check aria-hidden="true" className="size-9" /></span>
      </div>
      <div className="motion-safe:animate-step-next">
        <h1 ref={heading} tabIndex={-1} className="ph-no-capture font-display text-[clamp(2rem,4.4vw,2.5rem)] font-extrabold leading-[1.05] tracking-[-0.025em] text-balance outline-none">Pronto! A SIPAT da {company} está no ar.</h1>
        <p className="mt-2.5 text-[17px] leading-relaxed text-muted">Mandamos o acesso para <strong className="ph-no-capture text-ink">{email}</strong>. Se não aparecer em alguns minutos, olhe o spam.</p>
      </div>
      <div className="ph-no-capture rounded-[22px] bg-canvas px-5 py-1.5 motion-safe:animate-step-next" style={{ animationDelay: '80ms' }}>
        <div className={row}><span className="font-semibold text-muted">Endereço</span><strong className="break-all text-brand">{address}</strong></div>
        <div className={row}><span className="font-semibold text-muted">Usuário</span><strong className="break-all">{email}</strong></div>
        <div className={row}><span className="font-semibold text-muted">Senha</span><strong>temporária, no e-mail</strong></div>
      </div>
      <p className="-mt-2 text-sm text-muted">Na primeira vez, o endereço pode levar até 10 minutos para abrir.</p>
      {demonstration && (
        <p className="flex items-start gap-2.5 rounded-2xl border-[1.5px] border-dashed border-line-strong p-4 text-sm text-muted">
          <Info aria-hidden="true" className="mt-px size-[18px] shrink-0" />Demonstração: nenhum portal foi criado e nenhum e-mail foi enviado. Veja abaixo o e-mail que chegaria.
        </p>
      )}
      <div className="flex flex-wrap gap-3">
        {!demonstration && <a href={portal} className={button('signal')}>Entrar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></a>}
        <button type="button" onClick={onMail} className={button(demonstration ? 'signal' : 'outline')}>Ver o e-mail que chegou</button>
        {demonstration && <button type="button" onClick={onRestart} className={button('outline')}>Recomeçar</button>}
      </div>
      <div>
        <h2 className="mb-3 text-lg font-extrabold">Próximos passos</h2>
        <ol className="flex list-decimal flex-col gap-2 pl-5 text-base leading-relaxed text-ink-soft marker:font-bold marker:text-brand">
          <li>Entre com o usuário e a senha do e-mail e troque a senha.</li>
          <li>Use um treinamento pronto ou monte a sua semana.</li>
          <li>Cadastre as pessoas pela planilha do RH.</li>
          <li>Publique e acompanhe quem está em dia na Visão geral.</li>
        </ol>
      </div>
    </div>
  );
}
