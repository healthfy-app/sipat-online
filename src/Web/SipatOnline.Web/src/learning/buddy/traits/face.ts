import type { Choice, Eyes, FaceShape } from './choice';

/** What a face is made of. The place of a choice in its list is what is kept of it (look.ts): a new one goes at the end. */

export const shapes: FaceShape[] = [
  { id: 'marcado', label: 'Marcado', sideways: 0.0125 },
  { id: 'suave', label: 'Suave' },
  { id: 'redondo', label: 'Redondo', sideways: 0.0336 },
  { id: 'quadrado', label: 'Quadrado', sideways: 0.0135 },
  { id: 'fino', label: 'Fino', sideways: -0.044 },
  { id: 'coracao', label: 'Coração', sideways: -0.0017 },
  { id: 'comprido', label: 'Comprido', sideways: 0.0033 },
  { id: 'largo', label: 'Largo', sideways: 0.045 },
  { id: 'queixudo', label: 'Queixo forte', sideways: 0.0125 },
];

export const eyes: Eyes[] = [
  { id: 'redondo', label: 'Redondos' },
  { id: 'cilios', label: 'Com cílios' },
  { id: 'grande', label: 'Grandes' },
  { id: 'pequeno', label: 'Pequenos' },
  { id: 'amendoado', label: 'Amendoados' },
  { id: 'puxado', label: 'Puxados' },
  { id: 'caido', label: 'Caídos' },
  { id: 'sereno', label: 'Serenos', lid: 0.3 },
  { id: 'marcante', label: 'Cílios longos' },
  { id: 'delineado', label: 'Delineados' },
  { id: 'sorrindo', label: 'Sorrindo' },
  { id: 'dormindo', label: 'Fechados' },
];

export const brows: Choice[] = [
  { id: 'natural', label: 'Naturais' },
  { id: 'leve', label: 'Leves' },
  { id: 'grossa', label: 'Grossas' },
  { id: 'fina', label: 'Finas' },
  { id: 'arqueada', label: 'Arqueadas' },
  { id: 'reta', label: 'Retas' },
  { id: 'gentil', label: 'Gentis' },
  { id: 'decidida', label: 'Decididas' },
  { id: 'curta', label: 'Curtas' },
  { id: 'falhada', label: 'Com falha' },
  { id: 'junta', label: 'Juntas' },
  { id: 'sem', label: 'Sem sobrancelhas' },
];

export const noses: Choice[] = [
  { id: 'reto', label: 'Reto' },
  { id: 'delicado', label: 'Delicado' },
  { id: 'largo', label: 'Largo' },
  { id: 'achatado', label: 'Achatado' },
  { id: 'fino', label: 'Fino' },
  { id: 'comprido', label: 'Comprido' },
  { id: 'arrebitado', label: 'Arrebitado' },
  { id: 'aquilino', label: 'Aquilino' },
  { id: 'batata', label: 'Batatinha' },
  { id: 'botao', label: 'Botão' },
  { id: 'forte', label: 'Forte' },
];

export const mouths: Choice[] = [
  { id: 'leve', label: 'Sorriso leve' },
  { id: 'largo', label: 'Sorriso largo' },
  { id: 'dentinhos', label: 'Dentinhos' },
  { id: 'serena', label: 'Serena' },
  { id: 'lado', label: 'De lado' },
  { id: 'cheia', label: 'Lábios cheios' },
  { id: 'fina', label: 'Lábios finos' },
  { id: 'biquinho', label: 'Biquinho' },
];

export const ears: Choice[] = [
  { id: 'media', label: 'Médias' },
  { id: 'pequena', label: 'Pequenas' },
  { id: 'grande', label: 'Grandes' },
  { id: 'abano', label: 'De abano' },
];

export const beards: Choice[] = [
  { id: 'sem', label: 'Sem barba' },
  { id: 'por-fazer', label: 'Por fazer' },
  { id: 'curta', label: 'Curta' },
  { id: 'cheia', label: 'Cheia' },
  { id: 'longa', label: 'Comprida' },
  { id: 'trancada', label: 'Trançada' },
  { id: 'duas-trancas', label: 'Duas tranças' },
  { id: 'cavanhaque', label: 'Cavanhaque' },
  { id: 'mosqueteiro', label: 'Mosqueteiro' },
  { id: 'mosca', label: 'Mosca' },
  { id: 'bigode', label: 'Bigode' },
  { id: 'bigode-fino', label: 'Bigode fino' },
  { id: 'guidao', label: 'Bigode guidão' },
  { id: 'ferradura', label: 'Ferradura' },
  { id: 'costeletas', label: 'Costeletas' },
  { id: 'contorno', label: 'Contorno' },
];

/** the only ones a person may have several of */
export const marks: Choice[] = [
  { id: 'sardas', label: 'Sardas' },
  { id: 'sardas-muitas', label: 'Muitas sardas' },
  { id: 'pinta-boca', label: 'Pinta na boca' },
  { id: 'pinta-olho', label: 'Pinta no olho' },
  { id: 'rugas', label: 'Rugas' },
  { id: 'covinhas', label: 'Covinhas' },
  { id: 'olheiras', label: 'Olheiras' },
  { id: 'vitiligo', label: 'Vitiligo' },
  { id: 'nascenca', label: 'Marca de nascença' },
  { id: 'cicatriz', label: 'Cicatriz' },
  { id: 'espinhas', label: 'Espinhas' },
];
