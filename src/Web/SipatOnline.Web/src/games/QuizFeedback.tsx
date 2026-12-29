import { motion } from 'motion/react';
import type { GameModule } from '@/api';
import { cn } from '@/lib/utils';
import { NextButton, secondsToRead } from './NextButton';
import { boardFoot, footButton } from './stageLooks';

/** What the answer was worth in words, and the way to the next question. */
export function QuizFeedback({ question, scenario, answered, correct, timedOut, isLast, reduced, byItself, waiting, onNext }: {
  question: GameModule['questions'][number]; scenario: boolean; answered: boolean; correct: boolean; timedOut: boolean;
  isLast: boolean; reduced: boolean; /** The next one comes after the time to read this, with nothing to touch. */ byItself: boolean;
  /** What to do while there is no answer, where the screen does not say it by itself. */
  waiting: string | null; onNext: () => void;
}) {
  return (
    <div className={cn(boardFoot, 'min-h-12')}>
      <p aria-live="polite" className={cn('m-0 min-w-0 text-base leading-snug font-semibold @lg:flex-[1_1_14rem]', !answered ? 'text-white/85' : correct ? 'text-mint' : 'text-coral-162')} role="status">
        {!answered ? waiting : timedOut ? `O tempo acabou. ${scenario ? 'O mais seguro' : 'A resposta correta'}: ${question.options[question.correctIndex]}` : correct
          ? (scenario ? 'Boa decisão! Essa é a atitude segura.' : 'Resposta correta!')
          : (scenario ? `Atitude arriscada. O mais seguro: ${question.options[question.correctIndex]}` : `A resposta correta é: ${question.options[question.correctIndex]}`)}
      </p>
      {answered && <motion.div animate={{ opacity: 1, scale: 1 }} initial={reduced ? false : { opacity: 0, scale: 0.9 }} transition={{ type: 'spring', stiffness: 420, damping: 24 }}>
        <NextButton by={byItself ? secondsToRead(question.options[question.correctIndex], correct) : null} className={footButton} onClick={onNext}>
          {isLast ? 'Ver resultado' : scenario ? 'Próxima situação' : 'Próxima pergunta'}
        </NextButton>
      </motion.div>}
    </div>
  );
}
