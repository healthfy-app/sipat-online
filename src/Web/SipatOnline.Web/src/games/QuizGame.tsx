import { useEffect, useRef, useState } from 'react';
import { fingersHeldFor, useFingerChoice } from './camera/useFingerChoice';
import { prefersReducedMotion, resultOf, type BoardProps, type GameAnswer } from './gameKit';
import { offeredChoices } from './offeredChoices';
import { QuizChoices } from './QuizChoices';
import { QuizFeedback } from './QuizFeedback';
import { QuizQuestion } from './QuizQuestion';
import { AnswerClock, hardSeconds, levelOf, useAnswerClock } from './difficulty';

// at most 50 points a quick answer: the server's ceiling (GameScoreCeiling) counts on it
const fastWindowSeconds = 10;
/** What `selected` is when the time of the question ran out: no alternative was chosen. */
const timedOut = -1;

/**
 * Quiz and Scenario share the flow: one question at a time, instant feedback, combo and speed bonus. The question is a
 * card on the green stage and each alternative a row of its own, like the places of the ranking. In front of the camera
 * the alternatives have numbers, and are chosen by showing as many fingers.
 */
export default function QuizGame({ module, score, camera, onProgress, onFinish }: BoardProps) {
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
  const [offered] = useState(() => offeredChoices(questions, level));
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
    onProgress({ done: index + (answered ? 1 : 0), total: questions.length, label: scenario ? 'situações' : 'perguntas', counted: true, timed: level === 'Hard' });
  }, [index, answered, questions.length, scenario, level, onProgress]);

  /** `held` is the time the gesture itself took, in seconds: it is not charged. */
  function choose(option: number, held = 0) {
    if (answered) return;
    setSelected(option);
    given.current.push({ index, correct: option === question.correctIndex, chosen: option });
    if (option === question.correctIndex) {
      score.hit(100);
      const seconds = Math.max(0, (Date.now() - askedAt.current) / 1000 - held);
      const bonus = Math.round(Math.max(0, fastWindowSeconds - seconds) * 5);
      if (bonus > 0 && !scenario) score.bonus(bonus);
    } else score.miss();
  }

  const fingers = useFingerChoice(camera, choices.length, index, place => choose(choices[place], fingersHeldFor / 1000));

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
    const review = given.current.filter(answer => !answer.correct)
      .map(answer => ({ asked: questions[answer.index].text, right: questions[answer.index].options[questions[answer.index].correctIndex] }));
    onFinish(resultOf(score, level, { answers: given.current, review }));
  }

  const reduced = prefersReducedMotion();
  return <div className="flex flex-1 flex-col gap-3 px-3 pb-4 @lg:gap-4 @lg:px-5 @lg:pb-5" key={index}>
    <QuizQuestion camera={camera} heading={heading} number={index + 1} reduced={reduced} scenario={scenario} text={question.text} total={questions.length} />

    <AnswerClock left={clock} total={hardSeconds.question} />

    <QuizChoices answered={answered} choices={choices} fingers={camera && fingers} onChoose={option => choose(option)} question={question} reduced={reduced} selected={selected} />

    <QuizFeedback answered={answered} byItself={!!camera} isLast={isLast} waiting={camera && (fingers.old ? 'Abaixe a mão e mostre de novo.' : 'Mostre com os dedos o número da resposta.')} onNext={next} question={question} reduced={reduced} scenario={scenario} timedOut={selected === timedOut} correct={correct} />
  </div>;
}
