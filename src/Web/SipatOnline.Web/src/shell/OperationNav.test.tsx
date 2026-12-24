import { act, cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { getEntriesWaiting, getSupportAttention } from '@/api';
import { supportChanged } from '@/chat/help/SupportBadge';
import { OperationNav } from './OperationNav';

// these two readings are all the menu asks for: what people say in the groups does not reach it
vi.mock('@/api', () => ({ getEntriesWaiting: vi.fn(), getSupportAttention: vi.fn() }));

async function open(support: number, entries = 0) {
  vi.mocked(getSupportAttention).mockResolvedValue({ waiting: support });
  vi.mocked(getEntriesWaiting).mockResolvedValue({ waiting: entries });
  await act(async () => { render(<MemoryRouter><OperationNav /></MemoryRouter>); });
}

describe("the numbers in the operation's menu", () => {
  afterEach(cleanup);

  it('lights "Chat" while a company waits for the support, and puts it out when it is answered', async () => {
    await open(2);
    expect(screen.getByRole('link', { name: /^Chat\s*2\s*esperando suporte$/ })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Pendentes' })).toBeInTheDocument();

    vi.mocked(getSupportAttention).mockResolvedValue({ waiting: 0 });
    await act(async () => { window.dispatchEvent(new Event(supportChanged)); });

    expect(screen.getByRole('link', { name: 'Chat' })).toBeInTheDocument();
  });

  it('shows nothing when nobody waits, and 99+ when too many do', async () => {
    await open(0, 120);
    expect(screen.getByRole('link', { name: 'Chat' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /^Pendentes\s*99\+\s*esperando a entrada$/ })).toBeInTheDocument();
  });
});
