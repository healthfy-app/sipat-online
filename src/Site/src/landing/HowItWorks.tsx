import { Check, X } from 'lucide-react';
import { container } from '../components/ui';
import { Reveal } from '../lib/motion';
import { Heading } from './parts';

const steps = [
  { title: 'Escolha o plano e quantas pessoas', text: 'O preço aparece na hora, pela tabela de faixas. Nada de “sob consulta”.', detail: 'Plano Ouro · até 300 pessoas' },
  { title: 'Pague com Pix, cartão ou boleto', text: 'Pix e cartão liberam na hora. O boleto libera assim que o banco confirmar.', detail: 'Pix aprovado', done: true },
  { title: 'Receba o acesso por e-mail', text: 'Quem vai administrar recebe o endereço da empresa, o usuário e a senha, e já pode publicar a SIPAT.', detail: 'boa-safra.sipatonline.com' },
];

const before = [
  { what: 'Preço', old: '“Sob consulta”, depois da reunião', now: 'Na página, pela quantidade de pessoas' },
  { what: 'Para contratar', old: 'Formulário, reunião, proposta e contrato', now: 'Escolher o plano e pagar' },
  { what: 'Para começar', old: 'Dias ou semanas de espera', now: 'Acesso por e-mail na hora, com Pix ou cartão' },
];

/** The three steps from the site to the first video, as numbered columns under a hairline, and the old way beside the new. */
export function HowItWorks() {
  return (
    <section id="como" className="bg-surface py-24 lg:py-32">
      <div className={container}>
        <Heading eyebrow="Como funciona" parts={[{ text: 'Do site ao primeiro vídeo, em minutos.' }]}
          lead="No jeito antigo são formulário, reunião, proposta, contrato e dias de espera. Aqui são três passos, sem precisar falar com ninguém." />
        <ol className="mt-12 grid gap-10 md:grid-cols-3 md:gap-8 lg:mt-16">
          {steps.map((step, index) => (
            <Reveal as="li" key={step.title} delay={index * 80} className="flex flex-col gap-3 border-t border-line pt-6">
              <span className="font-display text-sm font-bold tabular-nums text-brand">0{index + 1}</span>
              <h3 className="text-xl font-bold tracking-[-0.01em]">{step.title}</h3>
              <p className="text-base leading-relaxed text-muted">{step.text}</p>
              <span className="mt-1 inline-flex items-center gap-1.5 self-start rounded-md border border-line px-2.5 py-1 text-[13px] font-semibold text-ink-soft">
                {step.done && <Check aria-hidden="true" className="size-3.5 text-brand" />}{step.detail}
              </span>
            </Reveal>
          ))}
        </ol>
        <Reveal delay={120} className="mt-16 overflow-hidden rounded-2xl border border-line">
          <table className="w-full border-collapse text-left text-[15px]">
            <caption className="sr-only">Contratar uma SIPAT do jeito antigo e com a SIPAT Online</caption>
            <thead className="bg-canvas">
              <tr className="text-sm font-semibold">
                {/* on a phone the column of names goes away whole, header and rows alike, or the headers move one cell to the right */}
                <th scope="col" className="w-[22%] px-6 py-4 max-sm:hidden"><span className="sr-only">O quê</span></th>
                <th scope="col" className="px-4 py-4 text-muted sm:px-6">Do jeito antigo</th>
                <th scope="col" className="px-4 py-4 text-brand sm:px-6">Com a SIPAT Online</th>
              </tr>
            </thead>
            <tbody>
              {before.map(row => (
                <tr key={row.what} className="border-t border-hairline align-top">
                  <th scope="row" className="px-6 py-4 font-bold max-sm:hidden">{row.what}</th>
                  <td className="px-4 py-4 text-muted sm:px-6"><span className="flex items-start gap-2"><X aria-hidden="true" className="mt-0.5 size-[18px] shrink-0 text-danger" />{row.old}</span></td>
                  <td className="px-4 py-4 font-semibold sm:px-6"><span className="flex items-start gap-2"><Check aria-hidden="true" className="mt-0.5 size-[18px] shrink-0 text-brand" />{row.now}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </Reveal>
      </div>
    </section>
  );
}
