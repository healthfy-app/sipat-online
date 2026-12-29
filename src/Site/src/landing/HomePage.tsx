import { useEffect, useState } from 'react';
import { SiteFooter } from '../components/SiteFooter';
import { SiteHeader } from '../components/SiteHeader';
import { About } from './About';
import { Ai } from './Ai';
import { Audiences } from './Audiences';
import { Builder } from './Builder';
import { Characters } from './Characters';
import { Clients } from './Clients';
import { Closing } from './Closing';
import { Contact } from './Contact';
import { Draws } from './Draws';
import { Partners } from './Partners';
import { PartnerDialog } from '../partner/PartnerDialog';
import { Content } from './Content';
import { Faq } from './Faq';
import { ForEveryone } from './ForEveryone';
import { Games } from './Games';
import { useAwayParts } from '../lib/motion';
import { Hero } from './Hero';
import { HowItWorks } from './HowItWorks';
import { Listening } from './Listening';
import { Numbers } from './Numbers';
import { Plans } from './Plans';
import { Quiz, recommendation, type Answers } from './Quiz';
import { Reel } from './Reel';
import { Showcase } from './Showcase';
import { Speakers } from './Speakers';
import { Subjects } from './Subjects';

/** The landing page. The number of people is one, shared by the top of the page and the plans. */
export default function HomePage() {
  const [people, setPeople] = useState('120');
  const [answers, setAnswers] = useState<Answers>([null, null, null]);
  // one request to be a partner, opened from its part of the page or from a quote
  const [partner, setPartner] = useState(false);
  const parts = useAwayParts<HTMLElement>();
  useEffect(() => { document.title = 'SIPAT Online · A SIPAT da sua empresa, no ar hoje'; }, []);
  return (
    <>
      <a href="#conteudo" className="sr-only z-50 rounded-xl bg-signal px-4 py-3 font-bold text-forest-900 focus:not-sr-only focus:fixed focus:top-3 focus:left-3">Pular para o conteúdo</a>
      <SiteHeader />
      <main id="conteudo" ref={parts} className="[&>[data-away]_*]:[animation-play-state:paused]">
        <Hero people={people} onPeople={setPeople} />
        <Clients />
        <Numbers />
        <Subjects />
        <HowItWorks />
        <Builder />
        <Content />
        <Characters />
        <Games />
        <ForEveryone />
        <Draws />
        <Plans people={people} onPeople={setPeople} recommended={recommendation(answers)} onPartner={() => setPartner(true)} />
        <Quiz answers={answers} onAnswer={setAnswers} />
        <Ai />
        <Listening />
        <Audiences />
        <Showcase />
        <Reel />
        <Partners onApply={() => setPartner(true)} />
        <Contact />
        <Faq />
        {/* who we are and who speaks close the page, apart from what explains the product (asked on 12/12/2026) */}
        <About />
        <Speakers />
        <Closing />
      </main>
      <PartnerDialog open={partner} onClose={() => setPartner(false)} />
      <SiteFooter />
    </>
  );
}
