import type { DrawChances, DrawMode, DrawPreview, DrawRule } from '@/api';
import { Options, UnitsChooser } from './drawForm';
import { alert } from './drawStepStyles';
import { chancesOptions, modes, rules } from '@/draws/drawWords';

const heading = 'm-0 text-base font-semibold';

/** The second step of a draw: who takes part. */
export function DrawPeopleStep({ rule, onRule, chances, onChances, mode, onMode, preview, marked, onToggle, unitsMissing }: {
  rule: DrawRule;
  onRule: (rule: DrawRule) => void;
  chances: DrawChances;
  onChances: (chances: DrawChances) => void;
  mode: DrawMode;
  onMode: (mode: DrawMode) => void;
  preview: DrawPreview | null;
  marked: Set<string> | null;
  onToggle: (key: string) => void;
  unitsMissing: boolean;
}) {
  return <>
    <section className="grid gap-2.5"><h2 className={heading}>Quem participa</h2><Options name="draw-rule" onChange={onRule} options={rules} value={rule} /></section>
    <section className="grid gap-2.5"><h2 className={heading}>Chances</h2><Options name="draw-chances" onChange={onChances} options={chancesOptions} value={chances} /></section>
    <section className="grid gap-2.5"><h2 className={heading}>Como separar</h2><Options name="draw-mode" onChange={onMode} options={modes} value={mode} /></section>
    <UnitsChooser chances={chances} marked={marked} mode={mode} onToggle={onToggle} preview={preview} />
    {unitsMissing && <p className={alert} role="alert">Marque pelo menos uma unidade.</p>}
  </>;
}
