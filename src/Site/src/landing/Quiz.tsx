import { ArrowUp } from 'lucide-react';
import { Signature } from '../components/Signature';
import { button } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, scrollToPart, Words } from '../lib/motion';
import { metal, type PlanName } from '../plans';

export type Answers = [boolean | null, boolean | null, boolean | null];

const questions = [
  { text: 'Vocês vão montar a semana do zero?', yes: 'Sim, do nosso jeito', no: 'Não, quero pronta' },
  { text: 'A marca da empresa precisa aparecer no portal e no certificado?', yes: 'Sim', no: 'Não' },
  { text: 'Querem jogos, ranking e vídeos da própria empresa?', yes: 'Sim', no: 'Não' },
];

/** The plan three answers point at: the highest "yes" decides, as each plan has everything of the one before. */
export function recommendation(answers: Answers): PlanName | null {
  if (answers.some(answer => answer === null)) return null;
  return answers[2] ? 'Diamante' : answers[1] ? 'Ouro' : answers[0] ? 'Prata' : 'Bronze';
}

export function Quiz({ answers, onAnswer }: { answers: Answers; onAnswer: (answers: Answers) => void }) {
  const plan = recommendation(answers);
  const answer = (index: number, value: boolean) => {
    const next = [...answers] as Answers;
    next[index] = value;
    onAnswer(next);
  };
  return (
    <section aria-labelledby="quiz-titulo" className="bg-canvas px-3 pb-24 sm:px-8 lg:pb-32">
      <Reveal className="mx-auto w-full max-w-[1176px]">
        <div className="grid gap-10 rounded-2xl bg-forest-900 p-8 text-white sm:p-12 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)]">
          <div className="flex flex-col gap-4">
            <p className="flex items-center gap-3 text-sm font-semibold text-[#cfe0d7]"><Signature onDark />Na dúvida?</p>
            <h2 id="quiz-titulo" className="font-display text-[clamp(2rem,3.6vw,2.75rem)] font-bold leading-[1.06] tracking-[-0.03em]">
              <Words parts="Qual plano é o seu?" />
            </h2>
            <p className="text-[17px] leading-relaxed text-[#c9dbd2]">Três perguntas, dez segundos.</p>
            <div aria-live="polite" className="mt-2 min-h-[150px]">
              {plan ? (
                <div key={plan} className="flex flex-col items-start gap-3.5 motion-safe:animate-caption">
                  <span className="text-[15px] text-[#c9dbd2]">Indicado para vocês:</span>
                  <span className="flex items-center gap-2.5 text-xl font-bold"><span aria-hidden="true" className={cn('size-3.5 rounded-[4px]', metal[plan])} />Plano {plan}</span>
                  <button type="button" onClick={() => scrollToPart('planos')} className={button('signal')}>
                    Ver o plano <ArrowUp aria-hidden="true" className="size-[18px]" />
                  </button>
                </div>
              ) : (
                <p className="text-[15px] text-[#b9cfc4]">Responda as três para ver o plano indicado.</p>
              )}
            </div>
          </div>
          <div className="flex flex-col gap-6">
            {questions.map((question, index) => (
              <div key={question.text} className="flex flex-col gap-2.5">
                <p id={`pergunta-${index}`} className="text-[17px] font-bold">{question.text}</p>
                <div role="radiogroup" aria-labelledby={`pergunta-${index}`} className="flex flex-wrap gap-2.5">
                  {[{ label: question.yes, value: true }, { label: question.no, value: false }].map(option => (
                    <button key={option.label} type="button" role="radio" aria-checked={answers[index] === option.value} onClick={() => answer(index, option.value)}
                      className="h-11 rounded-lg border border-white/25 px-4 text-[15px] font-semibold text-white transition-[background-color,border-color,color,scale] duration-150 hover:border-white/60 active:scale-[0.97] aria-checked:border-signal aria-checked:bg-signal aria-checked:text-forest-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal">
                      {option.label}
                    </button>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </div>
      </Reveal>
    </section>
  );
}
