import { useState } from 'react';
import type { GameContent, GameModule, GameQuestion, GamificationGameType } from '@/api';
import { levelOf } from '@/games/difficulty';
import { emptyGameContent } from './GameContentEditor';

export interface QuestionDraft {
  text: string;
  optionsText: string;
  correctIndex: number;
  /** Which question of the game it is: it goes back as it came, so its answers stay with it when the questions change places. */
  number?: number | null;
}

export const emptyQuestion: QuestionDraft = { text: '', optionsText: '', correctIndex: 0 };
export const usesQuestions = (type: GamificationGameType) => type === 'Quiz' || type === 'Scenario';
export const optionLines = (text: string) => text.split('\n').map((option) => option.trim()).filter(Boolean);

function toDraft(question: GameQuestion): QuestionDraft {
  return { text: question.text, optionsText: question.options.join('\n'), correctIndex: question.correctIndex, number: question.number };
}

function toQuestion(draft: QuestionDraft): GameQuestion {
  return { text: draft.text.trim(), options: optionLines(draft.optionsText), correctIndex: draft.correctIndex, number: draft.number };
}

/**
 * The right answer is kept by its line: when lines come or go, it follows its text, and when that text is gone it is
 * asked again (-1) instead of passing to whatever took its place.
 */
function followCorrect(before: QuestionDraft, optionsText: string): number {
  const old = optionLines(before.optionsText);
  const now = optionLines(optionsText);
  const right = old[before.correctIndex];
  if (right === undefined || now[before.correctIndex] === right) return before.correctIndex;
  if (now.includes(right)) return now.indexOf(right);
  // the same lines, one of them being written
  return now.length === old.length ? before.correctIndex : -1;
}

/** What the form holds of a game, kept while it is tried or its kind is changed. */
export function useGameDraft({ module, initialType, subjectIds }: { module: GameModule | null; initialType: GamificationGameType | undefined; subjectIds: string[] }) {
  const [title, setTitle] = useState(module?.title ?? '');
  const [gameType, setGameType] = useState<GamificationGameType>(module?.gameType ?? initialType ?? 'Quiz');
  // a new game starts by its kind, chosen from the squares; the rest of the form comes after
  const [choosingType, setChoosingType] = useState(!module && !initialType);
  const [subjectsOpen, setSubjectsOpen] = useState(false);
  const [questions, setQuestions] = useState<QuestionDraft[]>(
    module && module.questions.length > 0 ? module.questions.map(toDraft) : [{ ...emptyQuestion }],
  );
  const [content, setContent] = useState<GameContent>(() => ({ ...emptyGameContent, ...module?.content, cards: module?.content?.cards ?? emptyGameContent.cards }));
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
    setQuestions((current) => current.map((item, itemIndex) => (itemIndex !== index ? item
      : { ...item, ...patch, ...(patch.optionsText === undefined ? {} : { correctIndex: followCorrect(item, patch.optionsText) }) })));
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

  return {
    title, setTitle, gameType, setGameType, choosingType, setChoosingType, subjectsOpen, setSubjectsOpen, questions, setQuestions, updateQuestion,
    content, setContent, testing, setTesting, countsForRanking, setCountsForRanking, difficulty, setDifficulty, chosenSubjects, toggleSubject, draftData,
  };
}
