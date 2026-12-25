import type { Look } from './traits/fields';

/**
 * The names from before there was so much to choose, still kept on the accounts of who picked a character then:
 * `<head>-<uniform>-<tone>`, and `-cabelo-<hair>` for who chose another hair than the one of the tone. Each becomes the
 * character of today nearest to it, until the person changes something and it is saved with a name of today.
 */
const heads: Record<string, Partial<Look>> = {
  homem: { hair: 'social', brows: 'grossa' },
  mulher: { hair: 'ondulado', eyes: 'cilios' },
  'sem-genero': { hair: 'cortininha' },
  'homem-crespo': { hair: 'degrade', brows: 'grossa' },
  'mulher-crespo-puff': { hair: 'abacaxi', eyes: 'cilios' },
};
const tones: Record<string, { skin: string; hair: string }> = {
  '01-claro': { skin: '2', hair: 'loiro' },
  '02-claro-moreno': { skin: '5', hair: 'castanho-claro' },
  '03-moreno': { skin: '8', hair: 'castanho' },
  '04-escuro': { skin: '11', hair: 'castanho-escuro' },
  '05-retinto': { skin: '14', hair: 'preto' },
};
const hairs: Record<string, string> = { loiro: 'dourado', 'castanho-claro': 'avela', castanho: 'castanho', 'castanho-escuro': 'cafe', preto: 'preto' };

const pattern = new RegExp(`^(${Object.keys(heads).join('|')})-(fabrica|escritorio)-(${Object.keys(tones).join('|')})(?:-cabelo-(${Object.keys(hairs).join('|')}))?$`);

export function oldLook(name: string, plain: Look): Look | null {
  const [, head, outfit, tone, hair] = pattern.exec(name) ?? [];
  if (!head) return null;
  return { ...plain, ...heads[head], skin: tones[tone].skin, hairColor: hairs[hair ?? tones[tone].hair], outfit, hat: outfit === 'fabrica' ? 'amarelo' : 'nenhum' };
}
