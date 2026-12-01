import { Lock, Play } from 'lucide-react';
import { cn } from '@/lib/utils';

const samples = [
  { name: 'Fala do diretor: segurança é o nosso valor', time: '2:40', look: 'bg-linear-to-br from-[#226050] to-forest' },
  { name: 'Os riscos da nossa linha de produção', time: '4:15', look: 'bg-linear-to-br from-[#b07d00] to-[#5c4100]' },
  { name: 'Como usar o extintor da nossa planta', time: '3:05', look: 'bg-linear-to-br from-[#a8412c] to-[#4d160c]' },
];

/** The company's own videos as they would be on the page: each opens the upgrade. */
export default function SampleVideos({ onOpen }: { onOpen: () => void }) {
  return <section aria-label="Exemplo de como fica" className="grid gap-3">
    <h2 className="m-0 text-sm font-semibold text-muted-foreground">Exemplo de como fica</h2>
    <ul className="m-0 grid list-none gap-x-6 gap-y-8 p-0 sm:grid-cols-2 lg:grid-cols-3">
      {samples.map(video => <li key={video.name}>
        <button className="group m-0 grid w-full cursor-pointer gap-2.5 border-0 bg-transparent p-0 text-left text-foreground focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-ring" onClick={onOpen} type="button">
          <span className={cn('relative grid aspect-video w-full place-items-center overflow-hidden rounded-2xl', video.look)}>
            <span className="grid size-12 place-items-center rounded-full bg-white/90 text-forest transition-transform duration-200 motion-safe:group-hover:scale-110"><Play aria-hidden="true" className="size-5 translate-x-px fill-current" /></span>
            <span className="absolute right-2.5 bottom-2.5 rounded-md bg-black/65 px-1.5 py-0.5 text-xs font-semibold tabular-nums text-white">{video.time}</span>
            <span className="absolute top-2.5 left-2.5 inline-flex items-center gap-1 rounded-full bg-black/55 px-2 py-1 text-[0.6875rem] leading-none font-semibold text-white"><Lock aria-hidden="true" className="size-3" />Exemplo</span>
          </span>
          <strong className="text-[0.9375rem] leading-snug font-semibold">{video.name}</strong>
        </button>
      </li>)}
    </ul>
  </section>;
}
