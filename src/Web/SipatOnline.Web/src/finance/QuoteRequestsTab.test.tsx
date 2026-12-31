import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { QuoteRequestsTab } from './QuoteRequestsTab';

vi.mock('@/api', async importOriginal => ({ ...(await importOriginal<typeof import('@/api')>()), listQuoteRequests: vi.fn() }));
afterEach(cleanup);

const row: api.QuoteRequestRow = {
  id: '1', requestedAt: '2026-12-23T12:00:00Z', name: 'Ana', email: 'ana@empresa.test', company: null, cnpj: null,
  plan: 'Ouro', people: 200, value: 1780, number: 'ORC-1', delivery: 'email-held', origin: 'compra',
};

it('says on every width that the e-mail of a quote did not leave, and only that one was asked for otherwise', async () => {
  const items: api.QuoteRequestRow[] = [row, { ...row, id: '2', email: 'bia@empresa.test', delivery: 'email' }];
  vi.mocked(api.listQuoteRequests).mockResolvedValue({ items, offset: 0, limit: 100, totalCount: 2, all: 2, lastWeek: 2, people: 400 });
  render(<QuoteRequestsTab />, { wrapper: MemoryRouter });

  const [beside, column] = await screen.findAllByText('O e-mail não saiu');
  // under who asked, where the column is not shown
  expect(beside.classList.contains('lg:hidden')).toBe(true);
  expect(column).toBeDefined();
  expect(screen.getByText('Pediu por e-mail')).toBeDefined();
});

it('lists only the quotes of the last seven days from their number, and goes back to all of them', async () => {
  const older: api.QuoteRequestRow = { ...row, id: '2', name: 'Bia' };
  vi.mocked(api.listQuoteRequests).mockImplementation(async ({ recent }) => {
    const items = recent ? [row] : [row, older];
    return { items, offset: 0, limit: 100, totalCount: items.length, all: 2, lastWeek: 1, people: 400 };
  });
  const user = userEvent.setup();
  render(<QuoteRequestsTab />, { wrapper: MemoryRouter });

  await user.click(await screen.findByRole('button', { name: /Nos últimos 7 dias\s*1/ }));
  await waitFor(() => expect(screen.queryByText('Bia')).toBeNull());
  // the numbers are of all of them, whatever is listed
  const every = screen.getByRole('button', { name: /Pedidos\s*2/ });
  expect(every).toHaveAttribute('aria-pressed', 'false');
  await user.click(every);
  expect(await screen.findByText('Bia')).toBeVisible();
});
