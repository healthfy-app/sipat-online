import { X } from 'lucide-react';
import { useEffect, useRef } from 'react';
import { whatsapp } from '../lib/contact';
import { bracketText, type PlanName } from '../plans';
import type { Method } from './payment';

const methodName: Record<Method, string> = { pix: 'Pix', card: 'Cartão', boleto: 'Boleto' };

export interface Access { company: string; address: string; name: string; email: string; plan: PlanName; people: number; method: Method }

/**
 * The e-mail the administrator gets once the payment is approved, as the prototype drew it. In the demonstration it
 * opens here, and the password stays hidden: none was created.
 */
export function AccessEmail({ open, onClose, access }: { open: boolean; onClose: () => void; access: Access }) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  const firstName = access.name.trim().split(/\s+/)[0] ?? '';
  const today = new Date().toLocaleDateString('pt-BR');
  const row = 'flex flex-wrap justify-between gap-x-4 gap-y-1 border-b border-line py-3.5 last:border-b-0';

  return (
    <dialog ref={ref} data-theme="light" aria-labelledby="email-assunto" onClose={onClose} onClick={event => { if (event.target === event.currentTarget) onClose(); }}
      className="ph-no-capture m-auto max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-[720px] overflow-y-auto rounded-[28px] bg-[#e9edeb] p-0 text-ink shadow-[0_40px_100px_-30px_rgba(7,26,22,0.6)] backdrop:bg-forest-950/60 backdrop:backdrop-blur-[2px] open:motion-safe:animate-dialog motion-safe:backdrop:animate-backdrop">
      <div className="flex flex-col gap-5 p-4 sm:p-8">
        <div className="flex items-start gap-3">
          <dl className="grid min-w-0 flex-1 grid-cols-[64px_minmax(0,1fr)] gap-y-1.5 rounded-2xl bg-surface px-5 py-4 text-sm">
            <dt className="font-semibold text-muted">De</dt><dd className="truncate"><strong>SIPAT Online</strong> &lt;acesso@sipatonline.com&gt;</dd>
            <dt className="font-semibold text-muted">Para</dt><dd className="truncate">{access.email}</dd>
            <dt className="font-semibold text-muted">Assunto</dt><dd id="email-assunto" className="font-bold">Sua SIPAT está no ar: o acesso da {access.company}</dd>
          </dl>
          <button type="button" onClick={onClose} aria-label="Fechar o e-mail"
            className="grid size-11 shrink-0 place-items-center rounded-full bg-surface text-ink transition-[scale,background-color] duration-150 hover:bg-canvas active:scale-[0.94] focus-visible:outline-2 focus-visible:outline-brand">
            <X aria-hidden="true" className="size-5" />
          </button>
        </div>

        <article className="overflow-hidden rounded-[20px] bg-surface">
          <div className="flex items-center gap-3 bg-forest-900 px-6 py-4 sm:px-10">
            <img src="/favicon.svg" alt="" width={48} height={48} className="size-10 shrink-0" />
            <span className="font-display text-xl font-extrabold text-white">SIPAT Online</span>
          </div>
          <div className="flex flex-col gap-5 px-6 pt-8 pb-9 sm:px-10">
            <h2 className="font-display text-[clamp(1.75rem,4vw,2.25rem)] font-extrabold leading-[1.1] tracking-[-0.02em]">Sua SIPAT está no ar{firstName ? `, ${firstName}` : ''}.</h2>
            <p className="text-base leading-relaxed text-ink-soft">O pagamento foi aprovado e a {access.company} já tem o próprio endereço na SIPAT Online. Você administra a conta: entre com os dados abaixo.</p>
            <div className="rounded-2xl bg-canvas px-5 pt-1 pb-4">
              <div className={row}><span className="font-semibold text-muted">Endereço</span><strong className="break-all text-brand">{access.address}</strong></div>
              <div className={row}><span className="font-semibold text-muted">Usuário</span><strong className="break-all">{access.email}</strong></div>
              <div className={row}>
                <span className="font-semibold text-muted">Senha temporária</span>
                <strong className="font-mono text-[17px] tracking-[0.12em]">••••••••</strong>
              </div>
              <p className="mt-1 text-[13px] text-muted">Na compra de verdade, a senha vem aqui. Por segurança, ela é trocada no primeiro acesso.</p>
            </div>
            <span className="inline-flex h-13 items-center self-start rounded-[18px] bg-signal px-7 text-base font-extrabold text-forest-900">Entrar na SIPAT Online</span>
            <div>
              <h3 className="mb-2.5 text-lg font-extrabold">Primeiros passos</h3>
              <ol className="flex list-decimal flex-col gap-2 pl-5 text-[15px] leading-relaxed text-ink-soft marker:font-bold marker:text-brand">
                <li>Entre com o usuário e a senha acima e troque a senha.</li>
                <li>Use um treinamento pronto ou monte a sua semana, dia a dia.</li>
                <li>Cadastre as pessoas pela planilha do RH ou abra o autocadastro.</li>
                <li>Publique e acompanhe quem está em dia na Visão geral.</li>
              </ol>
            </div>
            <div className="flex flex-wrap justify-between gap-2 rounded-2xl border border-line px-4.5 py-3.5 text-sm">
              <span><strong>Plano {access.plan}</strong> · {bracketText(access.people)} · uma SIPAT, 30 dias de acesso</span>
              <span className="font-bold text-leaf">{methodName[access.method]} aprovado em {today}</span>
            </div>
            <p className="text-[15px] leading-relaxed text-ink-soft">
              Dúvidas? Responda este e-mail, <a href={whatsapp()} target="_blank" rel="noopener noreferrer" className="font-bold text-brand underline underline-offset-4">chame no WhatsApp</a> ou use a ajuda dentro da plataforma.
            </p>
          </div>
        </article>
        <p className="text-center text-xs leading-normal text-muted">Você recebeu este e-mail porque contratou a SIPAT Online com este endereço.</p>
      </div>
    </dialog>
  );
}
