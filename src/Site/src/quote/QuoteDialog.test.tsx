// @vitest-environment jsdom
import { act } from 'react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { draw, erase, redraw, run, settle } from '../test/dom';
import { noClient, type Client } from './quote';
import { QuoteDialog } from './QuoteDialog';

vi.mock('./pdf', () => ({ preload: async () => undefined }));

const A = '11.222.333/0001-81';
const B = '11.444.777/0001-61';
/** What the Receita answers, when the test lets it. */
let answers: (() => void)[] = [];

beforeEach(() => {
  answers = [];
  Object.assign(HTMLDialogElement.prototype, {
    showModal(this: HTMLDialogElement) { this.open = true; },
    close(this: HTMLDialogElement) { this.open = false; },
  });
  vi.stubGlobal('fetch', (address: string) => String(address).includes('cnpj')
    ? new Promise(done => answers.push(() => done(new Response(JSON.stringify({ razao_social: String(address).endsWith('11444777000161') ? 'EMPRESA B' : 'EMPRESA A' })))))
    : Promise.resolve(new Response('{}')));
});
afterEach(async () => { await erase(); vi.unstubAllGlobals(); });

const dialog = (open: boolean, client: Client) => <QuoteDialog open={open} onClose={() => undefined} plan="Ouro" people={180} client={client} from="compra" />;
const show = (client: Client) => draw(dialog(true, client));
async function reopen(client: Client, meanwhile = client) {
  await redraw(dialog(false, meanwhile));
  await redraw(dialog(true, client));
}
const field = (end: string) => document.querySelector<HTMLInputElement>(`input[id$="-${end}"]`)!;
const type = (end: string, value: string) => run(() => {
  Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')!.set!.call(field(end), value);
  field(end).dispatchEvent(new Event('input', { bubbles: true }));
});
const receita = async () => { await act(async () => answers.splice(0).forEach(answer => answer())); await settle(); };
const pair = () => [field('cnpj').value, field('company').value];

it('does not keep the name of the company before beside another CNPJ typed in it', async () => {
  await show({ ...noClient, cnpj: A, company: 'Empresa A' });
  await receita();

  await type('cnpj', B);
  expect(pair()).toEqual([B, '']);
  await receita();
  expect(pair()).toEqual([B, 'EMPRESA B']);
});

it('does not reopen with the CNPJ erased in the checkout beside the company written there', async () => {
  await show({ ...noClient, cnpj: A, company: 'Empresa A' });
  await reopen({ ...noClient, company: 'Outra' });
  expect(pair()).toEqual(['', 'Outra']);
});

it('keeps the company written in it when the Receita answers the checkout later', async () => {
  await show({ ...noClient, cnpj: A });
  await type('company', 'Filial Norte');
  await reopen({ ...noClient, cnpj: A, company: 'EMPRESA A' });
  expect(pair()).toEqual([A, 'Filial Norte']);
});
