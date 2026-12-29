import { Brain, Layers, Lightbulb, ListOrdered, MessageCircleQuestion, PackageOpen, Puzzle, Scissors, Search, Signpost, TextCursorInput, TextSearch, type LucideIcon } from 'lucide-react';
import type { GameModule, GamificationGameType } from '@/api';

interface GameTypeLook {
  label: string;
  icon: LucideIcon;
  /** Short how-to shown on the opening screen. */
  howTo: string[];
}

/** How this game is played: the memory game says so when its cards are pictures and texts. */
export function howToOf({ gameType, content }: Pick<GameModule, 'gameType' | 'content'>): string[] {
  const { howTo } = gameLooks[gameType];
  return gameType === 'Memory' && content?.pairs?.some(pair => pair.imageUrl) ? [howTo[0], 'Junte cada foto com o texto dela.', ...howTo.slice(2)] : howTo;
}

export const gameLooks: Record<GamificationGameType, GameTypeLook> = {
  Quiz: {
    label: 'Quiz', icon: MessageCircleQuestion,
    howTo: ['Toque na alternativa certa.', 'Acertos seguidos multiplicam seus pontos.', 'Responder rápido vale bônus.'],
  },
  Scenario: {
    label: 'Simulador de cenários', icon: Signpost,
    howTo: ['Leia a situação com atenção.', 'Escolha a atitude mais segura.', 'Boas decisões seguidas multiplicam seus pontos.'],
  },
  RiskSpotting: {
    label: 'Caça aos riscos', icon: Search,
    howTo: ['Use a lanterna para varrer a imagem.', 'Clique em cada risco que encontrar.', 'Cliques no lugar errado quebram o combo.'],
  },
  Memory: {
    label: 'Jogo da memória', icon: Brain,
    howTo: ['Vire duas cartas por vez.', 'Junte cada carta com a que combina com ela.', 'Pares seguidos multiplicam seus pontos.'],
  },
  Puzzle: {
    label: 'Quebra-cabeça', icon: Puzzle,
    howTo: ['Arraste cada peça para o lugar dela.', 'Ou toque na peça e depois no lugar.', 'Olhe o desenho e o formato do encaixe.'],
  },
  SafeOrRisky: {
    label: 'Seguro ou arriscado?', icon: Layers,
    howTo: ['Leia a situação de cada carta.', 'Arraste para a direita se for seguro e para a esquerda se for arriscado (ou use os botões e as setas).', 'Acertos seguidos multiplicam seus pontos.'],
  },
  Ordering: {
    label: 'Ordenação', icon: ListOrdered,
    howTo: ['Arraste as etapas pela alça ou use as setas.', 'Monte o procedimento na ordem certa.', 'Acertar de primeira vale mais pontos.'],
  },
  Sorting: {
    label: 'Separa certo', icon: PackageOpen,
    howTo: ['Leia a carta da vez.', 'Arraste para a caixa certa, ou toque na caixa.', 'Acertos seguidos multiplicam seus pontos.'],
  },
  FillGap: {
    label: 'Complete a frase', icon: TextCursorInput,
    howTo: ['Leia a frase com um espaço vazio.', 'Arraste a palavra que falta, ou toque nela.', 'Acertos seguidos multiplicam seus pontos.'],
  },
  WordSearch: {
    label: 'Caça-palavras', icon: TextSearch,
    howTo: ['Arraste da primeira à última letra da palavra.', 'Ou toque na primeira letra e depois na última.', 'Travou? Peça uma dica.'],
  },
  SecretWord: {
    label: 'Palavra secreta', icon: Lightbulb,
    howTo: ['Leia a dica e escolha as letras da palavra.', 'Cada letra errada apaga uma luz.', 'Luz acesa no fim vale mais pontos.'],
  },
  RiskCut: {
    label: 'Corta o risco', icon: Scissors,
    howTo: ['Leia a situação antes que o tempo acabe.', 'É arriscada? Passe o dedo ou o mouse por cima e corte.', 'É segura? Deixe passar.'],
  },
};
