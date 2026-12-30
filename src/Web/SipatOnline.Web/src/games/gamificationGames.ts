import type { GamificationGameType } from '@/api';

interface GameTypeOption {
  value: GamificationGameType;
  label: string;
  description: string;
  /** Still plays and can be edited, but new games of this type cannot be created. */
  retired?: boolean;
}

export const gameTypeOptions: GameTypeOption[] = [
  { value: 'Quiz', label: 'Quiz', description: 'Perguntas de múltipla escolha, com a resposta na hora.' },
  { value: 'SafeOrRisky', label: 'Seguro ou arriscado?', description: 'Cartas com situações: o participante arrasta para seguro ou arriscado e vê o porquê.' },
  { value: 'RiskCut', label: 'Corta o risco', description: 'Situações passam na tela: o participante corta as arriscadas e deixa passar as seguras.' },
  { value: 'Sorting', label: 'Separa certo', description: 'Cartas que vão para a caixa certa: cada EPI no que ele protege, cada resíduo na sua lixeira.' },
  { value: 'FillGap', label: 'Complete a frase', description: 'Frases do treinamento com uma palavra faltando para encaixar.' },
  { value: 'Memory', label: 'Jogo da memória', description: 'Encontrar os pares de cartas que combinam, como EPI e proteção ou termo e significado.' },
  { value: 'WordSearch', label: 'Caça-palavras', description: 'Palavras do treinamento escondidas entre letras. Cada uma achada mostra o que significa.' },
  { value: 'SecretWord', label: 'Palavra secreta', description: 'Uma dica e as letras para descobrir a palavra antes de as luzes apagarem.' },
  { value: 'Puzzle', label: 'Quebra-cabeça', description: 'Montar uma imagem ou cartaz de segurança.' },
  { value: 'Scenario', label: 'Simulador de cenários', description: 'Escolher a melhor atitude em uma situação de risco.' },
  { value: 'Ordering', label: 'Ordenação', description: 'Colocar os passos de um procedimento na ordem correta.' },
  { value: 'RiskSpotting', label: 'Caça aos riscos', description: 'Encontrar perigos em uma imagem do ambiente de trabalho.', retired: true },
];
