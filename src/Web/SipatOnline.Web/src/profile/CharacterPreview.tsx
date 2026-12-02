import { MousePointer2 } from 'lucide-react';
import LearnerBuddy from '@/learning/buddy/LearnerBuddy';

export default function CharacterPreview({ login }: { login: string }) {
  return <section
    aria-labelledby="profile-character-title"
    className="relative isolate overflow-hidden rounded-[1.75rem] bg-forest-deep px-5 py-6 text-white shadow-[0_28px_60px_-38px_rgb(11_36_31/85%)] sm:px-7 sm:py-7 lg:px-9"
  >
    <div
      aria-hidden="true"
      className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(85%_85%_at_76%_24%,#1f6754_0%,#12332c_52%,#0b241f_100%)]"
    />

    <div className="grid min-h-[21rem] items-center gap-6 md:grid-cols-[minmax(14rem,0.8fr)_minmax(20rem,1.2fr)] md:gap-2">
      <div className="grid content-center justify-items-start gap-4 md:py-8">
        <h2
          className="m-0 max-w-md text-[clamp(1.75rem,4.2vw,2.75rem)] leading-[1.06] font-extrabold tracking-[-0.03em] text-balance"
          id="profile-character-title"
        >
          Seu personagem
        </h2>
        <p className="m-0 max-w-md text-[clamp(1rem,1.6vw,1.125rem)] leading-relaxed font-medium text-white/75">
          Este é o companheiro que vai acompanhar a sua jornada de aprendizagem na SIPAT Online.
        </p>
        <p className="m-0 flex items-center gap-2 text-sm leading-snug font-bold text-mint">
          <MousePointer2 aria-hidden="true" className="size-4.5 shrink-0" />
          Toque nele para ver a animação.
        </p>
      </div>

      <div className="relative h-[20rem] min-w-0 sm:h-[24rem] md:-mr-4 md:h-[26rem]">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-[13%] rounded-full bg-mint/10 blur-2xl"
        />
        <LearnerBuddy
          className="absolute inset-0"
          done={0}
          stage
          storageKey={`profile:${login}`}
          total={0}
        />
      </div>
    </div>
  </section>;
}
