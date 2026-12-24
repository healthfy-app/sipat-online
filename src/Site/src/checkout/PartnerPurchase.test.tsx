// @vitest-environment jsdom
import { afterEach, describe, expect, it, vi } from 'vitest';
import { draw, erase, redraw } from '../test/dom';
import { usePartnerPurchase } from './PartnerPurchase';

vi.mock('./payment', async original => ({
  ...await original<typeof import('./payment')>(),
  // the first link answers, the second never does
  readPartnerPurchase: (ticket: string) => ticket === 'A' ? Promise.resolve({ partner: 'Parceiro A', prices: null }) : new Promise(() => undefined),
}));

let seller: ReturnType<typeof usePartnerPurchase>;
function Page({ link }: { link: string }) {
  seller = usePartnerPurchase(link);
  return <>{seller.notice}</>;
}

afterEach(erase);

describe('a partner link changed with the page open', () => {
  it('forgets the partner before until the server answers', async () => {
    await draw(<Page link="A" />);
    expect(document.body.textContent).toContain('Parceiro A');

    await redraw(<Page link="B" />);
    expect(document.body.textContent).not.toContain('Parceiro A');
    expect([seller.waiting, seller.ticket]).toEqual([true, null]);
  });
});
