import { LoopOnce, LoopRepeat, type AnimationAction } from 'three';

/** What the character does: its gestures, the cheer and what it does while nothing happens. */

export type BuddyCelebration = 'day' | 'all';

export function createBuddyActor(calm: boolean, confetti: { burst(strength: number): void }) {
  const actions: Record<string, AnimationAction> = {};
  let current: AnimationAction | null = null;
  // after a while with nothing to do it sits on the platform, and gets up when tapped or when there is something to cheer
  let sitting = false;
  let sitUntil = 0;
  let idleTurns = 0;
  let nextFidget = 0;
  /** what is left of the turn around of the longer cheer */
  let turns = 0;

  const play = (name: string, repeats = 0) => {
    const action = actions[name];
    if (!action) return;
    action.reset();
    if (repeats) { action.setLoop(repeats === 1 ? LoopOnce : LoopRepeat, repeats); action.clampWhenFinished = true; }
    action.fadeIn(0.25).play();
    if (current && current !== action) current.fadeOut(0.25);
    current = action;
  };
  const idle = () => current === actions.Idle;
  const fidget = () => play(Math.random() < 0.5 ? 'Interact' : 'Use_Item', 1);
  const sit = (now: number) => { sitting = true; sitUntil = now + 12000; play('Sit_Floor_Down', 1); };
  const standUp = () => { sitting = false; play('Sit_Floor_StandUp', 1); };

  return {
    actions,
    play,
    /** sitting down ends seated; everything else ends standing */
    finished(action: AnimationAction) { play(sitting && action === actions.Sit_Floor_Down ? 'Sit_Floor_Idle' : 'Idle'); },
    greet() { if (!calm) play('Interact', 1); },
    celebrate(kind: BuddyCelebration) {
      if (calm) return;
      sitting = false;
      play('Cheer', kind === 'all' ? 3 : 1);
      confetti.burst(kind === 'all' ? 1.25 : 1);
      if (kind === 'all') turns = Math.PI * 2;
    },
    /** a tap makes it jump, or get up when it is sitting */
    tap() {
      if (sitting) standUp();
      else if (idle()) play('Jump_Full_Short', 1);
    },
    fidgetAt(time: number) { nextFidget = time; },
    /** small things a person does while waiting: a gesture, a look at something in the hand, sitting for a while */
    wait(now: number, settled: boolean) {
      if (settled && idle() && now > nextFidget) {
        idleTurns += 1;
        if (idleTurns % 3 === 0) sit(now); else fidget();
        nextFidget = now + 8000 + Math.random() * 5000;
      }
      if (sitting && current === actions.Sit_Floor_Idle && now > sitUntil) { standUp(); nextFidget = now + 9000; }
    },
    /** how much of the turn to do in this step; 0 once it is done */
    turn(elapsed: number) {
      if (turns <= 0.001) return 0;
      const turn = Math.min(turns, elapsed * 5);
      turns -= turn;
      return turn;
    },
  };
}
