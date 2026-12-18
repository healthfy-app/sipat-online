import { ArrowLeft, Gift } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { previewDraw, startDraw, type DrawChances, type DrawMode, type DrawPreview, type DrawRule, type DrawTraining } from '@/api';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import { blankPrize, chosenUnitIds, Options, PrizesEditor, unitKey, UnitsChooser, type Prize } from './drawForm';
import { chancesOptions, failureText, modes, plural, rules } from './drawWords';

/** The rules of a draw made now, by hand: who goes in the urn, with how many chances, split how, and how many prizes; the urn is fixed when it starts. */
export default function DrawSetup({ training, onBack, onStarted }: { training: DrawTraining; onBack: () => void; onStarted: (id: string) => void }) {
  const [mode, setMode] = useState<DrawMode>('Company');
  const [rule, setRule] = useState<DrawRule>('Completed');
  const [chances, setChances] = useState<DrawChances>('One');
  const [list, setList] = useState<Prize[]>(() => [blankPrize(), blankPrize(), blankPrize()]);
  const prizes = list.length;
  const named = list.every(prize => prize.name.trim().length > 0);
  const [preview, setPreview] = useState<DrawPreview | null>(null);
  const [marked, setMarked] = useState<Set<string> | null>(null);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });

  useEffect(() => {
    let current = true;
    previewDraw(training.id, rule, chances).then(next => {
      if (!current) return;
      setPreview(next);
      setMarked(previous => previous ?? new Set(next.units.map(unit => unitKey(unit.unitId))));
    }, failure => current && setState({ busy: false, failure: failureText(failure, 'Não foi possível contar a urna.') }));
    return () => { current = false; };
  }, [training.id, rule, chances]);

  const units = useMemo(() => (preview?.units ?? []).filter(unit => mode === 'Company' || unit.unitId !== null), [preview, mode]);
  const chosen = units.filter(unit => marked?.has(unitKey(unit.unitId)));
  const urns = mode === 'Unit' ? chosen.filter(unit => unit.eligible > 0).length : (chosen.some(unit => unit.eligible > 0) ? 1 : 0);
  const eligible = chosen.reduce((sum, unit) => sum + unit.eligible, 0);
  const toggle = (key: string) => setMarked(previous => {
    const next = new Set(previous);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });

  const start = async () => {
    if (!preview) return;
    setState({ busy: true, failure: '' });
    try {
      onStarted((await startDraw({
        sipatEventId: training.id, mode, rule, chances, prizes, unitIds: chosenUnitIds(preview, mode, marked),
        prizeNames: list.map(prize => prize.name.trim()), prizePhotos: list.map(prize => prize.photo),
      })).id);
    } catch (failure) { setState({ busy: false, failure: failureText(failure, 'Não foi possível começar o sorteio.') }); }
  };

  return <Page>
    <Button className="justify-self-start" onClick={onBack} size="sm" variant="ghost"><ArrowLeft aria-hidden="true" />Todos os treinamentos</Button>
    <PageHeader description="Um sorteio feito agora, por você. A urna fica guardada quando o sorteio começa: depois, quem entrou não muda." eyebrow="Sorteio avulso" title={training.title} />

    <section className="grid gap-3 rounded-lg bg-card p-5 shadow-card">
      <h2 className="m-0 text-base font-semibold">Como separar</h2>
      <Options name="draw-mode" onChange={setMode} options={modes} value={mode} />

      <h2 className="m-0 mt-2 text-base font-semibold">Quem participa</h2>
      <Options name="draw-rule" onChange={setRule} options={rules} value={rule} />

      <h2 className="m-0 mt-2 text-base font-semibold">Chances</h2>
      <Options name="draw-chances" onChange={setChances} options={chancesOptions} value={chances} />

      <div className="mt-2"><PrizesEditor list={list} onChange={setList} unit={mode === 'Unit'} /></div>
    </section>

    <div className="rounded-lg bg-card p-5 shadow-card"><UnitsChooser chances={chances} marked={marked} mode={mode} onToggle={toggle} preview={preview} /></div>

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
