import { Check, X } from 'lucide-react';
import { useBoleto } from '../checkout/ways';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal } from '../lib/motion';
import { Heading } from './parts';

const steps = [
  { title: 'Escolha o plano e a quantidade de participantes', text: 'Visualização prática de valores, sem segredos.' },
  { title: 'Pague com Pix ou cartão', boleto: 'Pague com Pix, cartão ou boleto', text: 'Liberação imediata após a confirmação do pagamento.' },
  { title: 'Crie a senha e entre', text: 'Na página do pedido ou pelo link que chega no e-mail cadastrado, você cria a senha e o portal da SIPAT entra no ar.' },
];

const before = [
  { what: 'Preço', old: '“Sob consulta”, depois da reunião', now: 'Na página, pela quantidade de pessoas' },
  { what: 'Orçamento', old: 'Dias até a proposta chegar', now: 'Em PDF, na hora, para a aprovação da empresa' },
  { what: 'Para contratar', old: 'Formulário, reunião, proposta e contrato', now: 'Escolher o plano e pagar' },
  { what: 'Para começar', old: 'Dias ou semanas de espera', now: 'Acesso na hora, com Pix ou cartão' },
];

export function HowItWorks() {
  const boleto = useBoleto();
  return (
    <section id="como" className="bg-surface py-16 lg:py-20">
      <div className={container}>
        <Heading eyebrow="Como funciona" parts={[{ text: 'Do site ao primeiro vídeo, ' }, { text: 'em minutos.', accent: true }]}
          lead="Uma nova forma de realizar sua SIPAT, sem burocracias, sem formulários chatos e com o orçamento na própria tela. Contratação rápida e objetiva." />
        <ol className="mt-10 grid gap-5 md:grid-cols-3 lg:mt-12">
          {steps.map((step, index) => (
            <Reveal as="li" key={step.title} delay={index * 110} className="flex flex-col gap-3.5 rounded-[28px] bg-canvas p-8">
              <span className="grid size-13 place-items-center rounded-2xl bg-signal font-display text-2xl font-extrabold text-forest-900">{index + 1}</span>
              <h3 className="mt-1.5 text-[22px] font-extrabold tracking-[-0.01em] text-balance">{boleto && step.boleto ? step.boleto : step.title}</h3>
              <p className="text-base leading-relaxed text-muted">{step.text}</p>
            </Reveal>
          ))}
        </ol>
        <Comparison />
      </div>
    </section>
  );
}

/**
 * The old way and the SIPAT Online way, on the green of the top of the page and with its contrast: Rafael Palma found it
 * the most valuable part of the page (10/12/2026). The SIPAT Online column carries a light band, so the eye lands there.
 */
function Comparison() {
  const last = before.length - 1;
  return (
    <Reveal delay={120} className="relative isolate mt-8 overflow-clip rounded-[32px] bg-forest-900 text-white">
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
        <div className="absolute inset-0 [background-image:linear-gradient(rgba(255,255,255,0.045)_1px,transparent_1px),linear-gradient(90deg,rgba(255,255,255,0.045)_1px,transparent_1px)] [background-size:56px_56px] [mask-image:radial-gradient(ellipse_75%_80%_at_85%_10%,black,transparent)]" />
        <div className="absolute -top-48 -right-40 size-[560px] rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/50%),transparent)]" />
      </div>
      <table className="w-full border-collapse text-left text-base sm:text-[17px]">
        <caption className="sr-only">Contratar uma SIPAT do jeito antigo e com a SIPAT Online</caption>
        <thead>
          <tr className="text-sm font-extrabold uppercase tracking-[0.06em] sm:text-[15px]">
            {/* on a phone the column of names goes away whole, header and rows alike, or the headers move one cell to the right */}
            <th scope="col" className="w-[20%] px-8 pt-8 pb-5 max-sm:hidden"><span className="sr-only">O quê</span></th>
            <th scope="col" className="px-5 pt-7 pb-5 text-moss-231 sm:px-6 sm:pt-8">Do jeito antigo</th>
            <th scope="col" className="bg-white/[0.06] px-5 pt-7 pb-5 text-signal sm:px-6 sm:pt-8">Com a SIPAT Online</th>
          </tr>
        </thead>
        <tbody>
          {before.map((row, index) => (
            <tr key={row.what} className="border-t border-white/10 align-top">
              <th scope="row" className={cn('px-8 pt-5 font-display text-lg font-extrabold max-sm:hidden', index === last ? 'pb-8' : 'pb-5')}>{row.what}</th>
              <td className={cn('px-5 pt-5 text-moss-165 sm:px-6', index === last ? 'pb-7 sm:pb-8' : 'pb-5')}>
                <span className="flex items-start gap-2.5"><X aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-coral-211" />{row.old}</span>
              </td>
              <td className={cn('bg-white/[0.06] px-5 pt-5 font-bold sm:px-6', index === last ? 'pb-7 sm:pb-8' : 'pb-5')}>
                <span className="flex items-start gap-2.5"><Check aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-mint-300" />{row.now}</span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </Reveal>
  );
}
