import {
  ArrowLeft, Building2, CalendarCheck, Camera, ChartPie, Check, CircleCheckBig, Gift, MapPinned, Plus, Ticket, Users, X, type LucideIcon,
} from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { previewDraw, startDraw, type DrawChances, type DrawMode, type DrawPreview, type DrawRule, type DrawTraining } from '@/api';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Page, PageHeader } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import PrizePhoto, { shrinkPhoto } from './PrizePhoto';
import { chancesOptions, failureText, modes, plural, rules, whole } from './drawWords';

const NONE = 'none';

/** A prize being prepared: its name, its photo made small (base64) and how it shows here. */
type Prize = { key: number; name: string; photo: string | null; preview: string | null; failure: string };
let keys = 0;
const blank = (): Prize => ({ key: ++keys, name: '', photo: null, preview: null, failure: '' });
const keyOf = (unitId: string | null) => unitId ?? NONE;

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
function Options<T extends DrawMode | DrawRule | DrawChances>({ name, options, value, onChange }: { name: string; options: { value: T; label: string; hint: string }[]; value: T; onChange: (value: T) => void }) {
  return <div className="grid gap-3 sm:grid-cols-[repeat(auto-fit,minmax(14rem,1fr))]" role="radiogroup">
    {options.map(option => {
      const chosen = value === option.value;
      const Icon: LucideIcon = icons[option.value];
      return <label className={cn('group relative m-0 flex cursor-pointer items-center gap-3 rounded-xl border bg-card py-3.5 pr-12 pl-3.5',
        'transition-[border-color,box-shadow,background-color,translate] duration-200 ease-out motion-reduce:transition-none',
        'has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-primary',
        chosen
          ? 'border-primary bg-[linear-gradient(135deg,color-mix(in_oklab,var(--color-primary)_8%,transparent),transparent_70%)] shadow-[0_0_0_1px_var(--color-primary),0_10px_24px_-16px_var(--color-primary)]'
          : 'border-border hover:-translate-y-px hover:border-[color-mix(in_oklab,var(--color-primary)_40%,var(--color-border))] hover:shadow-[0_8px_20px_-16px_rgb(0_0_0/0.35)] motion-reduce:hover:translate-y-0')} key={option.value}>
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
          chosen ? 'border-primary bg-primary text-primary-foreground' : 'border-border bg-card group-hover:border-[color-mix(in_oklab,var(--color-primary)_50%,var(--color-border))]')}>
          <Check className={cn('size-3 transition-[opacity,scale] duration-200', chosen ? 'scale-100 opacity-100' : 'scale-50 opacity-0')} strokeWidth={3.5} />
        </span>
      </label>;
    })}
  </div>;
}

/** The rules of a new draw: who goes in the urn, with how many chances, split how, and how many prizes; the urn is fixed when it starts. */
export default function DrawSetup({ training, onBack, onStarted }: { training: DrawTraining; onBack: () => void; onStarted: (id: string) => void }) {
  const [mode, setMode] = useState<DrawMode>('Company');
  const [rule, setRule] = useState<DrawRule>('Completed');
  const [chances, setChances] = useState<DrawChances>('One');
  const [list, setList] = useState<Prize[]>(() => [blank(), blank(), blank()]);
  const prizes = list.length;
  const named = list.every(prize => prize.name.trim().length > 0);
  const change = (index: number, next: Partial<Prize>) => setList(previous => previous.map((prize, at) => (at === index ? { ...prize, ...next } : prize)));
  const choose = async (index: number, file: File | undefined) => {
    if (!file) return;
    change(index, { failure: '' });
    try {
      const photo = await shrinkPhoto(file);
      change(index, { photo, preview: `data:image/*;base64,${photo}` });
    } catch (failure) { change(index, { failure: failureText(failure, 'Não foi possível usar esta foto.') }); }
  };
  const [preview, setPreview] = useState<DrawPreview | null>(null);
  const [marked, setMarked] = useState<Set<string> | null>(null);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });

  useEffect(() => {
    let current = true;
    previewDraw(training.id, rule, chances).then(next => {
      if (!current) return;
      setPreview(next);
      setMarked(previous => previous ?? new Set(next.units.map(unit => keyOf(unit.unitId))));
    }, failure => current && setState({ busy: false, failure: failureText(failure, 'Não foi possível contar a urna.') }));
    return () => { current = false; };
  }, [training.id, rule, chances]);

  const units = useMemo(() => (preview?.units ?? []).filter(unit => mode === 'Company' || unit.unitId !== null), [preview, mode]);
  const chosen = units.filter(unit => marked?.has(keyOf(unit.unitId)));
  const urns = mode === 'Unit' ? chosen.filter(unit => unit.eligible > 0).length : (chosen.some(unit => unit.eligible > 0) ? 1 : 0);
  const eligible = chosen.reduce((sum, unit) => sum + unit.eligible, 0);
  const toggle = (key: string) => setMarked(previous => {
    const next = new Set(previous);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });

  const start = async () => {
    if (!preview) return;
    const every = mode === 'Company' && preview.wholeCompany && preview.units.every(unit => marked?.has(keyOf(unit.unitId)));
    const unitIds = every ? [] : chosen.flatMap(unit => (unit.unitId ? [unit.unitId] : []));
    setState({ busy: true, failure: '' });
    try { onStarted((await startDraw({ sipatEventId: training.id, mode, rule, chances, prizes, unitIds, prizeNames: list.map(prize => prize.name.trim()), prizePhotos: list.map(prize => prize.photo) })).id); }
    catch (failure) { setState({ busy: false, failure: failureText(failure, 'Não foi possível começar o sorteio.') }); }
  };

  return <Page>
    <Button className="justify-self-start" onClick={onBack} size="sm" variant="ghost"><ArrowLeft aria-hidden="true" />Todos os treinamentos</Button>
    <PageHeader description="Escolha as regras. A urna fica guardada quando o sorteio começa: depois, quem entrou não muda." eyebrow="Preparar o sorteio" title={training.title} />

    <section className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
      <h2 className="m-0 text-base font-semibold">Como separar</h2>
      <Options name="draw-mode" onChange={setMode} options={modes} value={mode} />

      <h2 className="m-0 mt-2 text-base font-semibold">Quem participa</h2>
      <Options name="draw-rule" onChange={setRule} options={rules} value={rule} />

      <h2 className="m-0 mt-2 text-base font-semibold">Chances</h2>
      <Options name="draw-chances" onChange={setChances} options={chancesOptions} value={chances} />

      <div className="mt-2 grid gap-2">
        <div className="flex flex-wrap items-baseline justify-between gap-x-3">
          <h2 className="m-0 text-base font-semibold">{mode === 'Unit' ? 'Prêmios de cada unidade' : 'Prêmios'}</h2>
          <span className="text-sm text-muted-foreground">Na ordem em que serão sorteados. Quem ganha não concorre aos próximos.</span>
        </div>
        <ol className="m-0 grid list-none gap-3 p-0 sm:grid-cols-2 xl:grid-cols-3">
          {list.map((prize, index) => <li className="relative grid grid-cols-[6rem_1fr] items-center gap-3 rounded-xl border border-border bg-background p-3" key={prize.key}>
            <label className="group relative m-0 block cursor-pointer" title={prize.photo ? 'Trocar a foto' : 'Pôr uma foto'}>
              <input accept="image/png,image/jpeg,image/webp" className="sr-only" onChange={event => { void choose(index, event.target.files?.[0]); event.target.value = ''; }} type="file" />
              <PrizePhoto alt={prize.name || `${index + 1}º prêmio`} className="size-24" src={prize.preview} />
              <span className="absolute inset-0 grid place-items-center rounded-xl bg-black/45 text-white opacity-0 transition-opacity group-hover:opacity-100 group-focus-within:opacity-100">
                <span className="grid justify-items-center gap-1 text-xs font-semibold"><Camera aria-hidden="true" className="size-5" />{prize.photo ? 'Trocar foto' : 'Pôr foto'}</span>
              </span>
              <span className="absolute -top-2 -left-2 grid size-7 place-items-center rounded-full bg-signal text-xs font-bold text-[#0b241f] shadow">{index + 1}º</span>
            </label>
            <div className="grid min-w-0 gap-1.5">
              <Input aria-label={`Nome do ${index + 1}º prêmio`} maxLength={80} onChange={event => change(index, { name: event.target.value })}
                placeholder={['Ex.: Kit de EPI', 'Ex.: Vale-compras de R$ 100', 'Ex.: Garrafa térmica'][index] ?? 'Nome do prêmio'} value={prize.name} />
              <span className={cn('text-xs', prize.failure ? 'font-medium text-destructive' : 'text-muted-foreground')}>
                {prize.failure || (prize.photo ? 'Foto pronta.' : 'Toque na imagem para pôr a foto do prêmio.')}
              </span>
            </div>
            <Button aria-label={`Tirar o ${index + 1}º prêmio`} className="absolute top-1 right-1" disabled={list.length <= 1} onClick={() => setList(list.filter((_, at) => at !== index))} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
          </li>)}
        </ol>
        <Button className="justify-self-start" disabled={list.length >= 10} onClick={() => setList([...list, blank()])} size="sm" variant="outline"><Plus aria-hidden="true" />Adicionar prêmio</Button>
      </div>
    </section>

    <section className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
      <div className="grid gap-0.5">
        <h2 className="m-0 text-base font-semibold">Unidades</h2>
        <p className="m-0 text-sm text-muted-foreground">{mode === 'Unit' ? 'Cada unidade marcada tem a sua urna.' : 'As unidades marcadas entram na mesma urna.'}</p>
      </div>
      {!preview ? <p className="m-0 text-sm text-muted-foreground">Contando quem entra na urna...</p> : <ul className="m-0 grid list-none gap-1.5 p-0">
        {units.map(unit => {
          const key = keyOf(unit.unitId);
          return <li key={key}>
            <label className="m-0 flex cursor-pointer items-center gap-3 rounded-md px-2 py-2 text-sm hover:bg-muted">
              <input checked={marked?.has(key) ?? false} className="size-4 accent-[var(--brand-primary)]" onChange={() => toggle(key)} type="checkbox" />
              <span className="min-w-0 flex-1 font-medium">{unit.name}</span>
              <span className={cn('tabular-nums', unit.eligible === 0 ? 'text-muted-foreground' : 'text-foreground')}>
                {whole(unit.eligible)} de {whole(unit.people)} na urna{chances === 'PerDay' && unit.eligible > 0 && <span className="text-muted-foreground"> · {plural(unit.chances, 'chance', 'chances')}</span>}
              </span>
            </label>
          </li>;
        })}
      </ul>}
    </section>

    <div className="flex flex-wrap items-center gap-3 rounded-lg bg-[#0b241f] p-4 text-white">
      <Gift aria-hidden="true" className="size-5 text-signal" />
      <p className="m-0 flex-1 text-sm">
        {eligible === 0 ? 'Ninguém cumpre a regra nas unidades marcadas.' : <>
          <strong className="tabular-nums">{plural(eligible, 'pessoa', 'pessoas')}</strong> na urna
          {mode === 'Unit' ? <> · {plural(urns, 'urna', 'urnas')} · até {plural(urns * prizes, 'prêmio', 'prêmios')}</> : <> · {plural(prizes, 'prêmio', 'prêmios')}</>}
        </>}
      </p>
      <Button className="bg-signal text-[#0b241f] hover:bg-signal/90" disabled={state.busy || eligible === 0 || !named} onClick={() => void start()}>
        {state.busy ? 'Começando...' : named ? 'Começar o sorteio' : 'Dê nome aos prêmios'}
      </Button>
    </div>
    {state.failure && <p className="m-0 text-sm font-medium text-destructive" role="alert">{state.failure}</p>}
  </Page>;
}
