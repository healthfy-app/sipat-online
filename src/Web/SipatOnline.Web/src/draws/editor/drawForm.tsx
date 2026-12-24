import type { Dispatch, SetStateAction } from 'react';
import {
  Building2, CalendarCheck, Camera, ChartPie, Check, CircleCheckBig, MapPinned, Plus, Ticket, Users, X, type LucideIcon,
} from 'lucide-react';
import type { DrawChances, DrawMode, DrawPreview, DrawPrize, DrawRule } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import PrizePhoto, { shrinkPhoto } from '@/draws/PrizePhoto';
import { plural, whole } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

/**
 * A prize being prepared: its name and its photo. `photo` is what is sent: base64 of one chosen now, or "keep:N" for the
 * photo the prize N already had; `preview` shows one chosen now, `url` one that was already there.
 */
export type Prize = { key: number; name: string; photo: string | null; preview: string | null; url: string | null; failure: string };
let keys = 0;
export const blankPrize = (): Prize => ({ key: ++keys, name: '', photo: null, preview: null, url: null, failure: '' });
/** The prizes of a draw already set, to change them: each keeps its photo unless another one is chosen. */
export const prizesOf = (list: DrawPrize[]): Prize[] => list.map(prize => ({
  ...blankPrize(), name: prize.name ?? '', photo: prize.photo ? `keep:${prize.prize}` : null, url: prize.photo,
}));

const NONE = 'none';
export const unitKey = (unitId: string | null) => unitId ?? NONE;

/** The picture of each choice, beside its words. */
const icons: Record<DrawMode | DrawRule | DrawChances, LucideIcon> = {
  Company: Building2, Unit: MapPinned,
  Completed: CircleCheckBig, Half: ChartPie, Everyone: Users,
  One: Ticket, PerDay: CalendarCheck,
};

/**
 * One choice among a few, as cards: the chosen one takes the company's colour, its picture filled and its mark ticked;
 * the others answer the pointer. A real radio underneath, so the keyboard moves between them and shows where it is.
 */
export function Options<T extends string>({ name, options, value, onChange }: { name: string; options: { value: T; label: string; hint: string; icon?: LucideIcon }[]; value: T; onChange: (value: T) => void }) {
  return <div className="grid gap-3 sm:grid-cols-[repeat(auto-fit,minmax(14rem,1fr))]" role="radiogroup">
    {options.map(option => {
      const chosen = value === option.value;
      const Icon: LucideIcon = option.icon ?? icons[option.value as keyof typeof icons] ?? Ticket;
      return <label className={cn('group relative m-0 flex cursor-pointer items-center gap-3 rounded-xl border bg-card py-3.5 pr-12 pl-3.5',
        'transition-[border-color,box-shadow,background-color,translate] duration-200 ease-out motion-reduce:transition-none',
        'has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-primary',
        chosen
          ? 'border-primary bg-[linear-gradient(135deg,color-mix(in_oklab,var(--brand-primary)_8%,transparent),transparent_70%)] shadow-[0_0_0_1px_var(--brand-primary),0_10px_24px_-16px_var(--brand-primary)]'
          : 'border-border hover:-translate-y-px hover:border-[color-mix(in_oklab,var(--brand-primary)_40%,var(--color-border))] hover:shadow-[0_8px_20px_-16px_rgb(0_0_0/0.35)] motion-reduce:hover:translate-y-0')} key={option.value}>
        <input checked={chosen} className="sr-only" name={name} onChange={() => onChange(option.value)} type="radio" />
        <span aria-hidden="true" className={cn('grid size-10 shrink-0 place-items-center rounded-lg transition-colors duration-200',
          chosen ? 'bg-primary text-primary-foreground' : 'bg-muted text-muted-foreground group-hover:text-primary')}>
          <Icon className="size-5" />
        </span>
        <span className="grid min-w-0 gap-0.5">
          <span className="text-sm leading-snug font-semibold">{option.label}</span>
          <span className="text-xs leading-snug text-muted-foreground">{option.hint}</span>
        </span>
        <span aria-hidden="true" className={cn('absolute top-1/2 right-3.5 grid size-5 -translate-y-1/2 place-items-center rounded-full border-2 transition-colors duration-200',
          chosen ? 'border-primary bg-primary text-primary-foreground' : 'border-border bg-card group-hover:border-[color-mix(in_oklab,var(--brand-primary)_50%,var(--color-border))]')}>
          <Check className={cn('size-3 transition-[opacity,scale] duration-200', chosen ? 'scale-100 opacity-100' : 'scale-50 opacity-0')} strokeWidth={3.5} />
        </span>
      </label>;
    })}
  </div>;
}

/** The prizes, in the order they are drawn: each with its name and a photo chosen by touching its picture. */
export function PrizesEditor({ list, onChange, unit, compact = false }: { list: Prize[]; onChange: Dispatch<SetStateAction<Prize[]>>; unit: boolean; compact?: boolean }) {
  // on the list as it is by then: what is typed while a photo is prepared stays
  const change = (key: number, next: Partial<Prize>) => onChange(current => current.map(prize => (prize.key === key ? { ...prize, ...next } : prize)));
  const choose = async (key: number, file: File | undefined) => {
    if (!file) return;
    change(key, { failure: '' });
    try {
      const photo = await shrinkPhoto(file);
      change(key, { photo, preview: `data:image/*;base64,${photo}`, url: null, failure: '' });
    } catch (failure) { change(key, { failure: getErrorMessage(failure, 'Não foi possível usar esta foto.') }); }
  };
  return <div className="grid gap-2">
    <div className="flex flex-wrap items-baseline justify-between gap-x-3">
      <h2 className="m-0 text-base font-semibold">{unit ? 'Prêmios de cada unidade' : 'Prêmios'}</h2>
      <span className="text-sm text-muted-foreground">Na ordem em que serão sorteados. Quem ganha não concorre aos próximos.</span>
    </div>
    <ol className={cn('m-0 grid list-none gap-3 p-0', compact ? 'sm:grid-cols-2' : 'sm:grid-cols-2 xl:grid-cols-3')}>
      {list.map((prize, index) => <li className="relative grid grid-cols-[6rem_1fr] items-center gap-3 rounded-xl border border-border bg-background p-3" key={prize.key}>
        <label className="group relative m-0 block cursor-pointer" title={prize.photo ? 'Trocar a foto' : 'Pôr uma foto'}>
          <input accept="image/png,image/jpeg,image/webp" className="sr-only" onChange={event => { void choose(prize.key, event.target.files?.[0]); event.target.value = ''; }} type="file" />
          <PrizePhoto alt={prize.name || `${index + 1}º prêmio`} className="size-24" src={prize.preview} url={prize.url} />
          <span className="absolute inset-0 grid place-items-center rounded-xl bg-black/45 text-white opacity-0 transition-opacity group-hover:opacity-100 group-focus-within:opacity-100">
            <span className="grid justify-items-center gap-1 text-xs font-semibold"><Camera aria-hidden="true" className="size-5" />{prize.photo ? 'Trocar foto' : 'Pôr foto'}</span>
          </span>
          <span className="absolute -top-2 -left-2 grid size-7 place-items-center rounded-full bg-signal text-xs font-bold text-forest-deep shadow">{index + 1}º</span>
        </label>
        <div className="grid min-w-0 gap-1.5">
          <Input aria-label={`Nome do ${index + 1}º prêmio`} maxLength={limits.prizeName} onChange={event => change(prize.key, { name: event.target.value })}
            placeholder={['Ex.: Kit de EPI', 'Ex.: Vale-compras de R$ 100', 'Ex.: Garrafa térmica'][index] ?? 'Nome do prêmio'} value={prize.name} />
          <span className={cn('text-xs', prize.failure ? 'font-medium text-destructive' : 'text-muted-foreground')}>
            {prize.failure || (prize.photo ? 'Foto pronta.' : 'Toque na imagem para pôr a foto do prêmio.')}
          </span>
        </div>
        <Button aria-label={`Tirar o ${index + 1}º prêmio`} className="absolute top-1 right-1" disabled={list.length <= 1} onClick={() => onChange(current => current.filter(item => item.key !== prize.key))} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
      </li>)}
    </ol>
    <Button className="justify-self-start" disabled={list.length >= limits.prizes} onClick={() => onChange([...list, blankPrize()])} size="sm" variant="outline"><Plus aria-hidden="true" />Adicionar prêmio</Button>
  </div>;
}

/** The units of the urn, each with who the rule puts in it; marked ones go in (by unit, each marked one has its urn). */
export function UnitsChooser({ preview, mode, chances, marked, onToggle }: {
  preview: DrawPreview | null; mode: DrawMode; chances: DrawChances; marked: Set<string> | null; onToggle: (key: string) => void;
}) {
  const units = (preview?.units ?? []).filter(unit => mode === 'Company' || unit.unitId !== null);
  return <section className="grid gap-3">
    <div className="grid gap-0.5">
      <h2 className="m-0 text-base font-semibold">Unidades</h2>
      <p className="m-0 text-sm text-muted-foreground">{mode === 'Unit' ? 'Cada unidade marcada tem a sua urna.' : 'As unidades marcadas entram na mesma urna.'}</p>
    </div>
    {!preview ? <p className="m-0 text-sm text-muted-foreground">Contando quem entra na urna...</p> : <ul className="m-0 grid list-none gap-1.5 p-0">
      {units.map(unit => {
        const key = unitKey(unit.unitId);
        return <li key={key}>
          <label className="m-0 flex cursor-pointer items-center gap-3 rounded-md px-2 py-2 text-sm hover:bg-muted">
            <input checked={marked?.has(key) ?? false} className="size-4 accent-primary" onChange={() => onToggle(key)} type="checkbox" />
            <span className="min-w-0 flex-1 font-medium" data-no-translate={unit.unitId ? true : undefined}>{unit.name}</span>
            <span className={cn('tabular-nums', unit.eligible === 0 ? 'text-muted-foreground' : 'text-foreground')}>
              {whole(unit.eligible)} de {whole(unit.people)} na urna{chances === 'PerDay' && unit.eligible > 0 && <span className="text-muted-foreground"> · {plural(unit.chances, 'chance', 'chances')}</span>}
            </span>
          </label>
        </li>;
      })}
    </ul>}
  </section>;
}

/** The units marked, as the server takes them: none is the whole company when everything (with who has no unit) is marked. */
export function chosenUnitIds(preview: DrawPreview, mode: DrawMode, marked: Set<string> | null): string[] {
  const units = preview.units.filter(unit => mode === 'Company' || unit.unitId !== null);
  const chosen = units.filter(unit => marked?.has(unitKey(unit.unitId)));
  const every = mode === 'Company' && preview.wholeCompany && preview.units.every(unit => marked?.has(unitKey(unit.unitId)));
  return every ? [] : chosen.flatMap(unit => (unit.unitId ? [unit.unitId] : []));
}
