import { MotionConfig, motion } from 'motion/react';
import { Check, ChevronLeft, ChevronRight, MousePointer2, RefreshCw, Trophy, UserRound } from 'lucide-react';
import { useContext, useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { getMyProfile, saveAvatar } from '@/api';
import { BuddyBrandContext, sipatBrand, stagePlatform } from '@/branding';
import { prefersReducedMotion } from '@/games/gameKit';
import BuddyFigure from '@/learning/buddy/BuddyFigure';
import {
  bodies, changeLook, defaultLook, findLook, hairs, outfits, stepLook, tones, type BuddyLook,
} from '@/learning/buddy/catalog';
import { drawPicture } from '@/learning/buddy/picture';
import { useBuddyPicture } from '@/learning/buddy/useBuddyPicture';
import { cn } from '@/lib/utils';
import { rise } from '@/ranking/RankingPage';
import { ActionButton, Eyebrow, Segmented, Stage } from '@/ranking/Stage';

const say = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível salvar. Tente de novo.');
const caption = 'm-0 font-display text-[0.8125rem] font-bold tracking-[0.06em] text-white/60 uppercase';
const arrow = 'absolute top-1/2 z-10 m-0 grid size-11 -translate-y-1/2 cursor-pointer place-items-center rounded-full border-0 bg-white/10 p-0 text-white ring-1 ring-white/12 backdrop-blur-sm transition-colors ring-inset hover:bg-white/20 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)';

const choice = 'm-0 grid cursor-pointer place-items-center rounded-full border-0 p-0 ring-2 ring-offset-2 ring-offset-(--rank-mid) transition-[box-shadow,transform] focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-(--rank-tint)';

/**
 * One of the characters to choose from, as the face it has with the rest of what is chosen (uniform, skin, hair): the
 * top of its standing picture. Where the picture is not painted, its number in the row.
 */
function Face({ slug, place, chosen, pictured, onPick }: { slug: string; place: number; chosen: boolean; pictured: boolean; onPick: () => void }) {
  const picture = useBuddyPicture(pictured ? slug : null, 'corpo');
  return <button
    aria-checked={chosen}
    aria-label={`Personagem ${place}`}
    className={cn(choice, 'relative size-16 overflow-hidden bg-white/10 max-sm:size-14', chosen ? 'scale-108 ring-white' : 'ring-white/15 hover:ring-white/40')}
    onClick={onPick}
    role="radio"
    type="button"
  >
    {picture
      // the head is the top half of the picture, a little narrower than it
      ? <img alt="" className="absolute top-[-4%] left-[-25%] w-[150%] max-w-none" decoding="async" draggable={false} src={picture} />
      : <span aria-hidden="true" className="font-display text-lg font-bold text-white/70">{place}</span>}
  </button>;
}

/** The characters, side by side: a person picks theirs by looking, and nothing is written about who it is. */
function Faces({ look, pictured, onPick }: { look: BuddyLook; pictured: boolean; onPick: (next: BuddyLook) => void }) {
  return <div aria-label="Personagem" className="grid gap-2.5" role="radiogroup">
    <p className={caption}>Personagem</p>
    <div className="flex flex-wrap gap-3">
      {bodies.map((body, at) => {
        const next = changeLook(look, { body: body.id });
        return <Face chosen={body.id === look.body} key={body.id} onPick={() => onPick(next)} pictured={pictured} place={at + 1} slug={next.slug} />;
      })}
    </div>
  </div>;
}

/** A row of colours to choose one from: the tones of the skin, the colours of the hair. A colour of hair has a name. */
function Swatches<Id extends string>({ label, chosen, options, onPick, named = false }: {
  label: string; chosen: Id; options: readonly { id: Id; label: string; color: string }[]; onPick: (id: Id) => void; named?: boolean;
}) {
  return <div aria-label={label} className="grid gap-2.5" role="radiogroup">
    <p className={caption}>{label}{named && <span className="tracking-normal text-white normal-case"> · {options.find(option => option.id === chosen)?.label}</span>}</p>
    <div className="flex flex-wrap gap-2.5">
      {options.map(option => <button
        aria-checked={option.id === chosen}
        aria-label={option.label}
        className={cn(choice, 'size-11', option.id === chosen ? 'scale-110 ring-white' : 'ring-white/15 hover:ring-white/40')}
        key={option.id}
        onClick={() => onPick(option.id)}
        role="radio"
        style={{ backgroundColor: option.color }}
        title={option.label}
        type="button"
      >{option.id === chosen && <Check aria-hidden="true" className="size-4 text-white drop-shadow-[0_1px_2px_rgb(0_0_0/60%)]" strokeWidth={3} />}</button>)}
    </div>
  </div>;
}

/**
 * Where a person chooses the character that stands for them in the games ranking: on the same stage as the ranking,
 * in the company's colours. The choice is kept on their account, so it is the same on any phone or computer. Each look
 * shows at once as its picture; where the company has the 3D on, the one the person stops on comes alive.
 */
export default function AvatarEditorPage({ tenantName, tenantLogo, brandColor, live3d = false }: {
  tenantName: string; tenantLogo?: string | null; brandColor?: string | null;
  /** The company has the 3D character on. */
  live3d?: boolean;
}) {
  const from = (useLocation().state as { from?: string } | null)?.from;
  const back = from === '/perfil' ? { to: '/perfil', label: 'Meu perfil' } : { to: '/learning/ranking', label: 'Ranking dos jogos' };
  const reduced = prefersReducedMotion();
  const [saved, setSaved] = useState<string | null | undefined>(undefined);
  const [look, setLook] = useState<BuddyLook>(() => findLook(defaultLook));
  const [failure, setFailure] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [busy, setBusy] = useState(false);
  const [note, setNote] = useState<{ text: string; failed: boolean } | null>(null);
  const [alive, setAlive] = useState(false);

  useEffect(() => {
    let current = true;
    setFailure('');
    getMyProfile().then(profile => {
      if (!current) return;
      setSaved(profile.avatar ?? null);
      setLook(findLook(profile.avatar));
    }, (error: unknown) => { if (current) setFailure(say(error)); });
    return () => { current = false; };
  }, [attempt]);

  // the pictures of the looks one arrow away are painted ahead, so that a step shows at once
  const { primary, accent, logo } = useContext(BuddyBrandContext) ?? sipatBrand;
  // who is saving data sees the characters to choose from as numbers: only the one chosen is fetched and painted
  const [sparing] = useState(() => Boolean((navigator as Navigator & { connection?: { saveData?: boolean } }).connection?.saveData));
  useEffect(() => {
    if (saved === undefined || sparing) return;
    for (const by of [-1, 1]) void drawPicture(stepLook(look.slug, by).slug, 'corpo', { primary, accent, logo });
  }, [look.slug, saved, sparing, primary, accent, logo]);

  const pick = (next: BuddyLook) => { setLook(next); setNote(null); };
  const changed = saved !== undefined && look.slug !== saved;
  const save = async () => {
    setBusy(true);
    setNote(null);
    try {
      const { avatar } = await saveAvatar(look.slug);
      setSaved(avatar);
      setNote({ text: 'Avatar salvo. É assim que você aparece no ranking.', failed: false });
    } catch (error) { setNote({ text: say(error), failed: true }); } finally { setBusy(false); }
  };
  const [platform] = useState(() => stagePlatform(brandColor));

  return <MotionConfig reducedMotion="user">
    <Stage back={back} brandColor={brandColor} tenantLogo={tenantLogo} tenantName={tenantName}>
      <div className="mt-4 grid grid-cols-[minmax(0,1fr)] gap-5 lg:mt-8 lg:grid-cols-[minmax(0,23rem)_minmax(0,1fr)] lg:gap-14">
        <motion.div animate="shown" className="grid grid-cols-[minmax(0,1fr)] content-start gap-6 max-lg:contents lg:sticky lg:top-8 lg:self-start" initial={reduced ? false : 'hidden'}
          transition={{ staggerChildren: 0.07 }}>
          <motion.div className="grid min-w-0 grid-cols-[minmax(0,1fr)] justify-items-start gap-2.5 max-lg:order-1" variants={rise}>
            <Eyebrow icon={UserRound}>{tenantName}</Eyebrow>
            <h1 className="m-0 font-display text-[clamp(2rem,7vw,2.875rem)] leading-[1.04] font-bold tracking-[-0.02em] text-balance text-white">Editar avatar</h1>
            <p className="m-0 max-w-prose text-[1.0625rem] leading-snug text-white/75 max-sm:text-base">
              Escolha quem representa você no ranking dos jogos.
            </p>
          </motion.div>

          {failure && <motion.div className="grid justify-items-start gap-3 rounded-3xl bg-white/8 p-5 ring-1 ring-white/14 ring-inset max-lg:order-1" role="alert" variants={rise}>
            <p className="m-0 text-[0.9375rem] text-white/85">Não foi possível abrir o seu avatar. {failure}</p>
            <ActionButton onClick={() => setAttempt(value => value + 1)}><RefreshCw aria-hidden="true" className="size-4" />Tentar de novo</ActionButton>
          </motion.div>}

          {saved !== undefined && <>
            <motion.div className="grid content-start justify-items-start gap-5 max-lg:order-3" variants={rise}>
              <Faces look={look} onPick={pick} pictured={!sparing} />
              <div className="grid justify-items-start gap-2">
                <p className={caption}>Roupa</p>
                <Segmented label="Roupa" onChange={outfit => pick(changeLook(look, { outfit }))} options={outfits.map(item => ({ value: item.id, label: item.label }))} value={look.outfit} />
              </div>
              <Swatches chosen={look.tone} label="Tom de pele" onPick={tone => pick(changeLook(look, { tone }))} options={tones} />
              <Swatches chosen={look.hair} label="Cor do cabelo" named onPick={hair => pick(changeLook(look, { hair }))} options={hairs} />
            </motion.div>

            <motion.div className="grid justify-items-start gap-3 max-lg:order-5" variants={rise}>
              <ActionButton disabled={busy || !changed} onClick={() => void save()}>
                <Check aria-hidden="true" className="size-4" />{busy ? 'Salvando…' : changed || !saved ? 'Salvar avatar' : 'Avatar salvo'}
              </ActionButton>
              {note && <p className={cn('m-0 text-[0.9375rem] font-bold', note.failed ? 'text-[#ffb4a8]' : 'text-(--rank-tint)')} role={note.failed ? 'alert' : 'status'}>{note.text}</p>}
              {note && !note.failed && <Link className="inline-flex min-h-11 items-center gap-2 rounded-full px-1 font-display text-[0.9375rem] font-bold text-white no-underline underline-offset-4 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-(--rank-tint)"
                to="/learning/ranking"><Trophy aria-hidden="true" className="size-4 text-signal" />Ver no ranking</Link>}
            </motion.div>
          </>}
        </motion.div>

        {/* the character, big, standing on its step: where it is alive, tap it and it moves */}
        <section aria-label="Seu avatar" className="min-w-0 max-lg:order-2">
          <div className="relative overflow-hidden rounded-[2rem] bg-white/6 ring-1 ring-white/12 ring-inset">
            <div aria-hidden="true" className="pointer-events-none absolute inset-0 bg-[radial-gradient(60%_55%_at_50%_42%,var(--rank-glow)_0%,transparent_100%)] opacity-80" />
            <div className="relative h-[19rem] sm:h-[28rem] lg:h-[34rem]">
              {saved !== undefined && <BuddyFigure className="absolute inset-0" live={live3d} look={look.slug} onAlive={setAlive} platform={platform} storageKey="avatar-editor" />}
              <button aria-label="Personagem anterior" className={cn(arrow, 'left-3 sm:left-5')} onClick={() => pick(stepLook(look.slug, -1))} type="button">
                <ChevronLeft aria-hidden="true" className="size-6" />
              </button>
              <button aria-label="Próximo personagem" className={cn(arrow, 'right-3 sm:right-5')} onClick={() => pick(stepLook(look.slug, 1))} type="button">
                <ChevronRight aria-hidden="true" className="size-6" />
              </button>
            </div>
            <p className="relative m-0 flex flex-wrap items-center justify-center gap-x-2 gap-y-0.5 border-t border-white/10 px-5 py-3.5 font-display text-[0.9375rem] leading-snug font-bold text-white/80">
              {alive && !reduced
                ? <><MousePointer2 aria-hidden="true" className="size-4.5 shrink-0 text-(--rank-tint)" />Toque nele para ele se mexer</>
                : <span className="font-medium text-white/65">Use as setas para ver outros personagens</span>}
            </p>
          </div>
        </section>
      </div>
    </Stage>
  </MotionConfig>;
}
