import { useEffect, useState } from 'react';
import { VolumeX } from 'lucide-react';
import PlayerNotice from './PlayerNotice';
import { texts } from './texts';

/** How long it stays (ms): the video goes on under it. */
const shownFor = 6000;

/** Says that the dubbed sound did not come and the original is back, then goes away by itself. */
export default function DubLostNotice() {
  const [shown, setShown] = useState(true);
  useEffect(() => {
    const timer = setTimeout(() => setShown(false), shownFor);
    return () => clearTimeout(timer);
  }, []);
  return shown && <PlayerNotice icon={<VolumeX />} text={texts.audioLostBack} title={texts.audioLost} />;
}
