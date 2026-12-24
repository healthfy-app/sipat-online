import { Plus } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect, Textarea } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { emptyQuestion, optionLines, type QuestionDraft } from './useGameDraft';

/** The questions of a quiz or of a scenario, one box each. */
export default function GameQuestionsEditor({ questions, onPatch, onChange }: {
  questions: QuestionDraft[]; onPatch: (index: number, patch: Partial<QuestionDraft>) => void;
  onChange: (change: (questions: QuestionDraft[]) => QuestionDraft[]) => void;
}) {
  return (
    <>
      {questions.map((question, index) => (
        <fieldset className="m-0 grid gap-3 rounded-lg border border-border p-4" key={index}>
          <legend className="px-1 text-[0.8125rem] font-semibold">Pergunta {index + 1}</legend>
          <Field htmlFor={`game-question-text-${index}`} label={`Texto da pergunta ${index + 1}`}>
            <Input id={`game-question-text-${index}`} maxLength={limits.gameQuestion} required value={question.text}
              onChange={(event) => onPatch(index, { text: event.target.value })} />
          </Field>
          <Field hint="Uma alternativa por linha (2 a 6)." htmlFor={`game-question-options-${index}`} label={`Alternativas da pergunta ${index + 1}`}>
            <Textarea id={`game-question-options-${index}`} required rows={3} value={question.optionsText}
              onChange={(event) => onPatch(index, { optionsText: event.target.value })} />
          </Field>
          <Field htmlFor={`game-question-correct-${index}`} label={`Alternativa correta da pergunta ${index + 1}`}>
            <NativeSelect id={`game-question-correct-${index}`} required value={question.correctIndex < 0 ? '' : question.correctIndex}
              onChange={(event) => onPatch(index, { correctIndex: Number(event.target.value) })}>
              {question.correctIndex < 0 && <option value="">Escolha de novo a alternativa certa</option>}
              {optionLines(question.optionsText).map((option, optionIndex) => (
                <option data-no-translate key={optionIndex} value={optionIndex}>{option}</option>
              ))}
            </NativeSelect>
          </Field>
          {questions.length > 1 && (
            <Button className="justify-self-start" size="sm" variant="ghost"
              onClick={() => onChange((current) => current.filter((_, itemIndex) => itemIndex !== index))}>
              Remover pergunta {index + 1}
            </Button>
          )}
        </fieldset>
      ))}
      {questions.length < limits.gameQuestions && (
        <Button className="justify-self-start" variant="outline" onClick={() => onChange((current) => [...current, { ...emptyQuestion }])}>
          <Plus /> Adicionar pergunta
        </Button>
      )}
    </>
  );
}
