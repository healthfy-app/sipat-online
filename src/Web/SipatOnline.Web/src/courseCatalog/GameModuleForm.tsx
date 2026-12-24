import { ArrowLeft, Check, ChevronDown, Play, Plus, Trophy } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import {
  createGameModule,
  setGameSubjects,
  updateGameModule,
  type GameContent,
  type GameModule,
  type GameQuestion,
  type GamificationGameType,
  type VideoSubject,
} from '@/api';
import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect, Textarea } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import GameTypeGrid, { GameTypeIcon, gameTypeLook } from './GameTypeGrid';
import { gameTypeOptions } from '@/gamificationGames';
import GameContentEditor, { emptyGameContent } from './GameContentEditor';
import LazyGamePlayer from '@/games/LazyGamePlayer';
import { difficulties, levelHint, levelOf } from '@/games/difficulty';
import { cn } from '@/lib/utils';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';

interface QuestionDraft {
  text: string;
  optionsText: string;
  correctIndex: number;
}

const emptyQuestion: QuestionDraft = { text: '', optionsText: '', correctIndex: 0 };
const usesQuestions = (type: GamificationGameType) => type === 'Quiz' || type === 'Scenario';
const optionLines = (text: string) => text.split('\n').map((option) => option.trim()).filter(Boolean);

function toDraft(question: GameQuestion): QuestionDraft {
  return { text: question.text, optionsText: question.options.join('\n'), correctIndex: question.correctIndex };
}

function toQuestion(draft: QuestionDraft): GameQuestion {
  return { text: draft.text.trim(), options: optionLines(draft.optionsText), correctIndex: draft.correctIndex };
}

/** Formulário de criação e edição de um jogo; usado dentro de um diálogo. */
export default function GameModuleForm({
  module,
  initialType,
  subjects = [],
  subjectIds = [],
  onBusyChange,
  onCancel,
  onSaved,
}: {
  module: GameModule | null;
  /** The kind of a new game, when it is already known (created from the list of one kind); absent, the form asks first. */
  initialType?: GamificationGameType;
  /** The assuntos a game can be filed under (the videos' list), and the ones this game already has. */
  subjects?: VideoSubject[];
  subjectIds?: string[];
  onBusyChange: (busy: boolean) => void;
  onCancel: () => void;
  onSaved: (message: string, saved: GameModule) => Promise<void> | void;
}) {
  const [title, setTitle] = useState(module?.title ?? '');
  const [gameType, setGameType] = useState<GamificationGameType>(module?.gameType ?? initialType ?? 'Quiz');
  // a new game starts by its kind, chosen from the squares; the rest of the form comes after
  const [choosingType, setChoosingType] = useState(!module && !initialType);
  const [subjectsOpen, setSubjectsOpen] = useState(false);
  const [questions, setQuestions] = useState<QuestionDraft[]>(
    module && module.questions.length > 0 ? module.questions.map(toDraft) : [{ ...emptyQuestion }],
  );
  const [content, setContent] = useState<GameContent>(() => ({ ...emptyGameContent, ...module?.content, cards: module?.content?.cards ?? emptyGameContent.cards }));
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState('');
  const [testing, setTesting] = useState(false);
  const [countsForRanking, setCountsForRanking] = useState(module?.countsForRanking ?? false);
  const [difficulty, setDifficulty] = useState(() => levelOf(module ?? {}));
  const [chosenSubjects, setChosenSubjects] = useState<Set<string>>(() => new Set(subjectIds));
  const toggleSubject = (id: string) => setChosenSubjects((current) => {
    const next = new Set(current);
    if (!next.delete(id)) next.add(id);
    return next;
  });

  function updateQuestion(index: number, patch: Partial<QuestionDraft>) {
    setQuestions((current) => current.map((item, itemIndex) => (itemIndex === index ? { ...item, ...patch } : item)));
  }

  function draftData() {
    return {
      title: title.trim(),
      gameType,
      countsForRanking,
      difficulty,
      questions: usesQuestions(gameType) ? questions.map(toQuestion) : [],
      content: usesQuestions(gameType) ? null : {
        ...content,
        imageUrl: content.imageUrl?.trim() ?? null,
        items: content.items?.map((item) => item.trim()).filter(Boolean) ?? null,
        pairs: content.pairs?.map((pair) => ({ first: pair.first.trim(), second: pair.second.trim() })) ?? null,
        cards: content.cards?.map((card) => ({ ...card, text: card.text.trim(), explanation: card.explanation?.trim() || null })) ?? null,
      },
    };
  }

  if (testing) {
    const data = draftData();
    return (
      <div className="grid gap-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <p className="m-0 text-sm text-muted-foreground">Teste com o que está no formulário agora. Nada é salvo.</p>
          <Button onClick={() => setTesting(false)} size="sm" variant="outline"><ArrowLeft /> Voltar à edição</Button>
        </div>
        <LazyGamePlayer
          module={{ ...data, title: data.title || 'Jogo sem nome', id: module?.id ?? 'draft', createdAt: '', usageCount: 0 }}
          onClose={() => setTesting(false)}
        />
      </div>
    );
  }

  if (choosingType) {
    return (
      <div className="grid gap-4">
        <p className="m-0 text-sm text-muted-foreground">Que jogo você quer criar?</p>
        <GameTypeGrid compact modules={[]} onPick={(type) => { setGameType(type); setChoosingType(false); }} showCount={false} />
        <DialogActions><Button onClick={onCancel} variant="outline">Cancelar</Button></DialogActions>
      </div>
    );
  }

  const typeOption = gameTypeOptions.find((option) => option.value === gameType);
  const chosenList = subjects.filter((subject) => chosenSubjects.has(subject.id));
  const shownSubjects = subjectsOpen ? subjects : chosenList;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');
    setIsSaving(true);
    onBusyChange(true);
    const data = draftData();
    try {
      const saved = module ? await updateGameModule(module.id, data) : await createGameModule(data);
      const subjectsChanged = chosenSubjects.size !== subjectIds.length || subjectIds.some((id) => !chosenSubjects.has(id));
      if (subjects.length > 0 && subjectsChanged) await setGameSubjects(saved.id, [...chosenSubjects]);
      await onSaved(module ? `O jogo "${data.title}" foi atualizado.` : `O jogo "${data.title}" foi criado.`, saved);
    } catch (saveError) {
      setError(getErrorMessage(saveError));
    } finally {
      setIsSaving(false);
      onBusyChange(false);
    }
  }

  return (
    <form className="grid gap-4" onSubmit={handleSubmit}>
      <ErrorNote>{error}</ErrorNote>
      <div className="flex items-center gap-3 rounded-lg bg-muted/60 px-3 py-2.5">
        <GameTypeIcon type={gameType} />
        <span className="grid min-w-0 flex-1">
          <strong className="text-sm font-semibold leading-snug">{typeOption?.label}</strong>
          <span className="truncate text-[0.8125rem] text-muted-foreground">{gameTypeLook[gameType].short}</span>
        </span>
        <Button onClick={() => setChoosingType(true)} size="sm" variant="ghost">Trocar tipo</Button>
      </div>

      <Field htmlFor="game-module-title" label="Nome do jogo">
        <Input data-autofocus id="game-module-title" maxLength={limits.gameTitle} required value={title} onChange={(event) => setTitle(event.target.value)} />
      </Field>

      <fieldset className="m-0 grid gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Nível</legend>
        <div className="flex flex-wrap gap-2">
          {difficulties.map((item) => (
            <label
              className={cn(
                'flex min-h-9 cursor-pointer items-center rounded-full border px-4 text-sm font-medium transition-colors focus-within:ring-2 focus-within:ring-ring',
                difficulty === item.value ? 'border-primary bg-accent text-accent-foreground' : 'border-border text-muted-foreground hover:bg-muted/60',
              )}
              key={item.value}
            >
              <input checked={difficulty === item.value} className="sr-only" name="game-module-difficulty" onChange={() => setDifficulty(item.value)} type="radio" value={item.value} />
              {item.label}
            </label>
          ))}
        </div>
        <p className="m-0 text-[0.8125rem] text-muted-foreground">{levelHint(gameType, difficulty)}</p>
      </fieldset>

      <label className={cn(
        'flex cursor-pointer items-center gap-3 rounded-lg border px-3.5 py-2.5 transition-colors focus-within:ring-2 focus-within:ring-ring',
        countsForRanking ? 'border-gold-192 bg-warning-soft' : 'border-border hover:bg-muted/60',
      )}>
        <Trophy aria-hidden="true" className={cn('size-4 shrink-0 transition-colors', countsForRanking ? 'text-warning' : 'text-muted-foreground')} />
        <span className="grid min-w-0 flex-1">
          <span className="text-sm font-semibold">Vale para o ranking</span>
          <span className="text-[0.8125rem] text-muted-foreground">Os pontos deste jogo entram no ranking da empresa.</span>
        </span>
        <input checked={countsForRanking} className="peer sr-only" id="game-module-ranking" onChange={(event) => setCountsForRanking(event.target.checked)} type="checkbox" />
        <span aria-hidden="true" className="relative h-6 w-11 shrink-0 rounded-full bg-moss-142 transition-colors peer-checked:bg-primary after:absolute after:top-0.5 after:left-0.5 after:size-5 after:rounded-full after:bg-white after:shadow-sm after:transition-transform peer-checked:after:translate-x-5" />
      </label>

      {subjects.length > 0 && (
        <fieldset className="m-0 grid gap-2 border-0 p-0">
          <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Assuntos</legend>
          <div className="flex flex-wrap items-center gap-2">
            {shownSubjects.map((subject) => (
              <label
                className={cn(
                  'flex min-h-8 cursor-pointer items-center gap-1.5 rounded-full border px-3 text-[0.8125rem] font-medium transition-colors motion-safe:animate-arrive',
                  'focus-within:ring-2 focus-within:ring-ring',
                  chosenSubjects.has(subject.id) ? 'border-primary bg-accent text-accent-foreground' : 'border-border text-muted-foreground hover:bg-muted/60',
                )}
                key={subject.id}
              >
                <input checked={chosenSubjects.has(subject.id)} className="sr-only" onChange={() => toggleSubject(subject.id)} type="checkbox" />
                {chosenSubjects.has(subject.id) && <Check aria-hidden="true" className="size-3.5" />}
                <span data-no-translate>{subject.name}</span>
              </label>
            ))}
            <Button aria-expanded={subjectsOpen} onClick={() => setSubjectsOpen((open) => !open)} size="sm" variant="ghost">
              {subjectsOpen ? 'Mostrar só os escolhidos' : chosenList.length === 0 ? 'Escolher assuntos' : 'Trocar assuntos'}
              <ChevronDown className={cn('transition-transform duration-200', subjectsOpen && 'rotate-180')} />
            </Button>
          </div>
        </fieldset>
      )}

      {usesQuestions(gameType) && questions.map((question, index) => (
        <fieldset className="m-0 grid gap-3 rounded-lg border border-border p-4" key={index}>
          <legend className="px-1 text-[0.8125rem] font-semibold">Pergunta {index + 1}</legend>
          <Field htmlFor={`game-question-text-${index}`} label={`Texto da pergunta ${index + 1}`}>
            <Input id={`game-question-text-${index}`} maxLength={limits.gameQuestion} required value={question.text}
              onChange={(event) => updateQuestion(index, { text: event.target.value })} />
          </Field>
          <Field hint="Uma alternativa por linha (2 a 6)." htmlFor={`game-question-options-${index}`} label={`Alternativas da pergunta ${index + 1}`}>
            <Textarea id={`game-question-options-${index}`} required rows={3} value={question.optionsText}
              onChange={(event) => updateQuestion(index, { optionsText: event.target.value })} />
          </Field>
          <Field htmlFor={`game-question-correct-${index}`} label={`Alternativa correta da pergunta ${index + 1}`}>
            <NativeSelect id={`game-question-correct-${index}`} value={question.correctIndex}
              onChange={(event) => updateQuestion(index, { correctIndex: Number(event.target.value) })}>
              {optionLines(question.optionsText).map((option, optionIndex) => (
                <option data-no-translate key={optionIndex} value={optionIndex}>{option}</option>
              ))}
            </NativeSelect>
          </Field>
          {questions.length > 1 && (
            <Button className="justify-self-start" size="sm" variant="ghost"
              onClick={() => setQuestions((current) => current.filter((_, itemIndex) => itemIndex !== index))}>
              Remover pergunta {index + 1}
            </Button>
          )}
        </fieldset>
      ))}
      {usesQuestions(gameType) && questions.length < limits.gameQuestions && (
        <Button className="justify-self-start" variant="outline" onClick={() => setQuestions((current) => [...current, { ...emptyQuestion }])}>
          <Plus /> Adicionar pergunta
        </Button>
      )}
      {!usesQuestions(gameType) && <GameContentEditor content={content} onChange={setContent} type={gameType} />}

      <DialogActions>
        <Button className="sm:mr-auto" disabled={isSaving} onClick={() => setTesting(true)} variant="ghost"><Play /> Testar jogo</Button>
        <Button disabled={isSaving} onClick={onCancel} variant="outline">Cancelar</Button>
        <Button disabled={isSaving} type="submit">{isSaving ? 'Salvando...' : module ? 'Salvar jogo' : 'Criar jogo'}</Button>
      </DialogActions>
    </form>
  );
}
