import { motion, type MotionValue } from 'motion/react';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { QuizChoiceMark } from './QuizChoiceMark';

/** One alternative: it waits, or shows whether it was the right one and whether it was the one picked. */
export function QuizChoice({ option, name, place, answered, isAnswer, isPicked, reduced, shown, onClick }: {
  option: string; /** The letter it goes by, or its number for who answers with the fingers. */ name: string; place: number; answered: boolean; isAnswer: boolean; isPicked: boolean; reduced: boolean;
  /** While its fingers are up in front of the camera: how much of the time has gone by. */ shown: MotionValue<number> | null; onClick: () => void;
}) {
  const state = !answered ? 'idle' : isAnswer ? 'right' : isPicked ? 'wrong' : 'dim';
  const rest = { opacity: state === 'dim' ? 0.55 : 1, y: 0 };
  return (
    <motion.button
      animate={reduced ? rest : state === 'wrong' ? { ...rest, x: [0, -8, 8, -5, 5, 0] } : state === 'right' && isPicked ? { ...rest, scale: [1, 1.04, 1] } : rest}
      className={cn('group relative m-0 flex min-h-16 w-full items-center gap-3 rounded-2xl border-0 px-3.5 py-3 text-left font-rank text-base leading-snug font-semibold text-forest ring-2 ring-inset',
        'transition-[translate,scale,box-shadow,background-color] duration-150 ease-out focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-signal',
        state === 'idle' && 'cursor-pointer bg-white ring-transparent hover:-translate-y-0.5 hover:ring-signal hover:shadow-[0_16px_30px_-18px_rgb(0_0_0/80%)] active:scale-[0.985]',
        state === 'idle' && shown && 'ring-signal',
        state === 'right' && 'bg-moss-42 ring-action',
        state === 'wrong' && 'bg-coral-51 ring-destructive',
        state === 'dim' && 'bg-white ring-transparent')}
      disabled={answered} initial={reduced ? false : { opacity: 0, y: 14 }} onClick={onClick}
      transition={answered ? { duration: 0.4 } : { delay: 0.1 + place * 0.06, duration: 0.35, ease: easeOut }} type="button">
      <QuizChoiceMark fill={shown} isPicked={isPicked} name={name} state={state} />
      <span className="min-w-0 flex-1 [overflow-wrap:anywhere]" data-no-translate>{option}</span>
    </motion.button>
  );
}
