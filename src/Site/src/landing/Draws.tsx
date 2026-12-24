import { CalendarClock, Gift, MonitorSmartphone, QrCode, Ticket, Users } from 'lucide-react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, useCycle, useOnScreen } from '../lib/motion';
import { Heading, Point } from './parts';
import { Portrait, type Person } from './Portrait';

/** Who is in the example's urn: the people of the example company's ranking (Games.tsx), so the page tells one story. */
const urn: { name: Person; group: string }[] = [
  { name: 'Carlos Lima', group: 'Produção' },
  { name: 'Maria Souza', group: 'Qualidade' },
  { name: 'Paula Rocha', group: 'Expedição' },
];
const winner = urn[2];
const confetti = [
  'top-6 left-[12%] bg-signal', 'top-10 left-[30%] bg-mint-300', 'top-5 left-[52%] bg-white', 'top-12 left-[70%] bg-signal', 'top-7 left-[86%] bg-mint-300',
  'top-24 left-[8%] bg-white', 'top-28 left-[90%] bg-signal',
];
const stages = ['Contagem', 'Sorteando', 'Ganhou'] as const;

/**
 * The prize draw at the end of the SIPAT (platform 1.65.0): scheduled on a day of the training or started live, drawn by
 * the platform, shown on the big screen and on each person's phone (by the big screen's QR Code) at the same second,
 * with a countdown and the people of the urn passing until the winner. The screen here plays its three moments by
 * itself while it is on screen.
 */
export function Draws() {
  return (
    <section id="sorteios" className="overflow-clip bg-surface py-16 lg:py-20">
      <div className={cn(container, 'grid grid-cols-[minmax(0,1fr)] items-center gap-12 lg:grid-cols-[minmax(0,1.05fr)_minmax(0,0.95fr)] lg:gap-16')}>
        <Reveal><Screen /></Reveal>
        <div className="flex flex-col gap-8 max-lg:order-first">
          <Heading eyebrow="Sorteio de prêmios" parts={[{ text: 'A SIPAT termina com ' }, { text: 'sorteio no telão.', accent: true }]}
            lead="Programe os sorteios nos dias do treinamento. Na hora marcada, a plataforma sorteia sozinha entre quem participou e publica os ganhadores para todos." />
          <Reveal as="ul" delay={200} className="flex flex-col gap-5">
            <Point icon={CalendarClock} title="Na hora marcada ou ao vivo">Cada dia do treinamento pode ter os seus sorteios, com nome, data e horário. Se preferir, comece o sorteio na hora.</Point>
            <Point icon={Users} title="Você escolhe quem concorre">Todas as pessoas ou só quem concluiu os dias, por unidade, com mais chances para quem fez mais.</Point>
            <Point icon={Gift} title="Prêmios com foto">Cada prêmio aparece com a foto, e o resultado mostra quem ganhou o quê.</Point>
            <Point icon={MonitorSmartphone} title="Telão e celular no mesmo segundo">Contagem regressiva, as fotos das pessoas passando e o ganhador com confete. Cada pessoa acompanha no celular, pelo QR Code do telão.</Point>
          </Reveal>
        </div>
      </div>
    </section>
  );
}

/** The big screen of a draw: the countdown, the people of the urn passing, and who won. */
function Screen() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const stage = useCycle(stages.length, 3200, onScreen);
  const face = useCycle(urn.length, 420, onScreen && stage === 1);
  const shown = stage === 2 ? winner : stage === 1 ? urn[face] : null;
  return (
    <div ref={ref} aria-hidden="true" className="relative isolate overflow-clip rounded-[32px] bg-forest-950 p-6 text-white shadow-[0_40px_90px_-40px_--alpha(var(--color-forest-950)/70%)] sm:p-8">
      <div className="pointer-events-none absolute -top-32 left-1/2 -z-10 size-[520px] -translate-x-1/2 rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-signal)/20%),transparent)]" />
      <div className="flex items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <span className="grid size-11 place-items-center rounded-2xl bg-signal text-forest-900"><Ticket className="size-[22px]" /></span>
          <div>
            <p className="text-lg font-extrabold">Sorteio de encerramento</p>
            <p className="text-[13px] text-moss-231">Exemplo · Boa Safra · sexta, 16h</p>
          </div>
        </div>
        <span className="rounded-full bg-white/10 px-3 py-1 text-xs font-extrabold text-mint-300">Telão</span>
      </div>

      <div className="relative mt-6 grid h-[300px] place-items-center rounded-3xl bg-forest-900 ring-1 ring-white/10">
        {stage === 2 && confetti.map(dot => <span key={dot} className={cn('absolute size-2.5 rounded-[3px] motion-safe:animate-pop', dot)} />)}
        {shown === null ? (
          <div key="contagem" className="flex flex-col items-center gap-2 motion-safe:animate-caption">
            <p className="text-sm font-bold text-moss-125">O sorteio começa em</p>
            <p className="font-display text-[84px] font-extrabold leading-none tracking-[-0.04em] text-signal tabular-nums">00:10</p>
            <p className="text-[13px] text-moss-231">143 pessoas na urna</p>
          </div>
        ) : (
          <div key={stage === 2 ? 'ganhou' : 'passando'} className={cn('flex flex-col items-center gap-3', stage === 2 && 'motion-safe:animate-pop')}>
            {/* the three pictures stay in the circle and only the one passing shows: none is fetched in the middle of the draw */}
            <span className={cn('relative size-32 overflow-hidden rounded-full bg-forest-800 ring-4 transition-[box-shadow] duration-300', stage === 2 ? 'ring-signal' : 'ring-white/15')}>
              {urn.map(person => <Portrait key={person.name} person={person.name} className={cn('absolute inset-0 size-full', person.name !== shown.name && 'invisible')} />)}
            </span>
            <p className="font-display text-[28px] font-extrabold leading-none tracking-[-0.02em]">{shown.name}</p>
            <p className="text-sm font-semibold text-moss-125">{shown.group}</p>
            <p className={cn('rounded-full px-3.5 py-1.5 text-sm font-extrabold transition-[background-color,color] duration-300', stage === 2 ? 'bg-signal text-forest-900' : 'bg-white/10 text-moss-125')}>
              {stage === 2 ? 'Ganhou a fritadeira elétrica' : '1º prêmio · fritadeira elétrica'}
            </p>
          </div>
        )}
      </div>

      <ol className="mt-5 grid grid-cols-3 gap-2 text-center text-[13px] font-bold">
        {stages.map((label, index) => (
          <li key={label} className={cn('rounded-2xl px-2 py-2.5 transition-[background-color,color] duration-500', index === stage ? 'bg-white text-forest-900' : 'bg-white/[0.06] text-moss-231')}>{label}</li>
        ))}
      </ol>
      <p className="mt-4 flex items-center gap-2.5 text-[13px] font-semibold text-moss-231">
        <span className="grid size-8 shrink-0 place-items-center rounded-lg bg-white text-forest-900"><QrCode className="size-5" /></span>
        Pelo QR Code do telão, cada pessoa acompanha no celular.
      </p>
    </div>
  );
}
