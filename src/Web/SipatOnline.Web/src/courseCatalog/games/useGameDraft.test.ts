import { act, renderHook } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { useGameDraft } from './useGameDraft';

describe('the right answer of a question', () => {
  const module = { id: 'g', title: 'Escada', gameType: 'Quiz' as const, createdAt: '', usageCount: 0, questions: [{ text: 'O que fazer?', options: ['Subir', 'Desligar', 'Pedir ajuda'], correctIndex: 1 }] };

  it('follows its text when lines come or go, and is asked again when it goes', () => {
    const { result } = renderHook(() => useGameDraft({ from: module, initialType: undefined, subjectIds: [] }));
    const write = (optionsText: string) => act(() => result.current.updateQuestion(0, { optionsText }));
    write('Desligar\nPedir ajuda');
    expect(result.current.questions[0].correctIndex).toBe(0);
    write('Parar\nDesligar\nPedir ajuda');
    expect(result.current.questions[0].correctIndex).toBe(1);
    write('Parar\nDesligar e bloquear\nPedir ajuda');
    expect(result.current.questions[0].correctIndex).toBe(1);
    write('Parar\nPedir ajuda');
    expect(result.current.questions[0].correctIndex).toBe(-1);
  });
});
