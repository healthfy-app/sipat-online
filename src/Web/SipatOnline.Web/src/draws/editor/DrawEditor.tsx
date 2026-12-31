import { useState } from 'react';
import { deleteScheduledDraw, saveScheduledDraw, startDraw, type Draw } from '@/api';
import { Dialog } from '@/components/ui/dialog';
import { useHeldDrill } from '@/drill/useHeldDrill';
import { cn } from '@/lib/utils';
import UrnDrill from '../urn/UrnDrill';
import { urnAheadStep } from '../urn/urnSteps';
import { DrawEditorFooter } from './DrawEditorFooter';
import { DrawPeopleStep } from './DrawPeopleStep';
import { DrawPrizesStep } from './DrawPrizesStep';
import { drawReadiness } from './drawReadiness';
import { chosenUnitIds } from './drawUnits';
import DrawSteps from './DrawSteps';
import { DrawWhen } from './DrawWhen';
import { useDrawForm } from './useDrawForm';
import { useUrn } from './useUrn';
import { getErrorMessage } from '@/lib/errorMessage';

const STEPS = ['Prêmios', 'Quem participa', 'Quando'];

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
  const form = useDrawForm(draw, dayId, live && preferLive);
  const { name, setName, list, setList, mode, setMode, rule, setRule, chances, setChances, when, setWhen } = form;
  // the step was tried with something missing: what is missing shows
  const [tried, setTried] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });
  const step = at.step;
  const { preview, marked, toggle } = useUrn({ trainingId: training.id, draw, rule, chances, when, setWhen, setState });
  const { eligible, urns, past, missing, ready } = drawReadiness(form, preview, marked);
  const drill = useHeldDrill();
  const chosen = preview ? { sipatEventId: training.id, rule, chances, dayId: when.now ? null : when.dayId, unitIds: chosenUnitIds(preview, mode, marked) } : undefined;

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

  return <Dialog busy={state.busy} description={<span data-no-translate>{training.title}</span>} onClose={onClose} size="lg" title={draw ? 'Editar sorteio' : 'Novo sorteio'}>
    <div className="grid gap-6">
      <DrawSteps current={step} labels={STEPS} onGo={go} />
      <div className={cn('grid gap-5', at.back ? 'motion-safe:*:animate-step-back' : 'motion-safe:*:animate-step-next',
        '*:nth-2:[animation-delay:45ms] *:nth-3:[animation-delay:90ms] *:nth-4:[animation-delay:135ms]')} key={step}>
        {step === 0 && <DrawPrizesStep list={list} name={name} nameMissing={tried && missing.name} onList={setList} onName={setName} prizesMissing={tried && missing.prizes} unit={mode === 'Unit'} />}
        {step === 1 && <DrawPeopleStep chances={chances} marked={marked} mode={mode} onChances={setChances} onMode={setMode} onRule={setRule} onToggle={toggle} preview={preview} rule={rule} unitsMissing={tried && missing.units} />}
        {step === 2 && <DrawWhen byUnit={mode === 'Unit'} days={preview?.days ?? []} eligible={eligible} live={live && !draw} onChange={setWhen} onPeople={() => drill.open(urnAheadStep)} past={past}
          prizes={list.length} urns={urns} when={when} />}
      </div>
    </div>
    <UrnDrill chosen={chosen} drill={drill} />

    <DrawEditorFooter busy={state.busy} editing={!!draw} failure={state.failure} last={last} liveNow={when.now} onBack={() => go(step - 1)}
      onClose={onClose} onKeep={() => setRemoving(false)} onNext={next} onRemove={() => void remove()} onTakeOut={() => setRemoving(true)} removing={removing} step={step} waiting={step > 0 && preview === null} />
  </Dialog>;
}
