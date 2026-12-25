import { Ban, Check } from 'lucide-react';
import { Fragment, useContext, useState } from 'react';
import { BuddyBrandContext, sipatBrand, type BuddyBrand } from '@/branding';
import { chosen, coverOf, matters } from '@/learning/buddy/assembly';
import { BuddyPicture } from '@/learning/buddy/BuddyPicture';
import { draws3d, savesData } from '@/learning/buddy/device';
import { shownColor } from '@/learning/buddy/light';
import { changeLook } from '@/learning/buddy/look';
import { closeUps, type PicturedField } from '@/learning/buddy/shots';
import type { Choice, Hair, Outfit } from '@/learning/buddy/traits/choice';
import { fields, marks, type Look } from '@/learning/buddy/traits/fields';
import { cn } from '@/lib/utils';
import { Segmented } from '@/ranking/Stage';
import { chooseWithArrows } from './arrows';
import { fieldLabels, type Chosen, type Subject } from './subjects';
import { trying } from './trying';

const covers = { hat: 'O capacete cobre.', cloth: 'O pano cobre.', hair: 'O cabelo cobre as orelhas.' };
const hairGroups: { value: Hair['group']; label: string }[] = [
  { value: 'curto', label: 'Curtos' }, { value: 'medio', label: 'Médios' }, { value: 'longo', label: 'Compridos' }, { value: 'pano', label: 'Panos e lenços' },
];
const isPictured = (field: Chosen): field is PicturedField => field in closeUps && field !== 'skin';
const groupOf = (hair: string) => chosen(fields.hair, hair).group;
const focused = 'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)';

interface Pickable {
  label: string; picked: boolean; onPick: () => void;
  /** Tab stops at it: at one of each group, the chosen one; the arrows go to the others (arrows.ts) */
  reached: boolean;
}

/** One thing to choose, seen on the person: the character with it on, or its name where the device does not draw it. */
function Picture({ look, field, label, picked, reached, onPick }: { look: Look; field: PicturedField } & Pickable) {
  const [drawn, setDrawn] = useState(() => draws3d() && !savesData());
  return <button aria-checked={picked} aria-label={label} onClick={onPick} role={field === 'marks' ? 'checkbox' : 'radio'} tabIndex={reached ? 0 : -1} title={label} type="button"
    className={cn('relative m-0 grid cursor-pointer place-items-center overflow-hidden rounded-2xl border-0 p-0 text-white transition-[background-color,box-shadow] duration-150', focused,
      field === 'outfit' ? 'aspect-[3/4]' : 'aspect-square', picked ? 'bg-white/24 ring-[3px] ring-white' : 'bg-white/10 ring-1 ring-white/10 hover:bg-white/18')}>
    {drawn
      ? <BuddyPicture look={look} onFail={() => setDrawn(false)} shot={closeUps[field]} />
      : <span className="px-1 text-center text-xs leading-tight font-semibold">{label}</span>}
    {picked && <span className="absolute right-1 bottom-1 grid size-5 place-items-center rounded-full bg-white text-(--rank-ink)"><Check aria-hidden="true" className="size-3.5" strokeWidth={3.5} /></span>}
  </button>;
}

/** What a colour looks like on the character; the company's is the company's own. */
const swatchOf = (field: Chosen, choice: Choice, brand: BuddyBrand) =>
  choice.id === 'empresa' ? (field === 'tie' ? brand.accent : brand.primary) : choice.color && shownColor(choice.color);

function Swatch({ color, label, picked, reached, onPick }: { color?: string } & Pickable) {
  return <button aria-checked={picked} aria-label={label} onClick={onPick} role="radio" style={{ backgroundColor: color }} tabIndex={reached ? 0 : -1} title={label} type="button"
    className={cn('m-0 grid size-10 cursor-pointer place-items-center rounded-full border-0 p-0 ring-2 ring-offset-2 ring-offset-(--rank-mid) transition-[box-shadow,transform] duration-150', focused,
      picked ? 'scale-108 ring-white' : 'ring-white/15 hover:ring-white/45', !color && 'bg-white/10 text-white/70')}>
    {picked
      ? <Check aria-hidden="true" className="size-4 text-white drop-shadow-[0_1px_2px_rgb(0_0_0/75%)]" strokeWidth={3} />
      : !color && <Ban aria-hidden="true" className="size-4" />}
  </button>;
}

/** One field of the subject: what it is called, what is chosen of it, and everything there is to choose. */
function FieldChoice({ look, field, onChange }: { look: Look; field: Chosen; onChange: (next: Look) => void }) {
  const brand = useContext(BuddyBrandContext) ?? sipatBrand;
  // going through the hairs of another length does not change the one that is worn; wearing another opens its own
  const worn = groupOf(look.hair);
  const [seen, setSeen] = useState({ worn, group: worn });
  if (seen.worn !== worn) setSeen({ worn, group: worn });

  const several = field === 'marks';
  const all: Choice[] = several ? marks : fields[field];
  const list = field === 'hair' ? fields.hair.filter(hair => hair.group === seen.group) : all;
  const isPicked = (id: string) => (several ? look.marks.includes(id) : look[field] === id);
  const pick = (id: string) => onChange(!several ? changeLook(look, field, id)
    : { ...look, marks: isPicked(id) ? look.marks.filter(mark => mark !== id) : [...look.marks, id] });
  // each clothes has its own name for what can be painted on it
  const named: Partial<Record<Chosen, string>> | undefined = chosen(fields.outfit as Outfit[], look.outfit).names;
  const label = named?.[field] ?? fieldLabels[field];
  const cover = several ? null : coverOf(look, field);
  const stop = list.find(choice => isPicked(choice.id)) ?? list[0];
  const pickable = (choice: Choice): Pickable => ({ label: choice.label, picked: isPicked(choice.id), reached: several || choice === stop, onPick: () => pick(choice.id) });

  return <div aria-label={label} className="grid min-w-0 gap-2.5" onKeyDown={several ? undefined : chooseWithArrows} role={several ? 'group' : 'radiogroup'}>
    <p className="m-0 flex flex-wrap items-baseline gap-x-2 font-display text-[0.9375rem] leading-snug font-bold text-white">
      {label}<span className="text-sm font-medium text-white/65">{cover ? covers[cover]
        : all.filter(choice => isPicked(choice.id)).map((choice, at) => <Fragment key={choice.id}>{at > 0 && ', '}<span>{choice.label}</span></Fragment>)}</span>
    </p>
    {field === 'hair' && <div className="justify-self-start"><Segmented label="Comprimento" onChange={group => setSeen({ worn, group })} options={hairGroups} size="sm" value={seen.group} /></div>}
    {isPictured(field)
      ? <div className={cn('grid gap-2', field === 'outfit' ? 'grid-cols-[repeat(auto-fill,minmax(5.5rem,1fr))]' : 'grid-cols-[repeat(auto-fill,minmax(4.5rem,1fr))]')}>
        {list.map(choice => <Picture field={field} key={choice.id} look={trying(look, field, choice.id)} {...pickable(choice)} />)}
      </div>
      : <div className="flex flex-wrap gap-2.5 p-1">
        {list.map(choice => <Swatch color={swatchOf(field, choice, brand)} key={choice.id} {...pickable(choice)} />)}
      </div>}
  </div>;
}

/** Everything there is to choose of a subject. A colour of something that is not worn is left out. */
export function Choices({ look, subject, onChange }: { look: Look; subject: Subject; onChange: (next: Look) => void }) {
  return <div aria-label={subject.label} className="grid min-w-0 gap-6" id="avatar-choices" key={subject.id} role="tabpanel">
    {subject.fields.filter(field => field === 'marks' || matters(look, field)).map(field => <FieldChoice field={field} key={field} look={look} onChange={onChange} />)}
  </div>;
}
