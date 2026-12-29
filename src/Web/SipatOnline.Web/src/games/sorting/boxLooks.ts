import { boardWord } from '../words/boardWord';

/** Four colours that go well together, for groups of anything. */
const usual = ['bg-signal text-forest-deep', 'bg-mint text-forest-deep', 'bg-coral-270 text-forest-deep', 'bg-diamond text-forest-deep'];

/** Where the groups are the bins of selective collection, a game must not teach other colours. */
const bins: [starts: string[], look: string][] = [
  [['papel'], 'bg-bin-paper text-white'],
  [['plastico'], 'bg-bin-plastic text-white'],
  [['vidro', 'vidrio'], 'bg-bin-glass text-white'],
  [['meta'], 'bg-bin-metal text-forest-deep'],
  [['madeira', 'madera'], 'bg-bin-wood text-white'],
  [['perigos', 'residuoperigoso', 'residuosperigosos', 'lixoperigoso', 'peligros', 'residuopeligroso', 'residuospeligrosos'], 'bg-bin-dangerous text-forest-deep'],
  [['organico', 'lixoorganico'], 'bg-bin-organic text-white'],
  [['hospitalar', 'ambulatoria', 'servicodesaude', 'servicosdesaude'], 'bg-white text-forest-deep'],
  [['radioativo', 'radiactivo'], 'bg-bin-radioactive text-white'],
  [['naoreciclave', 'rejeito', 'lixocomum', 'comum', 'noreciclable'], 'bg-bin-general text-forest-deep'],
];
const binOf = (label: string) => bins.find(([starts]) => starts.some(start => boardWord(label).toLowerCase().startsWith(start)))?.[1];

/** The colour of each box: the official one when all of them are bins, or else the usual ones. */
export function boxLooks(labels: string[]) {
  const official = labels.map(binOf);
  return labels.map((_, place) => official.every(Boolean) ? official[place]! : usual[place % usual.length]);
}
