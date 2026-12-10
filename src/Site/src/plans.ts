import { Award, BookOpenCheck, CalendarClock, ChartColumn, Clapperboard, Copy, Gamepad2, ImagePlus, LayoutGrid, MessageCircle, MessagesSquare, Palette, Trophy, Users, type LucideIcon } from 'lucide-react';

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
    name: 'Bronze', pitch: 'Treinamentos prontos da SIPAT Online, no ar na data que você escolher.', cta: 'Começar no Bronze', head: 'Para começar:',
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
 * 1,000 and 500 by 500 up to 5,000. A company is in the first bracket at or above its number of people, so up to 50
 * people it is the bracket of 50. Above the last one, the price is a proposal.
 */
export const brackets = [
  50, 100, 150, 200, 250, 300, 350, 400, 450, 500,
  600, 700, 800, 900, 1000,
  1500, 2000, 2500, 3000, 3500, 4000, 4500, 5000,
] as const;
export type Bracket = (typeof brackets)[number];

/** The last bracket with a price on the page, as the page writes it: "5.000". */
export const largest = brackets[brackets.length - 1].toLocaleString('pt-BR');

/** The brackets the plans offer as buttons; any other number of people is typed in the field beside them. */
export const shortcuts: Bracket[] = [100, 300, 500, 1000, 2000, 5000];

export const bracketOf = (people: number): Bracket | null => brackets.find(top => people <= top) ?? null;

/** Where a number of people falls, as the field under it says: "de 101 a 150 pessoas", "até 50 pessoas", or null above the last bracket. */
export function rangeText(people: number): string | null {
  const index = brackets.findIndex(top => people <= top);
  if (index < 0) return null;
  const top = brackets[index].toLocaleString('pt-BR');
  return index === 0 ? `até ${top} pessoas` : `de ${(brackets[index - 1] + 1).toLocaleString('pt-BR')} a ${top} pessoas`;
}

/**
 * The price of each plan for each bracket, in whole reais, for one SIPAT with 30 days of access: "Projeção 1" of the
 * owners' sheet "Tabela de Preços SIPAT Online", chosen on 10/12/2026. Each plan has a price per person that falls from
 * 100 to 5,000 people (Bronze R$ 6,50 to R$ 1,50; Prata R$ 7,00 to R$ 1,75; Ouro R$ 7,50 to R$ 2,00; Diamante R$ 8,00 to
 * R$ 2,25), and the price is the top of the bracket times it. The values are the sheet's, copied as it rounds them.
 * The sheet starts at 100: the bracket of 50 was set on 10/12/2026 at the price per person of the bracket of 100, the
 * sheet's ceiling, so it costs half of it.
 * A bracket without a price (null) shows "R$ [preço]" until it gets one.
 */
export const prices: Record<PlanName, Record<Bracket, number | null>> = {
  Bronze: {
    50: 325, 100: 650, 150: 837, 200: 1002, 250: 1153, 300: 1293, 350: 1421, 400: 1548, 450: 1665, 500: 1780,
    600: 1992, 700: 2191, 800: 2384, 900: 2565, 1000: 2740,
    1500: 3540, 2000: 4220, 2500: 4875, 3000: 5460, 3500: 5985, 4000: 6520, 4500: 7020, 5000: 7500,
  },
  Prata: {
    50: 350, 100: 700, 150: 909, 200: 1096, 250: 1265, 300: 1422, 350: 1572, 400: 1712, 450: 1850, 500: 1980,
    600: 2226, 700: 2457, 800: 2680, 900: 2889, 1000: 3100,
    1500: 4020, 2000: 4840, 2500: 5600, 3000: 6300, 3500: 6965, 4000: 7560, 4500: 8190, 5000: 8750,
  },
  Ouro: {
    50: 375, 100: 750, 150: 981, 200: 1186, 250: 1375, 300: 1551, 350: 1719, 400: 1880, 450: 2030, 500: 2175,
    600: 2454, 700: 2723, 800: 2968, 900: 3213, 1000: 3450,
    1500: 4500, 2000: 5460, 2500: 6325, 3000: 7140, 3500: 7910, 4000: 8640, 4500: 9315, 5000: 10000,
  },
  Diamante: {
    50: 400, 100: 800, 150: 1052, 200: 1278, 250: 1485, 300: 1680, 350: 1866, 400: 2040, 450: 2210, 500: 2375,
    600: 2682, 700: 2982, 800: 3264, 900: 3528, 1000: 3790,
    1500: 4980, 2000: 6060, 2500: 7050, 3000: 7980, 3500: 8855, 4000: 9680, 4500: 10485, 5000: 11250,
  },
};

export type Price = { kind: 'value'; value: number } | { kind: 'pending' } | { kind: 'proposal' };

export function priceOf(plan: PlanName, people: number): Price {
  const top = bracketOf(people);
  if (!top) return { kind: 'proposal' };
  const value = prices[plan][top];
  return value == null ? { kind: 'pending' } : { kind: 'value', value };
}

/** "R$ 1.490": the prices are whole reais, so no cents. */
export const priceText = (price: Price) =>
  price.kind === 'value' ? price.value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', minimumFractionDigits: 0, maximumFractionDigits: 0 })
    : price.kind === 'pending' ? 'R$ [preço]' : 'Sob proposta';

export function bracketText(people: number): string {
  const top = bracketOf(people);
  return top ? `até ${top.toLocaleString('pt-BR')} pessoas` : `mais de ${largest} pessoas`;
}

/** How many people a field says: at least one, and an empty field counts as one while it is typed. */
export const peopleFrom = (value: string) => Math.max(1, Math.min(1_000_000, Number.parseInt(value, 10) || 1));
