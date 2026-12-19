import type { MouseEvent } from 'react';
import { createCompanyRenewal, partnerActing, type CompanyPlan } from '@/api';

/**
 * A bigger plan bought by a partner's manager: the site's checkout of this very company (the same one "Fazer outra SIPAT"
 * opens), with the plan chosen. Paid through the site, the company goes to that plan; the sale lands in the operation's
 * Pendentes as every sale of the site does.
 */
export async function buyPlan(plan: CompanyPlan): Promise<void> {
  const { url } = await createCompanyRenewal();
  const checkout = new URL(url);
  checkout.searchParams.set('plano', plan);
  window.location.assign(checkout.toString());
}

/**
 * The click of a "Quero o plano" link: a partner's manager goes to the checkout; anyone else follows the link (the sales
 * conversation). If the checkout cannot be made, the link is followed after all.
 */
export const onUpgrade = (plan: CompanyPlan) => (event: MouseEvent<HTMLAnchorElement>): void => {
  if (!partnerActing()) return;
  event.preventDefault();
  const link = event.currentTarget.href;
  buyPlan(plan).catch(() => window.open(link, '_blank', 'noreferrer'));
};
