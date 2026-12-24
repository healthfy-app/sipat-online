import { MapPinned } from 'lucide-react';
import { Button } from '@/components/ui/button';

/** Who coordinates a unit, and the way to change it. */
export function UnitCoordinators({ unit, coordinators, busy, onChoose }: {
  unit: string; coordinators: { name: string }[]; busy: boolean; onChoose: () => void;
}) {
  return <p className="m-0 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
    <MapPinned aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
    <span className="text-muted-foreground">{coordinators.length > 1 ? 'Coordenadores:' : 'Coordenador:'}</span>
    <span className={coordinators.length === 0 ? 'text-warning' : 'font-medium'} data-no-translate={coordinators.length > 0 || undefined}>{coordinators.map(person => person.name).join(' · ') || 'ninguém ainda'}</span>
    <Button aria-label={`${coordinators.length === 0 ? 'Escolher' : 'Mudar'} quem coordena ${unit}`} disabled={busy} onClick={onChoose} size="sm" variant="ghost">{coordinators.length === 0 ? '+ escolher' : 'Mudar'}</Button>
  </p>;
}
