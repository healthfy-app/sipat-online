import { useEffect, useRef, useState } from 'react';
import { motion } from 'motion/react';
import { ArrowRight, Check, ShieldAlert, X } from 'lucide-react';
import type { GameModule } from '@/api';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { prefersReducedMotion, shuffled, starsFor, type FinishGame, type GameAnswer, type useGameScore } from './gameKit';
import { stageButton, type HudProgress } from './GameShell';
import { AnswerClock, hardSeconds, levelOf, useAnswerClock } from './difficulty';

// at most 50 points a quick answer: the server's ceiling (GameScoreCeiling) counts on it
const fastWindowSeconds = 10;
/** What `selected` is when the time of the question ran out: no alternative was chosen. */
const timedOut = -1;

/**
 * Quiz and Scenario share the flow: one question at a time, instant feedback, combo and speed bonus. The question is a
 * card on the green stage and each alternative a row of its own, like the places of the ranking.
 */
export default function QuizGame({ module, score, onProgress, onFinish }: {
  module: GameModule; score: ReturnType<typeof useGameScore>;
  onProgress: (progress: HudProgress) => void; onFinish: FinishGame;
}) {
  const scenario = module.gameType === 'Scenario';
  const questions = module.questions;
  const [index, setIndex] = useState(0);
  const [selected, setSelected] = useState<number | null>(null);
  const askedAt = useRef(Date.now());
  // each question as it was answered, for the company's numbers
  const given = useRef<GameAnswer[]>([]);
  const heading = useRef<HTMLHeadingElement>(null);
  const question = questions[index];
  const level = levelOf(module);
  // the easy level leaves out about half of the wrong alternatives, drawn once per game; the places keep their order
  const [offered] = useState(() => questions.map(item => {
    const all = item.options.map((_, place) => place);
    if (level !== 'Easy' || all.length <= 2) return all;
    const wrong = shuffled(all.length).filter(place => place !== item.correctIndex);
    const kept = new Set([item.correctIndex, ...wrong.slice(0, Math.max(1, Math.ceil(all.length / 2) - 1))]);
    return all.filter(place => kept.has(place));
  }));
  const choices = offered[index];
  const isLast = index >= questions.length - 1;
  const answered = selected !== null;
  const correct = answered && selected === question.correctIndex;

  const clock = useAnswerClock(level === 'Hard' ? hardSeconds.question : null, index, !answered, () => {
    if (selected !== null) return;
    setSelected(timedOut);
    given.current.push({ index, correct: false, chosen: null });
    score.miss();
  });

  useEffect(() => { askedAt.current = Date.now(); if (index > 0) heading.current?.focus(); }, [index]);
  useEffect(() => {
    onProgress({ done: index + (answered ? 1 : 0), total: questions.length, label: scenario ? 'situações' : 'perguntas' });
  }, [index, answered, questions.length, scenario, onProgress]);

  function choose(option: number) {
    if (answered) return;
    setSelected(option);
    given.current.push({ index, correct: option === question.correctIndex, chosen: option });
    if (option === question.correctIndex) {
      score.hit(100);
      const seconds = (Date.now() - askedAt.current) / 1000;
      const bonus = Math.round(Math.max(0, fastWindowSeconds - seconds) * 5);
      if (bonus > 0 && !scenario) score.bonus(bonus);
    } else score.miss();
  }

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (answered || event.altKey || event.ctrlKey || event.metaKey) return;
      if (event.target instanceof HTMLInputElement || event.target instanceof HTMLTextAreaElement) return;
      const option = event.key.toUpperCase().charCodeAt(0) - 65;
      if (event.key.length === 1 && option >= 0 && option < choices.length) { event.preventDefault(); choose(choices[option]); }
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  function next() {
    if (!isLast) { setIndex(index + 1); setSelected(null); return; }
    const { score: points, hits, misses } = score.current();
    onFinish({ score: points, hits, misses, stars: starsFor(hits, misses, level), answers: given.current });
  }

  const reduced = prefersReducedMotion();
  return <div className="grid gap-3 px-3 pb-4 @lg:gap-4 @lg:px-5 @lg:pb-5" key={index}>
    {/* the question arrives from the side, as the next card of a deck */}
    <motion.div animate={{ opacity: 1, x: 0 }}
      className={cn('relative overflow-hidden rounded-3xl p-5 @lg:p-7',
        scenario ? 'bg-white/8 text-white ring-1 ring-white/14 ring-inset' : 'bg-white text-forest shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)]')}
      initial={reduced ? false : { opacity: 0, x: 32 }} transition={{ duration: 0.38, ease: easeOut }}>
      {/* a golden light in the corner of a situation: the moment to decide */}
      {scenario && <span aria-hidden="true" className="pointer-events-none absolute -top-16 -right-16 size-44 rounded-full bg-signal/20 blur-2xl" />}
      <p className={cn('relative m-0 mb-2 text-xs font-bold tracking-[0.08em] uppercase', scenario ? 'text-signal' : 'text-ink-quiet')}>
        {scenario ? <span className="inline-flex items-center gap-1.5"><ShieldAlert aria-hidden="true" className="size-4" />Situação {index + 1} de {questions.length}</span>
          : `Pergunta ${index + 1} de ${questions.length}`}
      </p>
      <h4 className={cn('relative m-0 font-display text-xl leading-snug font-bold text-balance outline-none @lg:text-2xl', scenario ? 'text-white' : 'text-forest-deep')} data-no-translate
        ref={heading} tabIndex={-1}>{question.text}</h4>
      {scenario && <p className="relative m-0 mt-2 text-[0.9375rem] text-white/70">O que você faz?</p>}
    </motion.div>

    <AnswerClock left={clock} total={hardSeconds.question} />

    <div aria-label="Alternativas" className="grid gap-2 @lg:grid-cols-2 @lg:gap-2.5" role="group">
      {choices.map((optionIndex, place) => {
        const option = question.options[optionIndex];
        const isAnswer = optionIndex === question.correctIndex;
        const isPicked = optionIndex === selected;
        const state = !answered ? 'idle' : isAnswer ? 'right' : isPicked ? 'wrong' : 'dim';
        const rest = { opacity: state === 'dim' ? 0.55 : 1, y: 0 };
        return <motion.button
          animate={reduced ? rest : state === 'wrong' ? { ...rest, x: [0, -8, 8, -5, 5, 0] } : state === 'right' && isPicked ? { ...rest, scale: [1, 1.04, 1] } : rest}
          className={cn('group relative m-0 flex min-h-16 w-full items-center gap-3 rounded-2xl border-0 px-3.5 py-3 text-left font-rank text-base leading-snug font-semibold text-forest ring-2 ring-inset',
            'transition-[translate,box-shadow,background-color] duration-150 ease-out focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-signal',
            state === 'idle' && 'cursor-pointer bg-white ring-transparent hover:-translate-y-0.5 hover:ring-signal hover:shadow-[0_16px_30px_-18px_rgb(0_0_0/80%)]',
            state === 'right' && 'bg-moss-42 ring-action',
            state === 'wrong' && 'bg-coral-51 ring-destructive',
            state === 'dim' && 'bg-white ring-transparent')}
          disabled={answered} initial={reduced ? false : { opacity: 0, y: 14 }} key={option} onClick={() => choose(optionIndex)}
          transition={answered ? { duration: 0.4 } : { delay: 0.1 + place * 0.06, duration: 0.35, ease: easeOut }} type="button">
          <span aria-hidden="true" className={cn('relative grid size-9 shrink-0 place-items-center rounded-full font-display text-sm font-bold transition-colors duration-150',
            state === 'right' ? 'bg-action text-white' : state === 'wrong' ? 'bg-destructive text-white'
              : state === 'idle' ? 'bg-forest text-white group-hover:bg-signal group-hover:text-forest-deep' : 'bg-forest text-white')}>
            {state === 'right' ? <Check className="size-4" /> : state === 'wrong' ? <X className="size-4" /> : String.fromCharCode(65 + place)}
            {state === 'right' && isPicked && <>
              <Sparkle className="absolute -top-2 -right-2 size-3 text-gold-193 opacity-0 motion-safe:animate-twinkle" />
              <Sparkle className="absolute -bottom-1.5 -left-2 size-2 text-action opacity-0 motion-safe:animate-twinkle [animation-delay:700ms]" />
            </>}
          </span>
          <span className="min-w-0 flex-1 [overflow-wrap:anywhere]" data-no-translate>{option}</span>
        </motion.button>;
      })}
    </div>

    <div className="flex min-h-12 flex-wrap items-center justify-between gap-3">
      <p aria-live="polite" className={cn('m-0 min-w-0 flex-[1_1_14rem] text-[0.9375rem] leading-snug font-semibold', correct ? 'text-mint' : 'text-coral-162')} role="status">
        {!answered ? '' : selected === timedOut ? `O tempo acabou. ${scenario ? 'O mais seguro' : 'A resposta correta'}: ${question.options[question.correctIndex]}` : correct
          ? (scenario ? 'Boa decisão! Essa é a atitude segura.' : 'Resposta correta!')
          : (scenario ? `Atitude arriscada. O mais seguro: ${question.options[question.correctIndex]}` : `A resposta correta é: ${question.options[question.correctIndex]}`)}
      </p>
      {answered && <motion.button animate={{ opacity: 1, scale: 1 }} autoFocus className={stageButton.gold} initial={reduced ? false : { opacity: 0, scale: 0.9 }}
        onClick={next} transition={{ type: 'spring', stiffness: 420, damping: 24 }} type="button">
        {isLast ? 'Ver resultado' : scenario ? 'Próxima situação' : 'Próxima pergunta'}<ArrowRight aria-hidden="true" className="size-4" />
      </motion.button>}
    </div>
  </div>;
}
