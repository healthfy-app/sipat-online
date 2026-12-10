import { Check } from 'lucide-react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal } from '../lib/motion';
import { Heading } from './parts';

const steps = [
  { title: 'Escolha o plano e quantas pessoas', text: 'O preço aparece na hora, pela tabela de faixas. Nada de “sob consulta”.', chip: 'Plano Ouro · até 300 pessoas', chipClass: 'bg-surface text-ink' },
  { title: 'Pague com Pix, cartão ou boleto', text: 'Pix e cartão liberam na hora. O boleto libera assim que o banco confirmar.', chip: 'Pix aprovado', chipClass: 'bg-mint-100 text-leaf', done: true },
  { title: 'Receba o acesso por e-mail', text: 'Quem vai administrar recebe o endereço da empresa, o usuário e a senha, e já pode publicar a SIPAT.', chip: 'boa-safra.sipatonline.com', chipClass: 'bg-surface text-brand' },
];

export function HowItWorks() {
  return (
    <section id="como" className="bg-surface py-24 lg:py-32">
      <div className={container}>
        <Heading eyebrow="Como funciona" parts={[{ text: 'Do site ao primeiro vídeo, ' }, { text: 'em minutos.', accent: true }]}
          lead="No jeito antigo são formulário, reunião, proposta, contrato e dias de espera. Aqui são três passos, sem precisar falar com ninguém." />
        <ol className="mt-12 grid gap-5 md:grid-cols-3 lg:mt-14">
          {steps.map((step, index) => (
            <Reveal as="li" key={step.title} delay={index * 110} className="flex flex-col gap-3.5 rounded-[28px] bg-canvas p-8">
              <span className="grid size-13 place-items-center rounded-2xl bg-signal font-display text-2xl font-extrabold text-forest-900">{index + 1}</span>
              <h3 className="mt-1.5 text-[22px] font-extrabold tracking-[-0.01em]">{step.title}</h3>
              <p className="text-base leading-relaxed text-muted">{step.text}</p>
              <span className={cn('mt-auto inline-flex items-center gap-1.5 self-start rounded-full px-3.5 py-2 text-[13px] font-bold', step.chipClass)}>
                {step.done && <Check aria-hidden="true" className="size-4" />}{step.chip}
              </span>
            </Reveal>
          ))}
        </ol>
      </div>
    </section>
  );
}
