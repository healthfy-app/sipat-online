import { renderHook, waitFor } from '@testing-library/react';
import { expect, it, vi } from 'vitest';
import * as api from '@/api';
import { entryRow } from '@/test/entryRow';
import { useSaleOrders } from './useSaleOrders';

vi.mock('@/api', async importOriginal => ({ ...(await importOriginal<typeof import('@/api')>()), listSiteOrders: vi.fn() }));

it('asks for the next pages until it has every order of the year, and the paid ones of any year', async () => {
  vi.mocked(api.listSiteOrders).mockImplementation(async ({ offset, limit, status }) =>
    ({ items: [entryRow({ id: `${status ?? 'year'}-${offset}` })], offset, limit, totalCount: 101 }));
  const { result } = renderHook(() => useSaleOrders(2026));

  await waitFor(() => expect(result.current.orders?.map(order => order.id)).toEqual(['year-0', 'year-100']));
  expect(result.current.paid.map(order => order.id)).toEqual(['Paid-0', 'Paid-100']);
  expect(api.listSiteOrders).toHaveBeenCalledWith({ offset: 100, limit: 100, year: 2026 });
});
