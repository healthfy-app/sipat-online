import { ArrowLeft, Gift, Minus, Plus } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { previewDraw, startDraw, type DrawChances, type DrawMode, type DrawPreview, type DrawRule, type DrawTraining } from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import { chancesOptions, failureText, modes, plural, rules, whole } from './drawWords';

const NONE = 'none';
const keyOf = (unitId: string | null) => unitId ?? NONE;

function Options<T extends string>({ name, options, value, onChange }: { name: string; options: { value: T; label: string; hint: string }[]; value: T; onChange: (value: T) => void }) {
  return <div className="grid gap-2 sm:grid-cols-[repeat(auto-fit,minmax(12rem,1fr))]" role="radiogroup">
    {options.map(option => <label className={cn('m-0 grid cursor-pointer gap-0.5 rounded-lg border bg-card p-3 transition-colors',
      value === option.value ? 'border-primary bg-primary/5 shadow-[inset_0_0_0_1px_var(--color-primary)]' : 'border-border hover:bg-accent')} key={option.value}>
      <input checked={value === option.value} className="sr-only" name={name} onChange={() => onChange(option.value)} type="radio" />
      <span className="text-sm font-semibold">{option.label}</span>
      <span className="text-xs text-muted-foreground">{option.hint}</span>
    </label>)}
  </div>;
}

/** The rules of a new draw: who goes in the urn, with how many chances, split how, and how many prizes; the urn is fixed when it starts. */
export default function DrawSetup({ training, onBack, onStarted }: { training: DrawTraining; onBack: () => void; onStarted: (id: string) => void }) {
  const [mode, setMode] = useState<DrawMode>('Company');
  const [rule, setRule] = useState<DrawRule>('Completed');
  const [chances, setChances] = useState<DrawChances>('One');
  const [prizes, setPrizes] = useState(3);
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
    try { onStarted((await startDraw({ sipatEventId: training.id, mode, rule, chances, prizes, unitIds })).id); }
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

      <div className="mt-2 flex flex-wrap items-center gap-3">
        <h2 className="m-0 text-base font-semibold">{mode === 'Unit' ? 'Prêmios em cada unidade' : 'Prêmios'}</h2>
        <div className="inline-flex items-center gap-1 rounded-lg border border-border p-1">
          <Button aria-label="Um prêmio a menos" disabled={prizes <= 1} onClick={() => setPrizes(prizes - 1)} size="sm" variant="ghost"><Minus aria-hidden="true" /></Button>
          <span aria-live="polite" className="min-w-8 text-center text-base font-bold tabular-nums">{prizes}</span>
          <Button aria-label="Um prêmio a mais" disabled={prizes >= 10} onClick={() => setPrizes(prizes + 1)} size="sm" variant="ghost"><Plus aria-hidden="true" /></Button>
        </div>
        <span className="text-sm text-muted-foreground">Quem ganha não concorre aos próximos prêmios.</span>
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
      <Button className="bg-signal text-[#0b241f] hover:bg-signal/90" disabled={state.busy || eligible === 0} onClick={() => void start()}>
        {state.busy ? 'Começando...' : 'Começar o sorteio'}
      </Button>
    </div>
    {state.failure && <p className="m-0 text-sm font-medium text-destructive" role="alert">{state.failure}</p>}
  </Page>;
}
