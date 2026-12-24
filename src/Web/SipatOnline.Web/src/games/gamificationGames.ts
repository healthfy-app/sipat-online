import type { GamificationGameType } from '@/api';

interface GameTypeOption {
  value: GamificationGameType;
  label: string;
  description: string;
  /** Still plays and can be edited, but new games of this type cannot be created. */
  retired?: boolean;
}

export const gameTypeOptions: GameTypeOption[] = [
  { value: 'Quiz', label: 'Quiz', description: 'Perguntas de múltipla escolha com feedback, sem pontuação.' },
  { value: 'SafeOrRisky', label: 'Seguro ou arriscado?', description: 'Cartas com situações: o participante arrasta para seguro ou arriscado e vê o porquê.' },
  { value: 'RiskSpotting', label: 'Caça aos riscos', description: 'Encontrar perigos em uma imagem do ambiente de trabalho.', retired: true },
  { value: 'Puzzle', label: 'Quebra-cabeça', description: 'Montar uma imagem ou cartaz de segurança.' },
  { value: 'Memory', label: 'Jogo da memória', description: 'Encontrar os pares de cartas que combinam, como EPI e proteção ou termo e significado.' },
  { value: 'Scenario', label: 'Simulador de cenários', description: 'Escolher a melhor atitude em uma situação de risco.' },
  { value: 'Ordering', label: 'Ordenação', description: 'Colocar os passos de um procedimento na ordem correta.' },
];
