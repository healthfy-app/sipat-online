import { Play } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { createGameModule, setGameSubjects, updateGameModule, type GameModule, type GamificationGameType, type VideoSubject } from '@/api';
import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { limits } from '@/lib/limits';
import { useSending } from '@/lib/useSending';
import GameContentEditor from './GameContentEditor';
import GameLevelField from './GameLevelField';
import GameQuestionsEditor from './GameQuestionsEditor';
import GameRankingSwitch from './GameRankingSwitch';
import GameSubjectsField from './GameSubjectsField';
import GameTestRun from './GameTestRun';
import GameTypeBanner from './GameTypeBanner';
import GameTypeChoice from './GameTypeChoice';
import { usesQuestions } from './gameContent';
import { useGameDraft } from './useGameDraft';

/** Formulário de criação e edição de um jogo; usado dentro de um diálogo. */
export default function GameModuleForm({
  module,
  start = null,
  initialType,
  subjects = [],
  subjectIds = [],
  onBusyChange,
  onCancel,
  onSaved,
}: {
  module: GameModule | null;
  /** What a new game starts with, when it is made from another one. */
  start?: GameModule | null;
  /** The kind of a new game, when it is already known (created from the list of one kind); absent, the form asks first. */
  initialType?: GamificationGameType;
  /** The assuntos a game can be filed under (the videos' list), and the ones this game already has, or a new one starts with. */
  subjects?: VideoSubject[];
  subjectIds?: string[];
  onBusyChange: (busy: boolean) => void;
  onCancel: () => void;
  onSaved: (message: string, saved: GameModule) => Promise<void> | void;
}) {
  const draft = useGameDraft({ from: module ?? start, initialType, subjectIds });
  const { title, gameType, chosenSubjects, draftData } = draft;
  const { busy: isSaving, error, send } = useSending();
  // the game created, when what comes after it did not save: the next try goes on from it instead of creating another
  const [created, setCreated] = useState<GameModule | null>(null);

  if (draft.testing) {
    const data = draftData();
    return <GameTestRun game={{ ...data, title: data.title || 'Jogo sem nome', id: module?.id ?? 'draft', createdAt: '', usageCount: 0 }} onBack={() => draft.setTesting(false)} />;
  }

  if (draft.choosingType) return <GameTypeChoice onCancel={onCancel} onPick={(type) => { draft.setGameType(type); draft.setChoosingType(false); }} />;

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    onBusyChange(true);
    const data = draftData();
    void send(async () => {
      try {
        const known = module ?? created;
        const saved = known ? await updateGameModule(known.id, data) : await createGameModule(data);
        setCreated(saved);
        const filed = module ? subjectIds : [];
        const subjectsChanged = chosenSubjects.size !== filed.length || filed.some((id) => !chosenSubjects.has(id));
        if (subjects.length > 0 && subjectsChanged) await setGameSubjects(saved.id, [...chosenSubjects]);
        await onSaved(module ? `O jogo "${data.title}" foi atualizado.` : `O jogo "${data.title}" foi criado.`, saved);
      } finally {
        onBusyChange(false);
      }
    });
  }

  return (
    <form className="grid gap-4" onSubmit={handleSubmit}>
      <ErrorNote>{error}</ErrorNote>
      <GameTypeBanner gameType={gameType} onChange={() => draft.setChoosingType(true)} />

      <Field htmlFor="game-module-title" label="Nome do jogo">
        <Input data-autofocus id="game-module-title" maxLength={limits.gameTitle} required value={title} onChange={(event) => draft.setTitle(event.target.value)} />
      </Field>

      <GameLevelField difficulty={draft.difficulty} gameType={gameType} onChange={draft.setDifficulty} />

      <GameRankingSwitch checked={draft.countsForRanking} onChange={draft.setCountsForRanking} />

      {subjects.length > 0 && <GameSubjectsField chosen={chosenSubjects} onOpen={() => draft.setSubjectsOpen((open) => !open)} onToggle={draft.toggleSubject} open={draft.subjectsOpen} subjects={subjects} />}

      {usesQuestions(gameType) && <GameQuestionsEditor onChange={draft.setQuestions} onPatch={draft.updateQuestion} questions={draft.questions} />}
      {!usesQuestions(gameType) && <GameContentEditor content={draft.content} onChange={draft.setContent} type={gameType} />}

      <DialogActions>
        <Button className="sm:mr-auto" disabled={isSaving} onClick={() => draft.setTesting(true)} variant="ghost"><Play /> Testar jogo</Button>
        <Button disabled={isSaving} onClick={onCancel} variant="outline">Cancelar</Button>
        <Button disabled={isSaving} type="submit">{isSaving ? 'Salvando...' : module ? 'Salvar jogo' : 'Criar jogo'}</Button>
      </DialogActions>
    </form>
  );
}
