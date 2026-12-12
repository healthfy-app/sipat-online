import { GraduationCap, MonitorPlay, Timer, type LucideIcon } from 'lucide-react';
import { container, eyebrow } from '../components/ui';
import { Reveal } from '../lib/motion';

const ways: { icon: LucideIcon; title: string; text: string }[] = [
  { icon: GraduationCap, title: 'Temas e palestrantes escolhidos por quem entende', text: 'Nossos fundadores definem os temas e selecionam cada palestrante.' },
  { icon: MonitorPlay, title: 'Ensino a distância, sem complicação', text: 'O conteúdo chega a cada pessoa pelo celular ou pelo computador.' },
  { icon: Timer, title: 'Palestras curtas', text: 'Vídeos diretos ao ponto, que respeitam o tempo da equipe e mantêm o foco.' },
];

/**
 * "Sobre nós": who is behind SIPAT Online. Every fact here is from the "Quem somos" of the old site (the Meu Spa group,
 * 2007, the founders who choose subjects and speakers); nothing is to be added without the company saying it.
 */
export function About() {
  return (
    <section id="sobre" aria-labelledby="sobre-titulo" className="bg-canvas pt-16 pb-12 lg:pt-20 lg:pb-14">
      <div className={`${container} grid gap-12 lg:grid-cols-2 lg:gap-20`}>
        <Reveal className="flex flex-col gap-5">
          <p className={eyebrow}>Sobre nós</p>
          <h2 id="sobre-titulo" className="font-display text-[clamp(2rem,4vw,3rem)] font-extrabold leading-[1.05] tracking-[-0.03em] text-balance">Saúde ocupacional é o que fazemos desde 2007.</h2>
          <p className="max-w-[520px] text-lg leading-relaxed text-ink-soft">A SIPAT Online é uma empresa do grupo Meu Spa. Levamos a experiência de quem cuida da saúde de quem trabalha para uma SIPAT que cabe na rotina de qualquer empresa.</p>
        </Reveal>
        <Reveal as="ul" delay={120} className="flex flex-col divide-y divide-hairline">
          {ways.map(({ icon: Icon, title, text }) => (
            <li key={title} className="flex gap-5 py-6 first:pt-0 last:pb-0">
              <Icon aria-hidden="true" className="mt-0.5 size-6 shrink-0 text-brand" />
              <div className="flex flex-col gap-1">
                <h3 className="text-lg font-extrabold leading-snug">{title}</h3>
                <p className="leading-relaxed text-muted">{text}</p>
              </div>
            </li>
          ))}
        </Reveal>
      </div>
    </section>
  );
}
