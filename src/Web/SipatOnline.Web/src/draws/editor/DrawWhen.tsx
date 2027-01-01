import { CalendarClock, Gift, Radio } from 'lucide-react';
import type { DrawDay } from '@/api';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { Options } from './drawForm';
import { dayShort } from '@/draws/drawWords';
import { DrillText } from '@/drill/DrillNumber';
import { plural } from '@/lib/format';

/** When a draw happens: now, by hand; or at an hour, on a day of the training (or on none yet). */
export interface When { now: boolean; dayId: string | null; time: string }

const ways = [
  { value: 'hour', label: 'Na hora marcada', hint: 'A plataforma sorteia sozinha e todos veem os ganhadores no mesmo instante.', icon: CalendarClock },
  { value: 'now', label: 'Agora, ao vivo', hint: 'Você sorteia prêmio por prêmio, com todos assistindo.', icon: Radio },
];

const chip = 'm-0 inline-flex min-h-9 cursor-pointer items-center rounded-full border px-3.5 text-sm font-medium tabular-nums transition-[background-color,border-color,color] duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-not-allowed';
const on = 'border-primary bg-primary text-primary-foreground';

/**
 * The last step of a draw: when. At an hour, the day is one of the training's (one without a date cannot have it), or
 * "decidir depois": the draw is kept and put on a day later, in Conteúdos. Below, who the rules would put in the urn today.
 */
export function DrawWhen({ when, onChange, days, live, eligible, prizes, urns, byUnit, past, onPeople }: {
  when: When; onChange: (when: When) => void; days: DrawDay[];
  /** Whether it can be drawn now, by hand. */
  live: boolean;
  /** Who the rules put in the urn today, in the marked units; with the urns and the prizes, for the line below. */
  eligible: number; prizes: number; urns: number; byUnit: boolean;
  /** The day and the hour chosen are already behind. */
  past: boolean;
  /** Who they are, the ones in the urn today. */
  onPeople: () => void;
}) {
  const inUrn = (people: string) => <strong><DrillText className="text-signal" onOpen={onPeople}>{people}</DrillText></strong>;
  const drawn = byUnit ? <> · {plural(urns, 'urna', 'urnas')} · até {plural(urns * prizes, 'prêmio', 'prêmios')}</> : <> · {plural(prizes, 'prêmio', 'prêmios')}</>;
  return <>
    {live && <Options name="draw-when" onChange={value => onChange({ ...when, now: value === 'now' })} options={ways} value={when.now ? 'now' : 'hour'} />}

    {!when.now && <div className="grid gap-4">
      <div className="grid gap-2">
        <h2 className="m-0 text-base font-semibold">Dia do treinamento</h2>
        <div aria-label="Dia do sorteio" className="flex flex-wrap gap-2" role="group">
          {days.map(item => <button aria-pressed={when.dayId === item.id} data-no-translate={item.date ? 'hints' : undefined} disabled={!item.date} key={item.id} onClick={() => onChange({ ...when, dayId: item.id })} type="button"
            className={cn(chip, when.dayId === item.id ? on : 'border-input bg-card text-foreground hover:border-primary hover:text-primary disabled:border-border disabled:text-muted-foreground disabled:opacity-60')}
            title={item.date ? item.title : 'Este dia ainda não tem data: dê uma data a ele em Conteúdos.'}>
            Dia {item.number}{item.date ? ` · ${dayShort(item.date)}` : ' · sem data'}
          </button>)}
          <button aria-pressed={when.dayId === null} className={cn(chip, when.dayId === null ? on : 'border-dashed border-input bg-card text-muted-foreground hover:border-primary hover:text-primary')}
            onClick={() => onChange({ ...when, dayId: null })} type="button">Decidir depois</button>
        </div>
        {when.dayId === null && <p className="m-0 text-sm text-muted-foreground">O sorteio fica guardado. Em Conteúdos, na aba Sorteios, arraste-o para um dia quando quiser.</p>}
      </div>
      <div className="grid gap-1.5">
        <label className="m-0 grid w-36 gap-1.5 text-[0.8125rem] font-semibold">Hora
          <Input aria-invalid={past || undefined} className="tabular-nums" onChange={event => onChange({ ...when, time: event.target.value })} step={300} type="time" value={when.time} />
        </label>
        <p className={cn('m-0 inline-flex items-center gap-1.5 text-xs', past ? 'font-medium text-destructive' : 'text-muted-foreground')} role={past ? 'alert' : undefined}>
          <CalendarClock aria-hidden="true" className="size-3.5 shrink-0" />
          {past ? 'Este dia e esta hora já passaram. Escolha outro dia ou outra hora.' : 'Horário de Brasília. Todos veem o cronômetro até essa hora.'}
        </p>
      </div>
    </div>}

    <div className="flex items-start gap-3 rounded-xl bg-forest-deep p-4 text-white">
      <Gift aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" />
      <p className="m-0 min-w-0 flex-1 text-sm leading-relaxed">
        {when.now
          ? eligible === 0 ? 'Ninguém cumpre a regra nas unidades marcadas: a urna ficaria vazia.'
            : <>{inUrn(plural(eligible, 'pessoa', 'pessoas'))} na urna{drawn}. A urna fecha quando o sorteio começa.</>
          : <>{eligible === 0 ? 'Ninguém cumpre a regra ainda' : <>{inUrn(plural(eligible, 'pessoa já estaria', 'pessoas já estariam'))} na urna hoje</>}{drawn}.
            {' '}A urna fecha na hora do sorteio: quem cumprir a regra até lá entra.</>}
      </p>
    </div>
  </>;
}
