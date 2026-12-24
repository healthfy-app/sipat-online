import { Check } from 'lucide-react';
import { useMemo, useState } from 'react';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { cn } from '@/lib/utils';
import { searchCities, type City } from './cities';

/** A city is found by typing its name and picked from the few that match. */
export function CityPicker({ id, cities, picked, onPick, placeholder = 'Campinas' }: {
  id: string; cities: City[]; picked: City | null; onPick: (city: City) => void; placeholder?: string;
}) {
  const [text, setText] = useState('');
  const found = useMemo(() => searchCities(cities, text), [cities, text]);
  return <>
    <Field hint="Escreva o nome. Para cidades de mesmo nome, junte o estado: Bonito MS." htmlFor={id} label="Buscar cidade">
      <Input autoComplete="off" id={id} onChange={event => setText(event.target.value)} placeholder={placeholder} value={text} />
    </Field>
    {text.trim() !== '' && (found.length > 0
      ? <ul aria-label="Cidades encontradas" className="m-0 grid list-none gap-1 p-0">
        {found.map(city => {
          const on = picked?.code === city.code;
          return <li key={city.code}>
            <button aria-pressed={on} className={cn('flex w-full cursor-pointer items-center gap-2 rounded-md border border-transparent bg-transparent px-3 py-2 text-left text-sm transition-colors duration-150 hover:bg-muted',
              on && 'border-primary bg-primary/10 font-semibold')} onClick={() => onPick(city)} type="button">
              <span className="min-w-0 flex-1 truncate" data-no-translate>{city.name}</span>
              <span className="text-xs text-muted-foreground">{city.uf}</span>
              {on && <Check aria-hidden="true" className="size-4 text-primary" />}
            </button>
          </li>;
        })}
      </ul>
      : <p className="m-0 text-sm text-muted-foreground" role="status">Nenhuma cidade com esse nome.</p>)}
  </>;
}
