import { describe, expect, it, vi } from 'vitest';
import * as api from '@/api';
import { duplicateTraining } from './duplicateTraining';

vi.mock('@/api', async original => ({ ...await original<typeof api>(), createSipatEvent: vi.fn(), copySipatPlan: vi.fn() }));

describe('a copy whose days did not come', () => {
  it('is for the same people, and the next try goes on from it', async () => {
    vi.mocked(api.createSipatEvent).mockResolvedValue({ id: 'copy' } as api.SipatEvent);
    vi.mocked(api.copySipatPlan).mockRejectedValueOnce(new Error('sem rede')).mockResolvedValue([]);
    const source = { id: 'source', title: 'SIPAT', description: null };
    await expect(duplicateTraining(source, { hasDays: true })).rejects.toThrow('sem rede');
    await expect(duplicateTraining(source, { hasDays: true })).resolves.toBe('copy');
    expect(api.createSipatEvent).toHaveBeenCalledTimes(1);
    expect(api.createSipatEvent).toHaveBeenCalledWith(expect.objectContaining({ audienceFrom: 'source' }));
  });
});
