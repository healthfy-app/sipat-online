import type { ReactNode } from 'react';
import { inWords, type DelegatePerson } from './delegation';

/** Many people at once: each one their own unit, or all of them the ones marked (`children`). */
export function EachOrAllUnits({ own, without, onOwn, children }: {
  own: boolean;
  /** Who has no unit of their own to coordinate. */
  without: DelegatePerson[]; onOwn: (own: boolean) => void; children: ReactNode;
}) {
  return <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
    <legend className="mb-2 p-0 text-sm font-semibold">O que cada pessoa vai coordenar?</legend>
    <label className="m-0 flex cursor-pointer items-start gap-2.5 text-sm">
      <input checked={own} className="mt-0.5 size-4 shrink-0 accent-primary" name="which" onChange={() => onOwn(true)} type="radio" />
      <span className="grid"><strong className="font-semibold">Cada uma coordena a própria unidade</strong>
        {own && without.length > 0 && <span className="text-xs text-muted-foreground">Ficam de fora, sem unidade: <span data-no-translate>{inWords(without.slice(0, 6).map(person => person.name))}</span>{without.length > 6 ? ` e mais ${without.length - 6}` : ''}.</span>}
      </span>
    </label>
    <label className="m-0 flex cursor-pointer items-start gap-2.5 text-sm">
      <input checked={!own} className="mt-0.5 size-4 shrink-0 accent-primary" name="which" onChange={() => onOwn(false)} type="radio" />
      <strong className="font-semibold">Todas nestas unidades</strong>
    </label>
    {!own && children}
  </fieldset>;
}
