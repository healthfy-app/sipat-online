import { plainLook } from './look';
import type { Look } from './traits/fields';

const atWork = (look: Partial<Look>): Look => ({ ...plainLook, outfit: 'fabrica', hat: 'nenhum', ...look });
const atTheOffice = (look: Partial<Look>): Look => ({ ...plainLook, outfit: 'escritorio', hat: 'nenhum', ...look });

/**
 * The characters that are already made: a person touches the one that looks most like them, and changes what they want.
 * There is somebody of each tone, age and kind of hair, and all of them wear the colours of the company. Nobody has a nose
 * or a mouth because of the colour of their skin: those are for each one to choose.
 */
export const readyLooks: Look[] = [
  atWork({ skin: '10', hair: 'cachos', hairColor: 'preto', eyes: 'cilios', brows: 'arqueada', nose: 'delicado', earring: 'argolas' }),
  atWork({ skin: '8', hair: 'social-degrade', hairColor: 'preto', beard: 'por-fazer', shape: 'quadrado', brows: 'grossa' }),
  atTheOffice({ skin: '4', hair: 'liso', hairColor: 'cafe', eyes: 'cilios', iris: 'mel', brows: 'leve', nose: 'delicado' }),
  atWork({ skin: '13', hair: 'degrade', hairColor: 'preto', beard: 'cavanhaque', mouth: 'largo', iris: 'escura' }),
  atWork({ skin: '9', hair: 'lenco', hairColor: 'preto', eyes: 'amendoado', shape: 'redondo', nose: 'botao', mouth: 'largo', earring: 'pontinhos' }),
  atTheOffice({ skin: '3', hair: 'social', hairColor: 'castanho', glasses: 'quadrado', shape: 'comprido', nose: 'comprido', beard: 'curta' }),
  atWork({ skin: '14', hair: 'black', hairColor: 'preto', eyes: 'marcante', nose: 'delicado', iris: 'escura', earring: 'gotas', ornamentColor: 'amarelo' }),
  atTheOffice({ skin: '7', hair: 'entradas', hairColor: 'chumbo', beard: 'bigode', shape: 'largo', nose: 'batata', marks: ['rugas'] }),
  atWork({ skin: '6', hair: 'chanel', hairColor: 'prateado', glasses: 'leitura', frame: 'vinho', eyes: 'cilios', earring: 'pontinhos', marks: ['rugas'] }),
  atWork({ skin: '12', hair: 'careca', hairColor: 'preto', beard: 'cheia', shape: 'quadrado', brows: 'grossa' }),
  atTheOffice({ skin: '2', hair: 'meio-preso', hairColor: 'loiro', eyes: 'cilios', iris: 'azul', nose: 'arrebitado', ornamentColor: 'azul', marks: ['sardas'] }),
  atWork({ skin: '5', hair: 'repicado', hairColor: 'preto', eyes: 'puxado', iris: 'escura', brows: 'reta' }),
];
