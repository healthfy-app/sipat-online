/** What the list above the days holds: videos (or the assuntos, on Bronze), games or draws. */
export type TrayMode = 'videos' | 'games' | 'draws';
export type TrayShown = TrayMode | 'subjects';

/** The list on screen: the one chosen while there is such a list, and Bronze, which picks ready trainings, sees the assuntos. */
export function shownTray(mode: TrayMode, { hasDraws, canCustomizeGrid, hasGames }: { hasDraws: boolean; canCustomizeGrid: boolean; hasGames: boolean }): TrayShown {
  if (hasDraws && mode === 'draws') return 'draws';
  if (!canCustomizeGrid) return 'subjects';
  return hasGames && mode === 'games' ? 'games' : 'videos';
}

export function trayLabels(current: TrayShown) {
  const section = current === 'videos' ? 'Biblioteca de vídeos' : current === 'games' ? 'Jogos' : 'Assuntos do acervo';
  const search = current === 'videos' ? 'Buscar vídeo' : current === 'games' ? 'Buscar jogo' : 'Buscar assunto';
  const hint = current === 'draws' ? 'Arraste um sorteio para um dia; um toque abre o sorteio.' : current === 'subjects' ? 'Arraste para um dia e ele traz todos os vídeos e jogos.'
    : current === 'games' ? 'Arraste um jogo para um dia; lá as setas mudam onde ele entra.' : 'Arraste um vídeo para um dia.';
  return { section, search, hint };
}
