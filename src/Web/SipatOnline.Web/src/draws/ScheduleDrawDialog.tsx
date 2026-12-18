import { CalendarClock, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { deleteScheduledDraw, previewDraw, saveScheduledDraw, type Draw, type DrawChances, type DrawMode, type DrawPreview, type DrawRule } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { blankPrize, chosenUnitIds, Options, PrizesEditor, prizesOf, unitKey, UnitsChooser, type Prize } from './drawForm';
import { chancesOptions, failureText, modes, rules } from './drawWords';

/** A saved day of the training, as the draw can be put on it. */
export interface ScheduleDay { id: string; label: string; date: string }

const select = 'h-10 w-full rounded-md border border-input bg-background px-3 text-sm focus-visible:outline-2 focus-visible:outline-ring';

/**
 * A draw set ahead on a day of the training: its name, the day and the hour, and the same rules and prizes of any draw.
 * The platform draws it by itself at that hour and publishes the winners; until then it can be changed or taken out.
 */
export default function ScheduleDrawDialog({ sipatEventId, days, dayId, draw, onClose, onSaved }: {
  sipatEventId: string; days: ScheduleDay[]; dayId: string; draw: Draw | null; onClose: () => void; onSaved: () => void;
}) {
  const [name, setName] = useState(draw?.name ?? '');
  const [day, setDay] = useState(draw?.day?.id ?? dayId);
  const [time, setTime] = useState(draw?.time ?? '16:00');
  const [mode, setMode] = useState<DrawMode>(draw?.mode ?? 'Company');
  const [rule, setRule] = useState<DrawRule>(draw?.rule ?? 'Completed');
  const [chances, setChances] = useState<DrawChances>(draw?.chances ?? 'One');
  const [list, setList] = useState<Prize[]>(() => (draw ? prizesOf(draw.prizeList) : [blankPrize()]));
  const [preview, setPreview] = useState<DrawPreview | null>(null);
  const [marked, setMarked] = useState<Set<string> | null>(null);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });

  useEffect(() => {
    let current = true;
    previewDraw(sipatEventId, rule, chances, day).then(next => {
      if (!current) return;
      setPreview(next);
      // a draw being changed starts with its own units; a new one with all of them
      setMarked(previous => previous ?? new Set(draw && draw.unitIds.length > 0 ? draw.unitIds : next.units.map(unit => unitKey(unit.unitId))));
    }, failure => current && setState({ busy: false, failure: failureText(failure, 'Não foi possível contar a urna.') }));
    return () => { current = false; };
  }, [sipatEventId, rule, chances, day, draw]);

  const toggle = (key: string) => setMarked(previous => {
    const next = new Set(previous);
    if (next.has(key)) next.delete(key); else next.add(key);
    return next;
  });
  const ready = name.trim().length > 0 && /^\d{2}:\d{2}$/.test(time) && list.every(prize => prize.name.trim()) && preview !== null;

  const run = async (action: () => Promise<unknown>) => {
    setState({ busy: true, failure: '' });
    try { await action(); onSaved(); }
    catch (failure) { setState({ busy: false, failure: failureText(failure, 'Não foi possível salvar o sorteio.') }); }
  };
  const save = () => run(() => saveScheduledDraw({
    sipatEventId, id: draw?.id ?? null, name: name.trim(), dayId: day, time, mode, rule, chances,
    unitIds: preview ? chosenUnitIds(preview, mode, marked) : [], prizeNames: list.map(prize => prize.name.trim()), prizePhotos: list.map(prize => prize.photo),
  }));
  const remove = () => { if (draw && window.confirm(`Tirar o sorteio "${draw.name}" deste treinamento?`)) void run(() => deleteScheduledDraw(draw.id)); };

  return <Dialog busy={state.busy} description="Na hora marcada, a plataforma sorteia sozinha e publica os ganhadores para todos." onClose={onClose} size="lg"
    title={draw ? 'Sorteio programado' : 'Programar sorteio'}>
    <div className="grid max-h-[70vh] gap-5 overflow-y-auto pr-1">
      <div className="grid gap-3 sm:grid-cols-[1fr_12rem_8rem]">
        <label className="m-0 grid gap-1.5 text-sm font-medium">Nome do sorteio
          <Input maxLength={80} onChange={event => setName(event.target.value)} placeholder="Ex.: Sorteio do Kit EPI" value={name} />
        </label>
        <label className="m-0 grid gap-1.5 text-sm font-medium">Dia
          <select className={select} onChange={event => { setDay(event.target.value); }} value={day}>
            {days.map(item => <option key={item.id} value={item.id}>{item.label}</option>)}
          </select>
        </label>
        <label className="m-0 grid gap-1.5 text-sm font-medium">Hora
          <Input className="tabular-nums" onChange={event => setTime(event.target.value)} step={300} type="time" value={time} />
        </label>
      </div>
      <p className="-mt-3 mb-0 inline-flex items-center gap-1.5 text-xs text-muted-foreground">
        <CalendarClock aria-hidden="true" className="size-3.5" />Horário de Brasília. Quem concluiu conta os dias até o dia do sorteio.
      </p>

      <div className="grid gap-3">
        <h2 className="m-0 text-base font-semibold">Como separar</h2>
        <Options name="schedule-mode" onChange={setMode} options={modes} value={mode} />
        <h2 className="m-0 mt-1 text-base font-semibold">Quem participa</h2>
        <Options name="schedule-rule" onChange={setRule} options={rules} value={rule} />
        <h2 className="m-0 mt-1 text-base font-semibold">Chances</h2>
        <Options name="schedule-chances" onChange={setChances} options={chancesOptions} value={chances} />
      </div>

      <PrizesEditor compact list={list} onChange={setList} unit={mode === 'Unit'} />
      <UnitsChooser chances={chances} marked={marked} mode={mode} onToggle={toggle} preview={preview} />
    </div>
    {state.failure && <p className="mt-3 mb-0 text-sm font-medium text-destructive" role="alert">{state.failure}</p>}
    <DialogActions className="mt-4">
      {draw && <Button className={cn('mr-auto text-destructive hover:text-destructive')} disabled={state.busy} onClick={remove} variant="ghost"><Trash2 aria-hidden="true" />Tirar sorteio</Button>}
      <Button disabled={state.busy} onClick={onClose} variant="outline">Cancelar</Button>
      <Button disabled={state.busy || !ready} onClick={() => void save()}>{state.busy ? 'Salvando...' : draw ? 'Salvar sorteio' : 'Programar sorteio'}</Button>
    </DialogActions>
  </Dialog>;
}
