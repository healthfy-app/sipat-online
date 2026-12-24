import type { ComponentProps, ReactNode } from 'react';
import type { MapState } from './brazil';
import type { City } from './cities';
import { CitiesByMarket, StatesByMarket } from './MarketPanels';

/** Under the map of the market: every state while the country is whole; with one open, its cities beside its clients. */
export function MarketBelow({ state, byMarket, topCities, chosenCity, chosenMarket, clientsHere, onOpenState, onChooseCity }: {
  state: MapState | null; byMarket: ComponentProps<typeof StatesByMarket>['rows']; topCities: ComponentProps<typeof CitiesByMarket>['cities'];
  chosenCity: City | null; chosenMarket: { small: number; medium: number } | null; clientsHere: ReactNode;
  onOpenState: ComponentProps<typeof StatesByMarket>['onOpen']; onChooseCity: ComponentProps<typeof CitiesByMarket>['onChoose'];
}) {
  if (!state) return <StatesByMarket onOpen={onOpenState} rows={byMarket} />;
  return <div className="grid gap-4 lg:grid-cols-2">
    <CitiesByMarket cities={topCities} city={chosenCity && chosenMarket ? { name: chosenCity.name, ...chosenMarket } : null} onChoose={onChooseCity} state={state.name} />
    {clientsHere}
  </div>;
}
