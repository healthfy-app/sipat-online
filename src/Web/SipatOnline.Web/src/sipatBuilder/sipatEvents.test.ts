import { afterEach, describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import * as http from '@/api/http';
import { ApiError } from '@/api/apiError';
import { findSipatEvent } from './findSipatEvent';
import { listAllSipatEvents } from './listAllSipatEvents';

afterEach(() => vi.restoreAllMocks());

const event = (id: string) => ({ id }) as api.SipatEvent;

describe('the training of the address', () => {
  it('is nothing when the server says there is none, and any other failure stays a failure', async () => {
    const request = vi.spyOn(http, 'requestJson').mockRejectedValueOnce(new ApiError('Não encontrado.', 404));
    await expect(findSipatEvent('a/b')).resolves.toBeNull();
    expect(request).toHaveBeenCalledWith('/api/admin/sipats/a%2Fb');
    request.mockRejectedValueOnce(new ApiError('Falhou.', 500));
    await expect(findSipatEvent('s1')).rejects.toThrow('Falhou.');
  });
});

describe('every training of the company', () => {
  it('asks for one page after another until it has them all', async () => {
    const all = Array.from({ length: 230 }, (_, index) => event(`s${index}`));
    const list = vi.spyOn(api, 'listSipatEvents').mockImplementation(async (offset = 0, limit = 100) => ({ offset, limit, totalCount: all.length, items: all.slice(offset, offset + limit) }));
    await expect(listAllSipatEvents()).resolves.toEqual(all);
    expect(list.mock.calls).toEqual([[0, 100], [100, 100], [200, 100]]);
  });
});
