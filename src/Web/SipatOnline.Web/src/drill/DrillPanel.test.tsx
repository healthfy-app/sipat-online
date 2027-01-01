import { afterEach, describe, expect, it } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, RouterProvider } from 'react-router-dom';
import { DrillPanel } from './DrillPanel';
import { stepsOf, withSteps } from './drillSteps';
import { RecordList } from './RecordList';
import { useDrill } from './useDrill';
import { useWhose } from './whose';

afterEach(cleanup);

const people = Array.from({ length: 12 }, (_, index) => ({ id: `p${index}`, name: `Pessoa ${index + 1}` }));
const words = (row: { name: string }) => [row.name];
const columns = [{ key: 'name' as const, label: 'Nome', by: (row: { name: string }) => row.name }];

function Person({ id }: { id: string }) {
  useWhose(people.find(person => person.id === id)?.name);
  return <p>Tudo sobre {id}</p>;
}

function Screen() {
  const drill = useDrill();
  return <>
    <button onClick={() => drill.open({ kind: 'todos' })} type="button">12</button>
    <DrillPanel drill={drill} views={{
      todos: () => ({ title: 'Todos', body: <RecordList columns={columns} empty="Ninguém" find="Buscar" label="Todos" onOpen={row => drill.open({ kind: 'pessoa', about: row.id })} rows={people} start="name" words={words} /> }),
      pessoa: id => ({ title: 'Colaborador', body: <Person id={id} /> }),
    }} />
  </>;
}

const at = (address: string) => {
  const router = createMemoryRouter([{ path: '*', element: <Screen /> }], { initialEntries: ['/antes', address], initialIndex: 1 });
  render(<RouterProvider router={router} />);
  return router;
};

describe('the way from a number to what is in it', () => {
  it('is kept in the address, beside everything else it says', () => {
    const address = withSteps(new URLSearchParams('treinamento=t1'), [{ kind: 'pendentes' }, { kind: 'pessoa', about: 'p1' }]);
    expect(address.toString()).toBe('treinamento=t1&detalhe=pendentes.pessoa_p1');
    expect(stepsOf(address)).toEqual([{ kind: 'pendentes' }, { kind: 'pessoa', about: 'p1' }]);
    expect(withSteps(address, []).toString()).toBe('treinamento=t1');
  });

  it('goes back to the list as it was left, with the focus on the line that was opened', async () => {
    const user = userEvent.setup();
    const router = at('/tela?treinamento=t1');
    await user.click(screen.getByRole('button', { name: '12' }));
    await user.type(screen.getByRole('searchbox', { name: 'Buscar' }), 'Pessoa 7');
    await user.click(screen.getByRole('button', { name: 'Pessoa 7' }));
    // the panel takes the name from what it shows
    expect(await screen.findByRole('dialog', { name: 'Pessoa 7' })).toHaveTextContent('Tudo sobre p6');

    await user.click(screen.getByRole('button', { name: 'Voltar para Todos' }));
    expect(screen.getByRole('searchbox', { name: 'Buscar' })).toHaveValue('Pessoa 7');
    expect(screen.getByRole('button', { name: 'Pessoa 7' })).toHaveFocus();

    await user.click(screen.getByRole('button', { name: 'Fechar todos' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(router.state.location.search).toBe('?treinamento=t1');
    await router.navigate(-1);
    expect(router.state.location.pathname).toBe('/antes');
  });

  it('opens from an address that came with it, and closing stays on the page', async () => {
    const user = userEvent.setup();
    const router = at('/tela?detalhe=todos.pessoa_p2');
    expect(await screen.findByRole('dialog', { name: 'Pessoa 3' })).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Fechar' }));
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/tela');
  });

  it('ends at a step the page does not have', () => {
    at('/tela?detalhe=outra-coisa.pessoa_p2');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });
});
