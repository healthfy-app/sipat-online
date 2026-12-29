import type { MotionValue } from 'motion/react';
import type { GameModule } from '@/api';
import { QuizChoice } from './QuizChoice';

/** The alternatives of the question, each a row of its own. */
export function QuizChoices({ question, choices, selected, answered, reduced, fingers, onChoose }: {
  question: GameModule['questions'][number]; choices: number[]; selected: number | null; answered: boolean; reduced: boolean;
  /** In front of the camera: the alternative whose fingers are up, and for how much of the time. */
  fingers: { place: number | null; fill: MotionValue<number> } | null;
  onChoose: (option: number) => void;
}) {
  return (
    <div aria-label="Alternativas" className="grid gap-2 @lg:grid-cols-2 @lg:gap-2.5" role="group">
      {choices.map((optionIndex, place) => <QuizChoice answered={answered} isAnswer={optionIndex === question.correctIndex} isPicked={optionIndex === selected}
        key={question.options[optionIndex]} onClick={() => onChoose(optionIndex)} option={question.options[optionIndex]} place={place} reduced={reduced}
        name={fingers ? `${place + 1}` : String.fromCharCode(65 + place)} shown={fingers?.place === place ? fingers.fill : null} />)}
    </div>
  );
}
