import { ArrowLeft, ArrowRight, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import {
  deleteScheduledDraw, previewDraw, saveScheduledDraw, startDraw, type Draw, type DrawChances, type DrawMode, type DrawPreview, type DrawRule,
} from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { blankPrize, chosenUnitIds, Options, PrizesEditor, prizesOf, unitKey, UnitsChooser, type Prize } from './drawForm';
import DrawSteps from './DrawSteps';
import { DrawWhen, type When } from './DrawWhen';
import { chancesOptions, modes, rules } from './drawWords';
import { brasiliaInstant } from '@/draws/drawWords';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

const STEPS = ['Prêmios', 'Quem participa', 'Quando'];
const heading = 'm-0 text-base font-semibold';
const alert = 'm-0 text-sm font-medium text-destructive';

/**
 * A draw of a training, made in three short steps: the prizes, who takes part, and when. New, or one that still waits
 * being changed (and taken out). "When" is an hour on a day of the training, or on none yet (it is kept, to be put on a
 * day later); where `live` allows, it can also be drawn now, by hand. A step with something missing says what.
 */
export default function DrawEditor({ training, draw = null, dayId = null, live = false, preferLive = false, onClose, onChanged, onStarted }: {
  training: { id: string; title: string }; draw?: Draw | null;
  /** The day a new one starts on, when it was opened from a day. */
  dayId?: string | null;
  /** Offers "Agora, ao vivo"; chosen from the start with `preferLive` (a training that ended has no day left). */
  live?: boolean; preferLive?: boolean;
  onClose: () => void;
  /** Saved or taken out. */
  onChanged: () => void;
  /** Started by hand: the draw to go on with. */
  onStarted?: (id: string) => void;
}) {
  const [at, setAt] = useState({ step: 0, back: false });
  const [name, setName] = useState(draw?.name ?? '');
  const [list, setList] = useState<Prize[]>(() => (draw ? prizesOf(draw.prizeList) : [blankPrize()]));
  const [mode, setMode] = useState<DrawMode>(draw?.mode ?? 'Company');
  const [rule, setRule] = useState<DrawRule>(draw?.rule ?? 'Completed');
  const [chances, setChances] = useState<DrawChances>(draw?.chances ?? 'One');
  const [when, setWhen] = useState<When>({ now: live && preferLive, dayId: draw?.day?.id ?? dayId, time: draw?.time ?? '16:00' });
  const [preview, setPreview] = useState<DrawPreview | null>(null);
  const [marked, setMarked] = useState<Set<string> | null>(null);
  // the step was tried with something missing: what is missing shows
  const [tried, setTried] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });
  const step = at.step;

  // set ahead on a day, the urn counts the days up to that one; by hand, all of them
  const countedDay = when.now ? null : when.dayId;
  useEffect(() => {
    let current = true;
    previewDraw(training.id, rule, chances, countedDay ?? undefined).then(next => {
      if (!current) return;
      setPreview(next);
      // a draw being changed starts with its own units; a new one with all of them
      setMarked(previous => previous ?? new Set(draw && draw.unitIds.length > 0 ? draw.unitIds : next.units.map(unit => unitKey(unit.unitId))));
      // a day taken out of the training since: the draw goes back to having none
      setWhen(previous => (previous.dayId && !next.days.some(day => day.id === previous.dayId) ? { ...previous, dayId: null } : previous));
    }, failure => current && setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível contar a urna.') }));
    return () => { current = false; };
  }, [training.id, rule, chances, countedDay, draw]);

  const units = useMemo(() => (preview?.units ?? []).filter(unit => mode === 'Company' || unit.unitId !== null), [preview, mode]);
  const chosen = units.filter(unit => marked?.has(unitKey(unit.unitId)));
  const eligible = chosen.reduce((sum, unit) => sum + unit.eligible, 0);
  // by hand, an urn with nobody is not drawn; set ahead, each marked unit may have people by then
  const urns = when.now ? chosen.filter(unit => unit.eligible > 0).length : chosen.length;
  const day = preview?.days.find(item => item.id === when.dayId) ?? null;
  const past = !when.now && !!day?.date && /^\d{2}:\d{2}$/.test(when.time) && brasiliaInstant(day.date, when.time) <= Date.now();
  const missing = {
    name: name.trim().length === 0,
    prizes: list.some(prize => prize.name.trim().length === 0),
    units: preview !== null && chosen.length === 0 && (mode === 'Unit' || units.length > 0),
    time: !when.now && !/^\d{2}:\d{2}$/.test(when.time),
    nobody: when.now && eligible === 0,
  };
  const ready = [!missing.name && !missing.prizes, preview !== null && !missing.units, preview !== null && !missing.time && !past && !missing.nobody];

  const toggle = (key: string) => setMarked(previous => {
    const next = new Set(previous);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });
  const go = (to: number) => {
    // forward only past steps with nothing missing: the first one that lacks something is where it stops
    const stop = ready.findIndex((ok, index) => index < to && !ok);
    const target = stop === -1 ? to : stop;
    setTried(stop !== -1);
    setState(previous => ({ ...previous, failure: '' }));
    setAt({ step: target, back: target < step });
  };

  const finish = async () => {
    if (!preview) return;
    setState({ busy: true, failure: '' });
    const rest = {
      sipatEventId: training.id, mode, rule, chances, unitIds: chosenUnitIds(preview, mode, marked),
      prizeNames: list.map(prize => prize.name.trim()), prizePhotos: list.map(prize => prize.photo),
    };
    try {
      if (when.now) onStarted?.((await startDraw({ ...rest, prizes: list.length, name: name.trim() })).id);
      else {
        await saveScheduledDraw({ ...rest, id: draw?.id ?? null, name: name.trim(), dayId: when.dayId, time: when.time });
        onChanged();
      }
    } catch (failure) { setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível salvar o sorteio.') }); }
  };
  const next = () => {
    if (!ready[step]) { setTried(true); return; }
    if (step < STEPS.length - 1) go(step + 1); else void finish();
  };
  const remove = async () => {
    if (!draw) return;
    setState({ busy: true, failure: '' });
    try { await deleteScheduledDraw(draw.id); onChanged(); }
    catch (failure) { setRemoving(false); setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível tirar o sorteio.') }); }
  };

  const last = step === STEPS.length - 1;
  const action = !last ? 'Continuar' : when.now ? (state.busy ? 'Começando...' : 'Começar o sorteio') : state.busy ? 'Salvando...' : draw ? 'Salvar sorteio' : 'Criar sorteio';

  return <Dialog busy={state.busy} description={<span data-no-translate>{training.title}</span>} onClose={onClose} size="lg" title={draw ? 'Editar sorteio' : 'Novo sorteio'}>
    <div className="grid gap-6">
      <DrawSteps current={step} labels={STEPS} onGo={go} />
      <div className={cn('grid gap-5', at.back ? 'motion-safe:*:animate-step-back' : 'motion-safe:*:animate-step-next',
        '*:nth-2:[animation-delay:45ms] *:nth-3:[animation-delay:90ms] *:nth-4:[animation-delay:135ms]')} key={step}>
        {step === 0 && <>
          <Field error={tried && missing.name ? 'Dê um nome ao sorteio.' : undefined} hint="É como ele aparece para todos, na tela do sorteio e nos dias do treinamento." htmlFor="draw-name" label="Nome do sorteio">
            <Input aria-invalid={(tried && missing.name) || undefined} data-autofocus id="draw-name" maxLength={limits.drawName} onChange={event => setName(event.target.value)} placeholder="Ex.: Sorteio do Kit EPI" value={name} />
          </Field>
          <PrizesEditor compact list={list} onChange={setList} unit={mode === 'Unit'} />
          {tried && missing.prizes && <p className={alert} role="alert">Dê um nome a cada prêmio, ou tire os que sobram.</p>}
        </>}
        {step === 1 && <>
          <section className="grid gap-2.5"><h2 className={heading}>Quem participa</h2><Options name="draw-rule" onChange={setRule} options={rules} value={rule} /></section>
          <section className="grid gap-2.5"><h2 className={heading}>Chances</h2><Options name="draw-chances" onChange={setChances} options={chancesOptions} value={chances} /></section>
          <section className="grid gap-2.5"><h2 className={heading}>Como separar</h2><Options name="draw-mode" onChange={setMode} options={modes} value={mode} /></section>
          <UnitsChooser chances={chances} marked={marked} mode={mode} onToggle={toggle} preview={preview} />
          {tried && missing.units && <p className={alert} role="alert">Marque pelo menos uma unidade.</p>}
        </>}
        {step === 2 && <DrawWhen byUnit={mode === 'Unit'} days={preview?.days ?? []} eligible={eligible} live={live && !draw} onChange={setWhen} past={past}
          prizes={list.length} urns={urns} when={when} />}
      </div>
    </div>

    {/* the buttons stay in sight while a long step scrolls */}
    <footer className="sticky bottom-0 z-10 -mx-5 -mb-5 mt-6 flex flex-wrap items-center justify-end gap-2 border-t border-border bg-card px-5 py-4">
      {state.failure && <p className={cn(alert, 'basis-full')} role="alert">{state.failure}</p>}
      {removing ? <>
        <p className="m-0 mr-auto text-sm font-medium">Tirar este sorteio do treinamento?</p>
        <Button disabled={state.busy} onClick={() => setRemoving(false)} variant="outline">Não, manter</Button>
        <Button disabled={state.busy} onClick={() => void remove()} variant="danger">{state.busy ? 'Tirando...' : 'Tirar sorteio'}</Button>
      </> : <>
        {draw && <Button className="mr-auto text-destructive hover:bg-destructive-soft hover:text-destructive" disabled={state.busy} onClick={() => setRemoving(true)} variant="ghost"><Trash2 aria-hidden="true" />Tirar sorteio</Button>}
        {step === 0
          ? <Button disabled={state.busy} onClick={onClose} variant="outline">Cancelar</Button>
          : <Button disabled={state.busy} onClick={() => go(step - 1)} variant="outline"><ArrowLeft aria-hidden="true" />Voltar</Button>}
        <Button className={cn(last && when.now && 'bg-signal text-forest-deep hover:bg-signal/90')} disabled={state.busy || (step > 0 && preview === null)} onClick={next}>
          {action}{!last && <ArrowRight aria-hidden="true" />}
        </Button>
      </>}
    </footer>
  </Dialog>;
}
