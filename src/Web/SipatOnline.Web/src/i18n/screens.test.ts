import { describe, expect, it } from 'vitest';
import { screenTexts } from '@/test/screenTexts';
import { noName } from './domTranslator';
import es from './es';
import { createTranslator } from './translate';

const slot = '{}';
// what comes from the dictionary goes between two marks: whatever word is left outside them is still in Portuguese
const translate = createTranslator(Object.fromEntries(Object.entries(es).map(([source, translation]) =>
  [source, translation.split(slot).map(part => `\uE000${part}\uE001`).join(slot)])));
const staysInPortuguese = (text: string) => /\p{L}/u.test(translate(text).replace(/\uE000[^\uE001]*\uE001/g, ''));

const what = `
Quem usa o portal em espanhol veria estes textos em português. Para cada um, ponha a frase em src/i18n/es.ts, em
ordem alfabética: a chave é o texto como está aqui, com {} no lugar de cada número ou nome, e o valor é a tradução,
com os {} na mesma ordem. Nome próprio ou palavra igual nas duas línguas também entra, repetida.
Se o texto é só um pedaço de frase cortado por {…} no JSX ("de", "a", "e"), e sozinho não dá para traduzir, escreva a
frase inteira como um template: {\`\${de} a \${ate}\`}.
Se não é texto de tela, a regra que o deixou passar está em src/test/screenTexts.ts e screenTextLooks.ts.
`;

describe('the screens in Spanish', () => {
  const texts = screenTexts();

  it('has a translation for every fixed text of a screen', () => {
    const missing = new Map<string, string>();
    for (const { text, file, line } of texts) {
      if (!missing.has(text) && staysInPortuguese(text)) missing.set(text, `${file}:${line}`);
    }
    const list = [...missing].map(([text, at]) => `  ${at}  "${text}"`).join('\n');
    expect(missing.size, `${missing.size} texto(s) de tela sem espanhol.\n${what}\n${list}\n`).toBe(0);
  });

  it('has no text of ours in what a screen says is somebody\'s', () => {
    const left = texts.filter(({ mark, text }) => mark && !(mark === 'name' && noName.test(text.replaceAll(slot, '1'))));
    const list = left.map(({ text, file, line }) => `  ${file}:${line}  "${text}"`).join('\n');
    expect(left.length, `
Estes textos são nossos e estão dentro de um elemento com data-no-translate: em espanhol, ficam em português. Ponha a marca
só no que a pessoa escreveu. Se é uma palavra nossa no lugar de um nome que falta, separe no JSX; se quem a manda é o
servidor, a marca é data-no-translate="name" e a palavra entra em noName, em src/i18n/domTranslator.ts.
${list}\n`).toBe(0);
  });

  it('keeps in the translation the places of the Portuguese', () => {
    const places = (text: string) => text.split(slot).length;
    expect(Object.entries(es).filter(([source, translation]) => !translation.trim() || places(source) !== places(translation))).toEqual([]);
  });
});
