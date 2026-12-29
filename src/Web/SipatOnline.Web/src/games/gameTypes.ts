import { Brain, Layers, Lightbulb, ListOrdered, MessageCircleQuestion, PackageOpen, Puzzle, Scissors, Search, Signpost, TextCursorInput, TextSearch, type LucideIcon } from 'lucide-react';
import type { GameModule, GamificationGameType } from '@/api';

interface GameTypeLook {
  label: string;
  icon: LucideIcon;
  /** Short how-to shown on the opening screen. */
  howTo: string[];
}

/** Whether the screen is touched with a finger: where the hand matters, the words say "dedo" or "mouse" by it. */
const byFinger = () => typeof window !== 'undefined' && !!window.matchMedia?.('(pointer: coarse)').matches;

/**
 * How this game is played, in the words of who plays it: the memory game says so when its cards are pictures and
 * texts, and "Corta o risco" talks about the mouse where there is no finger on the screen.
 */
export function howToOf({ gameType, content }: Pick<GameModule, 'gameType' | 'content'>): string[] {
  const { howTo } = gameLooks[gameType];
  if (gameType === 'Memory' && content?.pairs?.some(pair => pair.imageUrl)) return [howTo[0], 'Junte cada foto com o texto dela.', ...howTo.slice(2)];
  if (gameType === 'RiskCut' && !byFinger()) return [howTo[0], 'É arriscada? Arraste o mouse por cima para cortar.', ...howTo.slice(2)];
  return howTo;
}

export const gameLooks: Record<GamificationGameType, GameTypeLook> = {
  Quiz: {
    label: 'Quiz', icon: MessageCircleQuestion,
    howTo: ['Toque na resposta certa.', 'Acertar várias seguidas vale mais pontos.', 'Responder rápido também vale mais pontos.'],
  },
  Scenario: {
    label: 'Simulador de cenários', icon: Signpost,
    howTo: ['Leia a situação com atenção.', 'Escolha a atitude mais segura.', 'Acertar várias seguidas vale mais pontos.'],
  },
  RiskSpotting: {
    label: 'Caça aos riscos', icon: Search,
    howTo: ['Procure os riscos na imagem.', 'Toque em cada risco que encontrar.', 'Acertar vários seguidos vale mais pontos.'],
  },
  Memory: {
    label: 'Jogo da memória', icon: Brain,
    howTo: ['Vire duas cartas por vez.', 'Junte cada carta com a que combina com ela.', 'Achar pares seguidos vale mais pontos.'],
  },
  Puzzle: {
    label: 'Quebra-cabeça', icon: Puzzle,
    howTo: ['Arraste cada peça para o lugar dela.', 'Ou toque na peça e depois no lugar.', 'Olhe o desenho e o formato do encaixe.'],
  },
  SafeOrRisky: {
    label: 'Seguro ou arriscado?', icon: Layers,
    howTo: ['Leia a situação da carta.', 'Toque em Seguro ou em Arriscado. Também dá para arrastar a carta.', 'Acertar várias seguidas vale mais pontos.'],
  },
  Ordering: {
    label: 'Ordenação', icon: ListOrdered,
    howTo: ['Arraste cada etapa para o lugar dela, ou use as setas.', 'Monte o passo a passo na ordem certa.', 'Acertar de primeira vale mais pontos.'],
  },
  Sorting: {
    label: 'Separa certo', icon: PackageOpen,
    howTo: ['Leia a carta da vez.', 'Arraste para a caixa certa, ou toque na caixa.', 'Acertar várias seguidas vale mais pontos.'],
  },
  FillGap: {
    label: 'Complete a frase', icon: TextCursorInput,
    howTo: ['Leia a frase: falta uma palavra.', 'Toque na palavra que falta, ou arraste até a frase.', 'Acertar várias seguidas vale mais pontos.'],
  },
  WordSearch: {
    label: 'Caça-palavras', icon: TextSearch,
    howTo: ['Arraste da primeira à última letra da palavra.', 'Ou toque na primeira letra e depois na última.', 'Travou? Peça uma dica.'],
  },
  SecretWord: {
    label: 'Palavra secreta', icon: Lightbulb,
    howTo: ['Leia a dica e escolha as letras da palavra.', 'Cada letra errada apaga uma luz.', 'Cada luz acesa no fim vale mais pontos.'],
  },
  RiskCut: {
    label: 'Corta o risco', icon: Scissors,
    howTo: ['Leia a situação antes que o tempo acabe.', 'É arriscada? Passe o dedo por cima para cortar.', 'É segura? Deixe passar.'],
  },
};
