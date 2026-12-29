import { LoopOnce, LoopRepeat, type AnimationAction } from 'three';

/** What the character does: its gestures, the cheer and what it does while nothing happens. */

/** seconds an eye takes to shut and open again */
const blinking = 0.17;

export function createBuddyActor({ calm, sits }: { calm: boolean; sits: boolean }, confetti: { burst(): void }) {
  const actions: Record<string, AnimationAction> = {};
  let current: AnimationAction | null = null;
  // where it may, after a while with nothing to do it sits on the platform, and gets up when tapped or when there is something to cheer
  let sitting = false;
  let sitUntil = 0;
  let idleTurns = 0;
  let nextFidget = 0;
  let nextBlink = 1.5;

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
    cheer() {
      if (calm) return;
      sitting = false;
      play('Cheer', 1);
      confetti.burst();
    },
    /** a tap makes it jump, or get up when it is sitting */
    tap() {
      if (sitting) standUp();
      else if (idle()) play('Jump_Full_Short', 1);
    },
    /** Somebody is choosing what it wears: it stands where it is seen, and does nothing else for a while. */
    pose(now: number) {
      nextFidget = Math.max(nextFidget, now + 14000);
      if (sitting) standUp();
    },
    fidgetAt(time: number) { nextFidget = time; },
    /** small things a person does while waiting: a gesture, a look at something in the hand, sitting for a while */
    wait(now: number, settled: boolean) {
      if (settled && idle() && now > nextFidget) {
        idleTurns += 1;
        if (sits && idleTurns % 3 === 0) sit(now); else fidget();
        nextFidget = now + 8000 + Math.random() * 5000;
      }
      if (sitting && current === actions.Sit_Floor_Idle && now > sitUntil) { standUp(); nextFidget = now + 9000; }
    },
    /** how shut the eyes are now, from 0 to 1: they blink every few seconds */
    lids(elapsed: number) {
      nextBlink -= elapsed;
      if (nextBlink <= -blinking) nextBlink = 1.8 + Math.random() * 4.2;
      return nextBlink < 0 ? Math.sin((Math.PI * -nextBlink) / blinking) : 0;
    },
  };
}
