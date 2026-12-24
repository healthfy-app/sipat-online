import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { VideoDubState } from '@/api';
import { DropdownMenu, DropdownMenuContent, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import DubMenuItems from './DubMenuItems';

const two: VideoDubState = {
  language: 'es', label: 'Español', status: 'Ready', hasAudio: true, error: null, speaker: null, voice: 'each',
  people: [{ number: 1, voice: 'female', speaksAt: 4 }, { number: 2, voice: 'male', speaksAt: 65 }],
};
const notApart = 'Não deu para separar as pessoas deste vídeo.';

function open(dub: VideoDubState) {
  const onRecast = vi.fn(() => Promise.resolve(null));
  render(<DropdownMenu open>
    <DropdownMenuTrigger>abrir</DropdownMenuTrigger>
    <DropdownMenuContent><DubMenuItems dub={dub} onDub={() => Promise.resolve(null)} onRecast={onRecast} onState={() => {}} videoId="v1" /></DropdownMenuContent>
  </DropdownMenu>);
  return onRecast;
}

describe('the dub in the menu of a video', () => {
  afterEach(cleanup);

  it('offers each of two people the other voice', () => {
    const onRecast = open(two);
    expect(screen.getByRole('menuitem', { name: 'Pessoa 2, fala aos 1:05: trocar para voz feminina' })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('menuitem', { name: 'Pessoa 1, fala aos 0:04: trocar para voz masculina' }));
    expect(onRecast).toHaveBeenCalledWith(1, 'male');
  });

  it('says when the people could not be told apart', () => {
    open({ ...two, people: [] });
    expect(screen.getByText(notApart)).toBeInTheDocument();
    expect(screen.queryByText(/^Pessoa \d/)).not.toBeInTheDocument();
  });

  it('lets the other person be corrected too, without waiting for the dub of the first correction', () => {
    open({ ...two, status: 'Queued' });
    expect(screen.getByText('Dublagem: na fila')).toBeInTheDocument();
    expect(screen.getAllByText(/^Pessoa \d/)).toHaveLength(2);
    expect(screen.queryByText(notApart)).not.toBeInTheDocument();
  });
});
