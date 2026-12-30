import { Plus, Trash2 } from 'lucide-react';
import type { GameGroup } from '@/api';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input, Textarea } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { limits } from '@/lib/limits';

/** The groups of "Separa certo", each with the cards that belong in it. */
export default function GroupsEditor({ groups, onChange }: { groups: GameGroup[]; onChange: (groups: GameGroup[]) => void }) {
  const update = (index: number, change: Partial<GameGroup>) => onChange(groups.map((group, current) => (current === index ? { ...group, ...change } : group)));
  const cards = groups.flatMap(({ items }) => items).map(item => item.trim()).filter(Boolean);
  // a card in two boxes would have two right places
  const repeated = cards.find((card, place) => cards.findIndex(other => other.toLowerCase() === card.toLowerCase()) < place);

  return <div className="grid gap-3">
    <p className="m-0 text-xs leading-relaxed text-muted-foreground">
      {`De ${limits.fewestGroups} a ${limits.mostGroups} caixas, cada uma com as suas cartas. Cada partida sorteia até ${limits.dealtCards} cartas.`} Com os nomes da coleta seletiva (Papel, Plástico, Vidro, Metal, Orgânico), as caixas ganham as cores das lixeiras.
    </p>
    <ol className="m-0 grid list-none grid-cols-2 gap-3 p-0 max-sm:grid-cols-1">
      {groups.map((group, index) => <li className="grid content-start gap-2.5 rounded-lg border border-border bg-card p-3" key={index}>
        <div className="flex items-center gap-2">
          <Input aria-label={`Nome da caixa ${index + 1}`} className="font-semibold" maxLength={limits.shortText} onChange={event => update(index, { label: event.target.value })}
            placeholder={index === 0 ? 'Ex.: Cabeça e rosto' : 'Nome da caixa'} required value={group.label} />
          <Button aria-label={`Remover a caixa ${index + 1}`} disabled={groups.length <= limits.fewestGroups} onClick={() => onChange(groups.filter((_, current) => current !== index))} size="icon-sm" variant="ghost"><Trash2 /></Button>
        </div>
        <Field hint="Uma carta por linha." htmlFor={`game-group-${index}`} label={`Cartas da caixa ${index + 1}`}>
          <Textarea id={`game-group-${index}`} onChange={event => update(index, { items: event.target.value.split('\n') })}
            placeholder={index === 0 ? 'Ex.: Capacete' : undefined} required rows={5} value={group.items.join('\n')} />
        </Field>
      </li>)}
    </ol>
    {repeated && <p className="m-0 text-xs font-medium text-destructive" role="alert">{`A carta “${repeated}” está repetida. Deixe em um lugar só.`}</p>}
    <div className="flex flex-wrap items-center justify-between gap-2">
      {groups.length < limits.mostGroups && <Button onClick={() => onChange([...groups, { label: '', items: [] }])} variant="outline"><Plus /> Adicionar caixa</Button>}
      <span className="text-xs text-muted-foreground tabular-nums">{pluralize(cards.length, 'carta', 'cartas')}</span>
    </div>
  </div>;
}
