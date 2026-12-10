import { cn } from '../lib/cn';

/**
 * The product as it is, not a drawing of it: the platform's real screens, photographed with a company and people made up
 * for the site (Boa Safra Alimentos). The RH's overview on the computer and a participant's home on the phone; on a phone
 * screen only the phone shows, at a size that can be read.
 */
export function ProductShot() {
  return (
    <figure className="mt-14 sm:mt-16 lg:mt-20">
      <div className="relative motion-safe:animate-enter sm:pb-[7%]" style={{ animationDelay: '120ms' }}>
        <div className="overflow-hidden rounded-xl bg-canvas shadow-[0_40px_80px_-40px_rgba(0,0,0,0.75)] ring-1 ring-white/10 max-sm:hidden sm:mr-[14%]">
          <img src="/produto/painel-rh.webp" width={1920} height={1200} fetchPriority="high" className="block h-auto w-full"
            alt="A Visão geral do RH na SIPAT Online: 46 pessoas participaram, 36 têm um dia pendente e 10 concluíram; ao lado, a presença de cada dia da SIPAT." />
        </div>
        <div className="mx-auto w-[78%] max-w-[300px] sm:absolute sm:right-0 sm:bottom-0 sm:w-[25%] sm:max-w-none">
          <div className="rounded-[clamp(1.5rem,3.2vw,2.75rem)] bg-[#020d0a] p-[3%] shadow-[0_40px_70px_-30px_rgba(0,0,0,0.8)] ring-1 ring-white/15">
            <img src="/produto/celular-colaborador.webp" width={780} height={1688} className="block h-auto w-full rounded-[clamp(1.125rem,2.6vw,2.25rem)]"
              alt="A tela do colaborador no celular: Meus treinamentos, o 3º lugar no ranking dos jogos, o vídeo para continuar e a SIPAT 2026 com 9 de 16 vídeos assistidos." />
          </div>
        </div>
      </div>
      <figcaption className="mt-10 grid gap-x-12 gap-y-6 border-t border-white/10 pt-8 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)] lg:mt-14 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_minmax(0,0.8fr)]">
        <Caption className="max-sm:hidden" title="No computador, o RH" text="Vê quem participou, quem está pendente e quem concluiu cada dia, por unidade." />
        <Caption title="No celular, o colaborador" text="Assiste aos vídeos do dia, joga com ranking e recebe o certificado ao concluir." />
        <p className="text-[13px] leading-relaxed text-[#8fae9f] sm:col-span-2 lg:col-span-1 lg:self-end lg:text-right">
          Telas reais da plataforma. A empresa e as pessoas são fictícias.
        </p>
      </figcaption>
    </figure>
  );
}

function Caption({ title, text, className }: { title: string; text: string; className?: string }) {
  return (
    <div className={cn('flex flex-col gap-1.5', className)}>
      <p className="text-[15px] font-bold text-white">{title}</p>
      <p className="max-w-[34ch] text-[15px] leading-relaxed text-[#b4cabf]">{text}</p>
    </div>
  );
}
