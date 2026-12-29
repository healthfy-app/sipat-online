import { ChevronDown } from 'lucide-react';
import { Fragment, useContext, useState } from 'react';
import { BuddyBrandContext, sipatBrand, type BuddyBrand } from '@/branding';
import { chosen, coverOf, matters } from '@/learning/buddy/assembly';
import { shownColor } from '@/learning/buddy/light';
import { changeLook } from '@/learning/buddy/look';
import { closeUps, type PicturedField } from '@/learning/buddy/shots';
import type { Choice, Hair, Outfit } from '@/learning/buddy/traits/choice';
import { fields, marks, type Look } from '@/learning/buddy/traits/fields';
import { cn } from '@/lib/utils';
import { Segmented } from '@/ranking/Stage';
import { chooseWithArrows } from './arrows';
import { MoreTile, Picture, Swatch, type Pickable } from './Option';
import { fieldLabels, type Chosen, type Subject } from './subjects';
import { trying } from './trying';
import { useShortList } from './useShortList';

const covers = { hat: 'O capacete cobre.', cloth: 'O pano cobre.', hair: 'O cabelo cobre as orelhas.' };
const hairGroups: { value: Hair['group']; label: string }[] = [
  { value: 'curto', label: 'Curto' }, { value: 'medio', label: 'Médio' }, { value: 'longo', label: 'Comprido' }, { value: 'pano', label: 'Lenço' },
];
/** What is chosen by looking at the person with it on. The tones of skin only where all of them fit at once: on a phone they are colours. */
const isPictured = (field: Chosen): field is PicturedField => field in closeUps && (field !== 'skin' || window.matchMedia('(min-width: 64rem)').matches);
const groupOf = (hair: string) => chosen(fields.hair, hair).group;

/** What a colour looks like on the character; the company's is the company's own. */
const swatchOf = (field: Chosen, choice: Choice, brand: BuddyBrand) =>
  choice.id === 'empresa' ? (field === 'tie' ? brand.accent : brand.primary) : choice.color && shownColor(choice.color);

/** Each clothes has its own name for what can be painted on it. */
const labelOf = (look: Look, field: Chosen): string => {
  const names: Partial<Record<Chosen, string>> | undefined = chosen(fields.outfit as Outfit[], look.outfit).names;
  return names?.[field] ?? fieldLabels[field];
};

/** What is chosen of a question, by its name, or why it is not seen. A tone of skin has a number, which says nothing. */
function Answer({ look, field, picked }: { look: Look; field: Chosen; picked: Choice[] }) {
  if (field === 'skin') return null;
  const cover = field === 'marks' ? null : coverOf(look, field);
  return <span className="text-base font-medium text-white/70">{cover ? covers[cover]
    : picked.map((choice, at) => <Fragment key={choice.id}>{at > 0 && ', '}<span>{choice.label}</span></Fragment>)}</span>;
}

/** One question: what is chosen, by its name, and what there is to choose. */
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

  const { shown, rest, everything, toggle } = useShortList(list, field, several ? '' : look[field]);
  const stop = shown.find(choice => isPicked(choice.id)) ?? shown[0];
  const label = labelOf(look, field);
  const pickable = (choice: Choice): Pickable => ({ label: choice.label, picked: isPicked(choice.id), reached: several || choice === stop, onPick: () => pick(choice.id) });
  const pictured = isPictured(field);

  return <div className="grid min-w-0 gap-3">
    <p className="m-0 flex flex-wrap items-baseline gap-x-2 font-display text-lg leading-snug font-bold text-white">
      {label}<Answer field={field} look={look} picked={all.filter(choice => isPicked(choice.id))} />
    </p>
    {field === 'hair' && <div className="sm:justify-self-start"><Segmented fills label="Tipo de cabelo" onChange={group => setSeen({ worn, group })} options={hairGroups} value={seen.group} /></div>}
    <div className={cn('grid', pictured ? (field === 'skin' ? 'grid-cols-4 gap-3' : 'grid-cols-3 gap-x-3 gap-y-4') : 'grid-cols-6 justify-items-center gap-y-3 py-1 sm:grid-cols-8')}>
      <div aria-label={label} className="contents" onKeyDown={several ? undefined : chooseWithArrows} role={several ? 'group' : 'radiogroup'}>
        {shown.map(choice => (pictured
          ? <Picture field={field} key={choice.id} look={trying(look, field, choice.id)} {...pickable(choice)} />
          : <Swatch color={swatchOf(field, choice, brand)} key={choice.id} {...pickable(choice)} />))}
      </div>
      {rest && <MoreTile onClick={toggle} open={everything} round={!pictured} />}
    </div>
  </div>;
}

/** What is asked of a subject, and the rest of it for who touches "Mais opções". A colour of something that is not worn is left out. */
export function Choices({ look, subject, onChange }: { look: Look; subject: Subject; onChange: (next: Look) => void }) {
  const [open, setOpen] = useState(false);
  const asked = (field: Chosen) => field === 'marks' || matters(look, field);
  const more = subject.more.filter(asked);
  const question = (field: Chosen) => <FieldChoice field={field} key={field} look={look} onChange={onChange} />;
  return <div aria-label={subject.label} className="grid min-w-0 gap-7" id="avatar-choices" role="tabpanel">
    {subject.fields.filter(asked).map(question)}
    {more.length > 0 && <button aria-expanded={open} onClick={() => setOpen(!open)} type="button"
      className="m-0 flex min-h-16 w-full cursor-pointer items-center justify-between gap-4 rounded-2xl border-0 bg-white/8 px-5 py-3 text-left text-white ring-1 ring-white/14 transition-colors duration-150 ring-inset hover:bg-white/14 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)">
      <span className="grid min-w-0 gap-0.5">
        <span className="font-display text-[1.0625rem] font-bold">{open ? 'Menos opções' : 'Mais opções'}</span>
        <span className="text-[0.9375rem] leading-snug text-white/70">{more.map((field, at) => <Fragment key={field}>{at > 0 && ', '}<span>{labelOf(look, field)}</span></Fragment>)}</span>
      </span>
      <ChevronDown aria-hidden="true" className={cn('size-6 shrink-0 transition-transform duration-200', open && 'rotate-180')} />
    </button>}
    {open && more.map(question)}
  </div>;
}
