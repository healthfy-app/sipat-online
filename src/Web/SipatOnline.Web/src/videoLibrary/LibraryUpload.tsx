import { Link2 } from 'lucide-react';
import { Button } from '@/components/ui/button';
import DropZone from './DropZone';

type Props = {
  company: boolean;
  canSend: boolean;
  needsTerms: boolean;
  /** There is something on the list already: the place to drop files takes less of the screen. */
  compact: boolean;
  onFiles: (files: FileList | File[] | null) => void;
  onAgree: () => void;
  onAddLink: () => void;
};

/** How videos come into the library: files, once the terms are accepted, and links of YouTube and Vimeo. */
export default function LibraryUpload({ company, canSend, needsTerms, compact, onFiles, onAgree, onAddLink }: Props) {
  return <>
    {canSend && (needsTerms
      ? <section className="grid justify-items-start gap-3 rounded-3xl border border-border bg-card p-6">
        <p className="m-0 max-w-prose text-[0.9375rem] leading-relaxed">Os vídeos que você enviar são da sua empresa: ela tem o direito de usá-los e a autorização de imagem de quem aparece neles.</p>
        <Button data-write onClick={onAgree}>Concordo, quero enviar</Button>
      </section>
      : <div className="grid gap-2.5 sm:flex sm:items-center">
        <div className="grid min-w-0 flex-1"><DropZone compact={compact} onFiles={onFiles} /></div>
        <Button data-write onClick={onAddLink} variant="outline"><Link2 /> YouTube ou Vimeo</Button>
      </div>)}
    {/* a link takes no room and needs no plan: a company that does not send files still adds YouTube and Vimeo */}
    {company && (!canSend || needsTerms) && <Button className="justify-self-start" data-write onClick={onAddLink} variant="outline"><Link2 /> YouTube ou Vimeo</Button>}
  </>;
}
