import { afterEach, describe, expect, it, vi } from 'vitest';
import { translatePage } from './domTranslator';
import { createTranslator } from './translate';

const translate = createTranslator({ 'Sair': 'Salir', 'Digite seu login': 'Escribe tu usuario', '{} de {} vídeos': '{} de {} videos', 'Voltar': 'Volver', 'Pagamento': 'Pago', 'Pago': 'Pagado', 'Dia {}': 'Día {}', 'Pessoa removida': 'Persona eliminada' });
const settle = () => new Promise(resolve => setTimeout(resolve, 0));
let stop: (() => void) | undefined;

afterEach(() => { stop?.(); document.body.innerHTML = ''; });

describe('the language laid over the page', () => {
  it('translates what is on the page, its hints included, and leaves names alone', () => {
    document.body.innerHTML = '<button>Sair</button><input placeholder="Digite seu login" value="Sair"><p>Rafael Palma</p>';
    stop = translatePage(translate);

    expect(document.querySelector('button')!.textContent).toBe('Salir');
    expect(document.querySelector('input')!.placeholder).toBe('Escribe tu usuario');
    expect(document.querySelector('input')!.value).toBe('Sair');
    expect(document.querySelector('p')!.textContent).toBe('Rafael Palma');
  });

  it('translates what the screen writes afterwards, and a text it changes', async () => {
    document.body.innerHTML = '<p id="count">1 de 10 vídeos</p>';
    stop = translatePage(translate);
    const count = document.getElementById('count')!;
    expect(count.textContent).toBe('1 de 10 videos');

    count.firstChild!.nodeValue = '2 de 10 vídeos';
    document.body.insertAdjacentHTML('beforeend', '<a>Voltar</a>');
    await settle();

    expect(count.textContent).toBe('2 de 10 videos');
    expect(document.querySelector('a')!.textContent).toBe('Volver');
  });

  it('does not read its own translation again, even when it is a word of ours too', async () => {
    document.title = 'Pagamento';
    stop = translatePage(translate);
    document.body.innerHTML = '<button title="Pagamento">Pagamento</button>';
    await settle();
    await settle();
    const button = document.querySelector('button')!;
    expect([document.title, button.title, button.textContent]).toEqual(['Pago', 'Pago', 'Pago']);

    button.title = 'Voltar';
    await settle();
    expect(button.title).toBe('Volver');
  });

  it('does not touch what is marked as not to be translated', () => {
    document.body.innerHTML = '<div data-no-translate title="Sair"><span>Sair</span></div><textarea placeholder="Digite seu login">Sair</textarea>';
    stop = translatePage(translate);

    expect(document.querySelector('span')!.textContent).toBe('Sair');
    expect(document.querySelector('div')!.title).toBe('Sair');
    expect(document.querySelector('textarea')!.textContent).toBe('Sair');
    // the hint of a long field is ours, what is written in it is not
    expect(document.querySelector('textarea')!.placeholder).toBe('Escribe tu usuario');
  });

  it('translates a word of ours that stands for a missing name, and only it', () => {
    document.body.innerHTML = ['Pessoa removida', 'Dia 3', 'Sair', 'Dia 3 sem acidentes'].map(name => `<b data-no-translate="name" title="${name}">${name}</b>`).join('');
    stop = translatePage(translate);

    const names = ['Persona eliminada', 'Día 3', 'Sair', 'Dia 3 sem acidentes'];
    expect([...document.querySelectorAll('b')].map(name => [name.textContent, name.title])).toEqual(names.map(name => [name, name]));
  });

  it('leaves alone only the hints of an element, when only they are of somebody', () => {
    document.body.innerHTML = '<section aria-label="Sair" data-no-translate="hints"><button title="Voltar">Sair</button></section>';
    stop = translatePage(translate);

    expect(document.querySelector('section')!.getAttribute('aria-label')).toBe('Sair');
    expect(document.querySelector('button')!.title).toBe('Volver');
    expect(document.querySelector('button')!.textContent).toBe('Salir');
  });

  it('translates all there is in a demonstration, whatever its marks: its people are made up by us', () => {
    document.body.innerHTML = '<div data-sample><p data-no-translate>Sair</p><section aria-label="Voltar" data-no-translate="hints"></section></div>';
    stop = translatePage(translate);

    expect(document.querySelector('p')!.textContent).toBe('Salir');
    expect(document.querySelector('section')!.getAttribute('aria-label')).toBe('Volver');
  });

  it('translates what the browser asks in its own box, until it stops', () => {
    const browsers = window.confirm;
    const asked = vi.fn((_question?: string) => true);
    window.confirm = asked;
    stop = translatePage(translate);
    expect(window.confirm('Sair')).toBe(true);
    stop();
    window.confirm('Sair');

    expect(asked.mock.calls).toEqual([['Salir'], ['Sair']]);
    window.confirm = browsers;
  });
});
