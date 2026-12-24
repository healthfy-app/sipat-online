import type { SignupOpening } from '@/api';
import { passwordMinLength } from '@/lib/passwordRules';
import type { Draft } from './draft';
import { isLongEnough, isTheLogin } from './ownPassword';

export type Step = 'who' | 'place' | 'contact' | 'picture' | 'password';

/** What the device keeps of a form is kept by the key it is of; without one, under this name. */
export const doorSlot = 'tela-de-login';
/** The page that asks for a key, for who has one and came without it in the address. */
export const typeKeyAddress = '/cadastro?chave=1';
export type Errors = Partial<Record<'name' | 'registration' | 'email' | 'phone' | 'unit' | 'sector' | 'picture' | 'password', string>>;

export const titles: Record<Step, string> = {
  who: 'Vamos criar o seu acesso', place: 'Onde você trabalha?', contact: 'Como falar com você?', picture: 'Agora, a sua foto', password: 'Por fim, a sua senha',
};
export const stepOf: Record<keyof Errors, Step> = {
  name: 'who', registration: 'who', email: 'contact', phone: 'contact', unit: 'place', sector: 'place', picture: 'picture', password: 'password',
};

export const firstName = (name: string) => name.trim().split(/\s+/)[0] ?? '';
/** The login a registration becomes, as the server keeps it: "12.345-6" signs in as 123456. */
export const loginOf = (registration: string) => registration.replace(/[^\p{L}\p{N}]/gu, '').toUpperCase();

/** The steps a link has: what it already says, or does not ask, is not a step. */
export function stepsOf(opening: SignupOpening): Step[] {
  const asksUnit = !opening.unit && opening.units.length > 0;
  const asksSector = !opening.sector && opening.units.some(unit => unit.sectors.length > 0);
  return ['who', ...(asksUnit || asksSector ? ['place' as const] : []), ...(opening.email !== 'none' || opening.phone !== 'none' ? ['contact' as const] : []),
    ...(opening.picture !== 'none' ? ['picture' as const] : []), 'password'];
}

type Check = (draft: Draft, opening: SignupOpening, password: string) => Errors;

const checkWho: Check = (draft, opening) => {
  const errors: Errors = {};
  const words = draft.name.trim().split(/\s+/).filter(Boolean);
  if (words.length < 2) errors.name = 'Escreva o seu nome completo: nome e sobrenome.';
  else if (!/^[\p{Script=Latin}\p{M}'’. -]+$/u.test(words.join(' '))) errors.name = 'Escreva o nome só com letras.';
  if (opening.registration === 'required' && !draft.registration.trim()) errors.registration = 'Escreva o seu login.';
  return errors;
};

const checkContact: Check = (draft, opening) => {
  const errors: Errors = {};
  if (!draft.email.trim() ? opening.email === 'required' : !/^\S+@\S+\.\S+$/.test(draft.email.trim())) errors.email = 'Escreva um e-mail válido, como nome@empresa.com.br.';
  const digits = draft.phone.replace(/\D/g, '').replace(/^55(?=\d{10,11}$)/, '');
  if (!draft.phone.trim() ? opening.phone === 'required' : digits.length !== 10 && digits.length !== 11) errors.phone = 'Escreva o telefone com DDD.';
  return errors;
};

const checkPlace: Check = (draft, opening) => {
  const unit = opening.units.find(item => item.id === (opening.unit?.id ?? draft.unitId));
  if (!opening.unit && opening.units.length > 0 && !unit) return { unit: 'Escolha a sua unidade.' };
  if (!opening.sector && unit && unit.sectors.length > 0 && !unit.sectors.some(item => item.id === draft.sectorId)) return { sector: 'Escolha o seu setor.' };
  return {};
};

const checkPicture: Check = (draft, opening) => {
  const errors: Errors = {};
  if (opening.picture === 'required' && !draft.picture) errors.picture = 'Tire ou escolha uma foto.';
  return errors;
};

const checkPassword: Check = (draft, _, password) => {
  const errors: Errors = {};
  if (!isLongEnough(password)) errors.password = `A senha precisa de pelo menos ${passwordMinLength} caracteres.`;
  else if (isTheLogin(password, loginOf(draft.registration))) errors.password = 'A senha não pode ser igual ao login.';
  return errors;
};

const checks: Record<Step, Check> = { who: checkWho, contact: checkContact, place: checkPlace, picture: checkPicture, password: checkPassword };

/** What is missing or wrong in a step, in the words of who fills it in. The server checks everything again. */
export function checkStep(step: Step, draft: Draft, opening: SignupOpening, password = ''): Errors {
  return checks[step](draft, opening, password);
}

/** What stops the form from going on from a step: what `checkStep` finds, and a picture neither taken nor skipped. */
export function checkSubmit(step: Step, draft: Draft, opening: SignupOpening, password: string): Errors {
  const wrong = checkStep(step, draft, opening, password);
  if (step === 'picture' && !draft.picture && opening.picture === 'optional') wrong.picture = 'Tire ou escolha uma foto, ou toque em “Pular por enquanto”.';
  return wrong;
}

/** The field a refusal of the server is about, when a step of this form has it. */
export function fieldRefused(code: string | undefined, opening: SignupOpening, steps: Step[]): keyof Errors | null {
  const wrong = /^signup\.(name|registration|email|phone|unit|sector|picture|password)\.invalid$/.exec(code ?? '')?.[1] as keyof Errors | undefined;
  if (wrong && steps.includes(stepOf[wrong])) return wrong;
  if (code === 'signup.person.exists' || code === 'signup.person.waiting' || code === 'signup.roster.unknown') return opening.registration === 'none' ? 'name' : 'registration';
  return null;
}
