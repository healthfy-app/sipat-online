import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { isPlanName, openingPlan, peopleFrom, priceOf, type PlanName } from '../plans';

/** The plan and the number of people bought, which start from what the home page chose. */
export function usePlanChoice() {
  const [params] = useSearchParams();
  const fromHome = params.get('plano');
  const [plan, setPlan] = useState<PlanName>(isPlanName(fromHome) ? fromHome : openingPlan);
  const [people, setPeople] = useState(params.get('pessoas') ?? '120');
  const count = peopleFrom(people);
  return { plan, setPlan, people, setPeople, count, price: priceOf(plan, count) };
}
