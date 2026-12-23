// @vitest-environment jsdom
import { act, lazy, Suspense } from 'react';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { afterEach, expect, it, vi } from 'vitest';
import { draw, erase, run } from '../test/dom';
import { useCheckoutSteps } from './useCheckoutSteps';

let checkout: ReturnType<typeof useCheckoutSteps>;
let arrive: () => void;
/** The page of the order, which is still on its way when the checkout asks for it. */
const Order = lazy(() => new Promise<{ default: () => React.ReactElement }>(done => { arrive = () => done({ default: () => <h1>pedido</h1> }); }));

function Checkout() {
  checkout = useCheckoutSteps();
  return <h1>passo {checkout.step}</h1>;
}

/**
 * As the browser does for its own events, and jsdom does not: what one listener of "popstate" left to do, such as React
 * drawing the step the router just read, is done before the next listener runs. Installed before the router listens.
 */
function popstateAsInABrowser() {
  const listeners: { listener: EventListener; once: boolean }[] = [];
  let dispatching: Event | undefined;
  const add = window.addEventListener.bind(window);
  vi.spyOn(window, 'event', 'get').mockImplementation(() => dispatching);
  vi.spyOn(window, 'addEventListener').mockImplementation((type, listener, options) => {
    if (type !== 'popstate') return add(type, listener, options);
    listeners.push({ listener: listener as EventListener, once: typeof options === 'object' && !!options.once });
  });
  add('popstate', async event => {
    for (const item of [...listeners]) {
      if (item.once) listeners.splice(listeners.indexOf(item), 1);
      dispatching = event;
      item.listener(event);
      for (let turn = 0; turn < 20; turn++) await null;
      dispatching = undefined;
    }
  });
}

const seen = () => [...document.querySelectorAll('h1')].map(node => node.textContent).join();
const wait = () => new Promise(done => setTimeout(done, 100));

afterEach(async () => { await erase(); vi.restoreAllMocks(); });

it('stays at the payment while the page of the order is on its way, and nothing moves it', async () => {
  popstateAsInABrowser();
  window.history.pushState(null, '', '/contratar');
  await draw(<BrowserRouter><Suspense><Routes><Route path="/contratar" element={<Checkout />} /><Route path="/pedido" element={<Order />} /></Routes></Suspense></BrowserRouter>);
  await run(() => checkout.go(2));
  await run(() => checkout.go(3));

  // outside act, as in the browser: what "back" draws is drawn at once, before the next thing runs
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: false });
  checkout.finish('/pedido');
  await wait();
  expect(seen()).toBe('passo 3');
  checkout.go(2);
  await wait();
  expect(seen()).toBe('passo 3');

  arrive();
  await wait();
  expect(seen()).toBe('pedido');
  Object.assign(globalThis, { IS_REACT_ACT_ENVIRONMENT: true });
  await act(async () => undefined);
});
