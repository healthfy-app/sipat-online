import { motion } from 'motion/react';
import { ArrowRight } from 'lucide-react';
import type { GameModule } from '@/api';
import { cn } from '@/lib/utils';
import { stageButton } from './stageLooks';

/** What the answer was worth in words, and the way to the next question. */
export function QuizFeedback({ question, scenario, answered, correct, timedOut, isLast, reduced, onNext }: {
  question: GameModule['questions'][number]; scenario: boolean; answered: boolean; correct: boolean; timedOut: boolean;
  isLast: boolean; reduced: boolean; onNext: () => void;
}) {
  return (
    <div className="flex min-h-12 flex-wrap items-center justify-between gap-3">
      <p aria-live="polite" className={cn('m-0 min-w-0 flex-[1_1_14rem] text-[0.9375rem] leading-snug font-semibold', correct ? 'text-mint' : 'text-coral-162')} role="status">
        {!answered ? '' : timedOut ? `O tempo acabou. ${scenario ? 'O mais seguro' : 'A resposta correta'}: ${question.options[question.correctIndex]}` : correct
          ? (scenario ? 'Boa decisão! Essa é a atitude segura.' : 'Resposta correta!')
          : (scenario ? `Atitude arriscada. O mais seguro: ${question.options[question.correctIndex]}` : `A resposta correta é: ${question.options[question.correctIndex]}`)}
      </p>
      {answered && <motion.button animate={{ opacity: 1, scale: 1 }} autoFocus className={stageButton.gold} initial={reduced ? false : { opacity: 0, scale: 0.9 }}
        onClick={onNext} transition={{ type: 'spring', stiffness: 420, damping: 24 }} type="button">
        {isLast ? 'Ver resultado' : scenario ? 'Próxima situação' : 'Próxima pergunta'}<ArrowRight aria-hidden="true" className="size-4" />
      </motion.button>}
    </div>
  );
}
