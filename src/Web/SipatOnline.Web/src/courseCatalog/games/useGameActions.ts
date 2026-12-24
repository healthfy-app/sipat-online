import { useEffect, useRef, useState } from 'react';
import {
  createGameModule, deleteGameModule, getLibraryGameMetrics, setGameSubjects as fileGame, setGamesRanking,
  type GameDifficulty, type GameModule, type LibraryGameMetric,
} from '@/api';
import { pluralize } from '@/courseEditor/courseFormat';
import { levelLabel } from '@/games/difficulty';
import type { CatalogTab } from '@/courseCatalog/CatalogToolbar';
import { getErrorMessage } from '@/lib/errorMessage';

/** What is done with a game from the list (remove, another level, ranking), and how each goes with the participants. */
export function useGameActions({ tab, gameSubjects, setBusy: setIsDeleting, onError, onModulesChanged }: {
  tab: CatalogTab; gameSubjects: Map<string, string[]>; setBusy: (busy: boolean) => void;
  onError: (message: string) => void; onModulesChanged: (message: string) => Promise<void>;
}) {
  // versions created whose assuntos did not save: the next try goes on from them instead of creating others
  const unfiled = useRef(new Map<string, GameModule>());

  async function removeGame(module: GameModule) {
    const usage = module.usageCount > 0
      ? ` Ele está em ${pluralize(module.usageCount, 'treinamento', 'treinamentos')} e sairá desses treinamentos.`
      : '';
    if (!window.confirm(`Remover o jogo "${module.title}"?${usage}`)) return;
    onError('');
    setIsDeleting(true);
    try {
      await deleteGameModule(module.id);
      await onModulesChanged(`O jogo "${module.title}" foi removido.`);
    } catch (deleteError) {
      onError(getErrorMessage(deleteError));
    } finally {
      setIsDeleting(false);
    }
  }

  /** The same game at another level: a game of its own, with the same content and assuntos. */
  async function createVersion(module: GameModule, level: GameDifficulty) {
    onError('');
    setIsDeleting(true);
    try {
      const { title, gameType, questions, content, countsForRanking } = module;
      const asked = `${module.id}/${level}`;
      const saved = unfiled.current.get(asked) ?? await createGameModule({ title, gameType, questions, content, countsForRanking, difficulty: level });
      unfiled.current.set(asked, saved);
      const filed = gameSubjects.get(module.id) ?? [];
      if (filed.length > 0) await fileGame(saved.id, filed);
      unfiled.current.delete(asked);
      await onModulesChanged(`"${title}" agora também existe no nível ${levelLabel(level).toLowerCase()}.`);
    } catch (failure) {
      onError(getErrorMessage(failure));
    } finally {
      setIsDeleting(false);
    }
  }

  /** Makes games count for the ranking, or stop counting: one from its row, or every game the list is showing. */
  async function markRanking(games: GameModule[], counts: boolean) {
    if (games.length === 0) return;
    if (games.length > 1 && !window.confirm(counts
      ? `Fazer ${pluralize(games.length, 'jogo valer', 'jogos valerem')} para o ranking?`
      : `Tirar ${pluralize(games.length, 'jogo', 'jogos')} do ranking? Os pontos já feitos neles deixam de contar.`)) return;
    onError('');
    setIsDeleting(true);
    try {
      await setGamesRanking(games.map(game => game.id), counts);
      await onModulesChanged(games.length === 1
        ? (counts ? `"${games[0].title}" agora vale para o ranking.` : `"${games[0].title}" não vale mais para o ranking.`)
        : (counts ? `${pluralize(games.length, 'jogo agora vale', 'jogos agora valem')} para o ranking.` : `${pluralize(games.length, 'jogo saiu', 'jogos saíram')} do ranking.`));
    } catch (failure) {
      onError(getErrorMessage(failure));
    } finally {
      setIsDeleting(false);
    }
  }
  // how each game goes with the participants of every company; the list works without it
  const [gameMetrics, setGameMetrics] = useState<ReadonlyMap<string, LibraryGameMetric>>();
  useEffect(() => {
    if (tab !== 'modules') return;
    let current = true;
    getLibraryGameMetrics().then(list => { if (current && Array.isArray(list)) setGameMetrics(new Map(list.map(item => [item.id, item]))); }, () => undefined);
    return () => { current = false; };
  }, [tab]);

  return { removeGame, createVersion, markRanking, gameMetrics };
}
