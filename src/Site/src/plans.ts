import { Award, BookOpenCheck, CalendarClock, ChartColumn, Clapperboard, Copy, Gamepad2, ImagePlus, LayoutGrid, MessageCircle, MessagesSquare, Palette, Trophy, Users, type LucideIcon } from 'lucide-react';
import { digitsOf } from './lib/forms';

export type PlanName = 'Bronze' | 'Prata' | 'Ouro' | 'Diamante';
export const planNames: PlanName[] = ['Bronze', 'Prata', 'Ouro', 'Diamante'];

export interface Plan {
  name: PlanName;
  pitch: string;
  cta: string;
  /** What the list below starts with: each plan has everything of the one before. */
  head: string;
  features: { icon: LucideIcon; text: string }[];
}

/**
 * What each plan adds to the one before. The platform decides what a plan allows (PlanFeatures in the server and
 * plans/offers.ts in src/Web); this copy says the same in the site's words, so a change of plan there is a change here.
 */
export const plans: Plan[] = [
  {
    name: 'Bronze', pitch: 'Treinamentos prontos, no ar na data que você escolher.', cta: 'Começar no Bronze', head: 'Para começar:',
    features: [
      { icon: BookOpenCheck, text: 'Treinamentos prontos da SIPAT Online' },
      { icon: CalendarClock, text: 'Escolha a data e publique na hora' },
      { icon: ChartColumn, text: 'Relatório por dia de quem assistiu' },
      { icon: Award, text: 'Certificado padrão para cada pessoa' },
    ],
  },
  {
    name: 'Prata', pitch: 'Monte a SIPAT do jeito da sua empresa.', cta: 'Montar no Prata', head: 'Tudo do Bronze, mais:',
    features: [
      { icon: LayoutGrid, text: 'Monte a semana vídeo a vídeo, dia a dia' },
      { icon: CalendarClock, text: 'Datas, publicação e encerramento' },
      { icon: ImagePlus, text: 'Nome e capa do treinamento' },
      { icon: Users, text: 'Um treinamento para cada unidade e setor' },
      { icon: Copy, text: 'Duplique um treinamento inteiro' },
    ],
  },
  {
    name: 'Ouro', pitch: 'A SIPAT com a marca da sua empresa.', cta: 'Quero o Ouro', head: 'Tudo do Prata, mais:',
    features: [
      { icon: Palette, text: 'Logo e cores da empresa no portal' },
      { icon: ImagePlus, text: 'A capa da campanha na tela de entrada' },
      { icon: Award, text: 'Certificado com a cara da empresa' },
    ],
  },
  {
    name: 'Diamante', pitch: 'Tudo, com jogos, ranking, vídeos próprios e chat.', cta: 'Quero o Diamante', head: 'Tudo do Ouro, mais:',
    features: [
      { icon: Gamepad2, text: 'Mais de 200 jogos e quiz entre os vídeos' },
      { icon: Trophy, text: 'Ranking de pessoas, setores e unidades' },
      { icon: Clapperboard, text: 'Vídeos da própria empresa, 20 GB' },
      { icon: MessagesSquare, text: 'Comentários embaixo dos vídeos' },
      { icon: MessageCircle, text: 'Chat da empresa, com moderação' },
    ],
  },
];

/** The metal of each plan, the same of the platform (plans/metal.ts in src/Web): whatever sells a plan is made of it. */
export const metal: Record<PlanName, string> = {
  Bronze: 'bg-linear-to-br from-[#f7dcc0] via-[#e0a672] to-[#c38450] text-[#3d1f08]',
  Prata: 'bg-linear-to-br from-[#fafbfc] via-[#d6dde3] to-[#aab6c0] text-[#1b2733]',
  Ouro: 'bg-linear-to-br from-[#ffedbd] via-[#ffd166] to-[#eab02a] text-[#3d2c00]',
  Diamante: 'bg-linear-to-br from-[#effaff] via-[#a6e1fb] to-[#4fb9ea] text-[#06364f]',
};

export const isPlanName = (value: string | null): value is PlanName => planNames.includes(value as PlanName);

/**
 * The brackets of people the price is set by, as the owners' price sheet has them: 50 by 50 up to 500, 100 by 100 up to
 * 1,000 and 500 by 500 up to 2,000. A company is in the first bracket at or above its number of people, so up to 50
 * people it is the bracket of 50. Above 2,000 the price is a proposal: on 10/12/2026 Rafael Palma asked for it, since
 * few of their SIPATs are that big (the sheet goes on to 5,000).
 */
export const brackets = [
  50, 100, 150, 200, 250, 300, 350, 400, 450, 500,
  600, 700, 800, 900, 1000,
  1500, 2000,
] as const;
export type Bracket = (typeof brackets)[number];

/** The last bracket with a price on the page, as the page writes it: "2.000". */
export const largest = brackets[brackets.length - 1].toLocaleString('pt-BR');

/** The brackets the plans offer as buttons; any other number of people is typed in the field beside them. */
export const shortcuts: Bracket[] = [50, 100, 300, 500, 1000, 2000];

export const bracketOf = (people: number): Bracket | null => brackets.find(top => people <= top) ?? null;

/** Where a number of people falls, as the field under it says: "de 101 a 150 pessoas", "até 50 pessoas", or null above the last bracket. */
export function rangeText(people: number): string | null {
  const index = brackets.findIndex(top => people <= top);
  if (index < 0) return null;
  const top = brackets[index].toLocaleString('pt-BR');
  return index === 0 ? `até ${top} pessoas` : `de ${(brackets[index - 1] + 1).toLocaleString('pt-BR')} a ${top} pessoas`;
}

/**
 * The price of each plan for each bracket, in whole reais, for one SIPAT with 30 days of access: the "Preço Cliente"
 * (final customer) tab of the owners' sheet "Tabela de Preços SIPAT Online_V2", sent on 18/12/2026. Each plan has a
 * price per person that falls from 100 to 5,000 people (Bronze R$ 8,15 to R$ 2,25; Prata R$ 10,50 to R$ 2,63; Ouro
 * R$ 11,25 to R$ 3,00; Diamante R$ 13,60 to R$ 3,38), and the price is the top of the bracket times it. The values are
 * the sheet's, copied as it rounds them, the bracket of 50 included. The sheet's "Preço Revenda" tab, the table the
 * site had before, is not on the page.
 * A bracket without a price (null) shows "R$ [preço]" until it gets one.
 */
export const prices: Record<PlanName, Record<Bracket, number | null>> = {
  Bronze: {
    50: 512, 100: 815, 150: 1070, 200: 1298, 250: 1508, 300: 1704, 350: 1890, 400: 2068, 450: 2237, 500: 2400,
    600: 2712, 700: 3010, 800: 3288, 900: 3564, 1000: 3820,
    1500: 5010, 2000: 6080,
  },
  Prata: {
    50: 671, 100: 1050, 150: 1364, 200: 1642, 250: 1898, 300: 2133, 350: 2359, 400: 2568, 450: 2772, 500: 2970,
    600: 3336, 700: 3689, 800: 4024, 900: 4338, 1000: 4640,
    1500: 6030, 2000: 7260,
  },
  Ouro: {
    50: 711, 100: 1125, 150: 1472, 200: 1780, 250: 2063, 300: 2328, 350: 2580, 400: 2816, 450: 3047, 500: 3265,
    600: 3684, 700: 4081, 800: 4456, 900: 4815, 1000: 5170,
    1500: 6765, 2000: 8180,
  },
  Diamante: {
    50: 871, 100: 1360, 150: 1766, 200: 2124, 250: 2453, 300: 2760, 350: 3045, 400: 3320, 450: 3582, 500: 3835,
    600: 4308, 700: 4760, 800: 5184, 900: 5598, 1000: 5990,
    1500: 7770, 2000: 9360,
  },
};

export type Price = { kind: 'value'; value: number } | { kind: 'pending' } | { kind: 'proposal' };

/** Which table a price is read from: the page's, or the partner's, which only the server has. */
export type PriceTable = 'cliente' | 'revenda';
export type PriceValues = Record<PlanName, Record<Bracket, number>>;

/**
 * The table the purchase on screen is charged at. It is the page's, except in the checkout of a company of a partner:
 * the server sends the partner's table with that purchase, and from then on every price of that purchase (the summary, the payment, the
 * quote) is the partner's. Leaving the checkout puts the page's table back.
 */
let selling: PriceTable = 'cliente';
let resale: PriceValues | null = null;
export function sellAt(table: PriceTable, values: PriceValues | null = null) {
  selling = table;
  resale = values;
}

export function priceOf(plan: PlanName, people: number, table: PriceTable = selling): Price {
  const top = bracketOf(people);
  if (!top) return { kind: 'proposal' };
  const value = table === 'revenda' && resale ? resale[plan][top] : prices[plan][top];
  return value == null ? { kind: 'pending' } : { kind: 'value', value };
}

/** Whether the prices on screen are the partner's: whatever puts them on paper for the company's eyes must not. */
export const atResale = () => selling === 'revenda';

/** "R$ 1.490": the prices are whole reais, so no cents. */
export const priceText = (price: Price) =>
  price.kind === 'value' ? price.value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', minimumFractionDigits: 0, maximumFractionDigits: 0 })
    : price.kind === 'pending' ? 'R$ [preço]' : 'Sob proposta';

export function bracketText(people: number): string {
  const top = bracketOf(people);
  return top ? `até ${top.toLocaleString('pt-BR')} pessoas` : `mais de ${largest} pessoas`;
}

/**
 * How many people a field says: at least one, and an empty field counts as one while it is typed. Only the digits count,
 * so "1.500" is fifteen hundred.
 */
export const peopleFrom = (value: string) => Math.max(1, Math.min(1_000_000, Number(digitsOf(value)) || 1));
