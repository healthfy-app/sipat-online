import { ArrowUp } from 'lucide-react';
import { button } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, scrollToPart, Words } from '../lib/motion';
import { metal, planNames, planWith, type PlanName } from '../plans';

export type Answers = [boolean | null, boolean | null, boolean | null];

const questions = [
  { text: 'Vocês vão montar a semana do zero?', yes: 'Sim, do nosso jeito', no: 'Não, quero pronta' },
  { text: 'A marca da empresa precisa aparecer no portal e no certificado?', yes: 'Sim', no: 'Não' },
  { text: 'Querem jogos, ranking e vídeos da própria empresa?', yes: 'Sim', no: 'Não' },
];

/** The plan three answers point at: the highest "yes" decides, as each plan has everything of the one before. */
export function recommendation(answers: Answers): PlanName | null {
  if (answers.some(answer => answer === null)) return null;
  return answers[2] ? planWith.games : answers[1] ? planWith.brand : answers[0] ? planWith.ownWeek : planNames[0];
}

export function Quiz({ answers, onAnswer }: { answers: Answers; onAnswer: (answers: Answers) => void }) {
  const plan = recommendation(answers);
  const answer = (index: number, value: boolean) => {
    const next = [...answers] as Answers;
    next[index] = value;
    onAnswer(next);
  };
  return (
    <section aria-labelledby="quiz-titulo" className="bg-canvas px-3 pb-16 sm:px-8 lg:pb-20">
      <Reveal className="mx-auto w-full max-w-[1176px]">
        {/*
          In one column the answer comes after the questions, where the last one was answered. On a wide screen it sits
          under the title, in the room kept for it, so nothing moves when it shows.
        */}
        <div className="grid gap-10 rounded-[36px] bg-forest-900 p-8 text-white sm:p-12 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)] lg:grid-rows-[auto_1fr] lg:gap-y-6">
          <div className="flex flex-col gap-4">
            <p className="text-sm font-extrabold uppercase tracking-[0.08em] text-mint-300">Na dúvida?</p>
            <h2 id="quiz-titulo" className="font-display text-[clamp(2.25rem,4.4vw,3rem)] font-extrabold leading-[1.02] tracking-[-0.03em]">
              <Words accentClassName="text-signal" parts={[{ text: 'Qual plano ' }, { text: 'é o seu?', accent: true }]} />
            </h2>
            <p className="text-[17px] leading-relaxed text-moss-125">Três perguntas, dez segundos.</p>
          </div>
          <div className="flex flex-col gap-6 lg:col-start-2 lg:row-span-2 lg:row-start-1">
            {questions.map((question, index) => (
              <div key={question.text} className="flex flex-col gap-2.5">
                <p id={`pergunta-${index}`} className="text-[17px] font-bold">{question.text}</p>
                <div role="radiogroup" aria-labelledby={`pergunta-${index}`} className="flex flex-wrap gap-2.5">
                  {[{ label: question.yes, value: true }, { label: question.no, value: false }].map(option => (
                    <label key={option.label}
                      className="relative inline-flex h-12 cursor-pointer items-center rounded-2xl border-[1.5px] border-white/35 px-5 text-[15px] font-bold text-white transition-[background-color,border-color,color,scale] duration-200 hover:border-white/70 active:scale-[0.97] has-checked:border-signal has-checked:bg-signal has-checked:text-forest-900 has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-signal">
                      <input type="radio" name={`resposta-${index}`} checked={answers[index] === option.value} onChange={() => answer(index, option.value)} className="sr-only" />
                      {option.label}
                    </label>
                  ))}
                </div>
              </div>
            ))}
          </div>
          <div aria-live="polite" className="lg:col-start-1 lg:row-start-2 lg:min-h-[150px]">
            {plan ? (
              <div key={plan} className="flex flex-col items-start gap-3.5">
                <span className="text-[15px] text-moss-125">Indicado para vocês:</span>
                <span className={cn('rounded-full px-4.5 py-2.5 text-lg font-extrabold motion-safe:animate-pop', metal[plan])}>Plano {plan}</span>
                <button type="button" onClick={() => scrollToPart('planos')} className={button('signal')}>
                  Ver o plano <ArrowUp aria-hidden="true" className="size-[18px]" />
                </button>
              </div>
            ) : (
              <p className="text-[15px] text-moss-165">Responda as três para ver o plano indicado.</p>
            )}
          </div>
        </div>
      </Reveal>
    </section>
  );
}
