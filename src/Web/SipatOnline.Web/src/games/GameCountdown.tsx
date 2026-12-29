import { useEffect, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { play } from './sound';

/** 3, 2, 1, Vai! — skipped entirely when the user prefers less motion. */
export function GameCountdown({ onDone }: { onDone: () => void }) {
  const [step, setStep] = useState(3);
  useEffect(() => {
    if (step < 0) { onDone(); return; }
    play(step === 0 ? 'go' : 'tick');
    const timer = window.setTimeout(() => setStep(step - 1), step === 0 ? 450 : 620);
    return () => window.clearTimeout(timer);
  }, [step, onDone]);
  return <div aria-live="assertive" className="grid min-h-72 flex-1 place-items-center" role="status">
    <AnimatePresence mode="popLayout">
      {step >= 0 && <motion.span animate={{ opacity: 1, scale: 1 }}
        className="font-display text-8xl leading-none font-bold tracking-tight text-signal drop-shadow-[0_12px_32px_--alpha(var(--color-signal)/45%)]"
        exit={{ opacity: 0, scale: 1.6 }} initial={{ opacity: 0, scale: 0.4 }} key={step} transition={{ type: 'spring', stiffness: 420, damping: 22 }}>
        {step === 0 ? 'Vai!' : step}
      </motion.span>}
    </AnimatePresence>
  </div>;
}
