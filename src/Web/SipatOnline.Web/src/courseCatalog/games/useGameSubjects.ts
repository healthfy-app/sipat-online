import { useEffect, useMemo, useState } from 'react';
import { listGameSubjects, listSubjects, type VideoSubject } from '@/api';

/** The assuntos of the games: the list of them, and which each game is in (by id and by name). */
export function useGameSubjects() {
  // the assuntos come apart from the games: the list still shows if they fail
  const [subjects, setSubjects] = useState<VideoSubject[]>([]);
  const [gameSubjects, setGameSubjects] = useState<Map<string, string[]>>(new Map());
  async function loadSubjects() {
    try {
      const [list, links] = await Promise.all([listSubjects(), listGameSubjects()]);
      setSubjects([...list].sort((a, b) => a.name.localeCompare(b.name, 'pt-BR')));
      setGameSubjects(new Map(links.map((item) => [item.moduleId, item.subjectIds])));
    } catch { /* the games show without their assuntos */ }
  }
  useEffect(() => { void loadSubjects(); }, []);
  const subjectNames = useMemo(() => {
    const names = new Map(subjects.map((item) => [item.id, item.name]));
    return new Map([...gameSubjects].map(([moduleId, ids]) => [moduleId, ids.map((id) => names.get(id)).filter((name): name is string => !!name).sort((a, b) => a.localeCompare(b, 'pt-BR'))]));
  }, [subjects, gameSubjects]);

  return { subjects, gameSubjects, subjectNames, loadSubjects };
}
