// @vitest-environment jsdom
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { afterEach, describe, expect, it } from 'vitest';
import { draw, erase, run } from '../test/dom';
import { useCheckoutSteps, type Step } from './useCheckoutSteps';

let checkout: ReturnType<typeof useCheckoutSteps>;

function Checkout() {
  checkout = useCheckoutSteps();
  return <h1>passo {checkout.step}</h1>;
}

const load = () => draw(
  <BrowserRouter>
    <Routes>
      <Route path="/" element={<h1>início</h1>} />
      <Route path="/contratar" element={<Checkout />} />
      <Route path="/pedido" element={<h1>pedido</h1>} />
    </Routes>
  </BrowserRouter>,
);
/** A new visit: the home page, then the checkout. */
async function open() {
  window.history.pushState(null, '', '/');
  window.history.pushState(null, '', '/contratar?plano=Ouro');
  await load();
}
const seen = () => document.querySelector('h1')?.textContent;
const go = (step: Step) => run(() => checkout.go(step));
const back = () => run(() => window.history.back());
const pay = () => run(() => checkout.finish('/pedido'));

afterEach(erase);

describe('the steps of the checkout in the history', () => {
  it('goes back a step at a time, by the page or by the browser', async () => {
    await open();
    await go(2);
    await go(3);
    await go(2);
    expect(seen()).toBe('passo 2');
    await run(() => window.history.forward());
    expect(seen()).toBe('passo 3');
    await back();
    await back();
    expect(seen()).toBe('passo 1');
  });

  it('after a reload at step 2, "Voltar" goes to step 1 at once', async () => {
    await open();
    await go(2);
    await load();
    expect(seen()).toBe('passo 1');
    await go(2);
    await go(1);
    expect(seen()).toBe('passo 1');
  });

  it('after a reload at step 3, each "Voltar" goes to the step before', async () => {
    await open();
    await go(2);
    await go(3);
    await load();
    await go(2);
    await go(3);
    await go(2);
    expect(seen()).toBe('passo 2');
    await go(1);
    expect(seen()).toBe('passo 1');
  });

  it('after a reload, an address already taken goes to step 1 at once', async () => {
    await open();
    await go(2);
    await go(3);
    await load();
    await go(2);
    await go(3);
    await go(1);
    expect(seen()).toBe('passo 1');
  });

  it('after paying, the browser stops once in the checkout and then leaves it', async () => {
    await open();
    await go(2);
    await go(3);
    await pay();
    expect(seen()).toBe('pedido');
    await back();
    expect(seen()).toBe('passo 1');
    await back();
    expect(seen()).toBe('início');
  });

  it('does so too when the page was reloaded on the way', async () => {
    await open();
    await go(2);
    await go(3);
    await load();
    await go(2);
    await go(3);
    await pay();
    await back();
    await back();
    expect(seen()).toBe('início');
  });

  it('starts another purchase after paying, with "Voltar" on the right step', async () => {
    await open();
    await go(2);
    await go(3);
    await pay();
    await back();
    await go(2);
    await go(1);
    expect(seen()).toBe('passo 1');
  });

  it('keeps to the checkout when the answer arrives after the browser went back', async () => {
    await open();
    await go(2);
    await go(3);
    const asWhenPaid = checkout.go;
    await back();
    await run(() => asWhenPaid(1));
    expect(seen()).toBe('passo 1');
  });
});
