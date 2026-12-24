import { Link2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { acceptCompanyVideoTerms, removeVideoThumbnail, renameVideo, setVideoThumbnail, type DubVoice } from '@/api';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { Pagination, usePageSize } from '@/components/ui/pagination';
import LoadingState from '@/LoadingState';
import { usePlan } from '@/plans/PlanContext';
import TasteBanner from '@/plans/TasteBanner';
import { cascade } from '@/ui/motion';
import { plain } from '@/lib/search';
import { cn } from '@/lib/utils';
import { checkVideoFile, enqueueUploads, isActive, titleFromFileName, useUploadQueue } from '@/videoUploads/uploadQueue';
import AddLinkDialog from './AddLinkDialog';
import AssociateVideosDialog from './AssociateVideosDialog';
import CaptionsPanel from './CaptionsPanel';
import DropZone from './DropZone';
import type { LibraryItem } from './libraryItem';
import LibrarySearch from './LibrarySearch';
import RoomMeter from './RoomMeter';
import SampleVideos from './SampleVideos';
import SelectionBar from './SelectionBar';
import SendingCard from './SendingCard';
import { useCaptionActions } from './useCaptionActions';
import { useLibraryVideos } from './useLibraryVideos';
import { useVideoSelection } from './useVideoSelection';
import VideoCard from './VideoCard';
import { getErrorMessage } from '@/lib/errorMessage';
import { planOf, whereItIs } from '@/plans/offers';

/**
 * The videos, one page for both: the platform's library, for the operation, and a company's own videos (`company`),
 * for its administrator. One thing on top: the place to drop them (nothing to fill in before sending, the name comes
 * from the file). Below, the videos as cards: watch on click, the rest behind "⋯". A company's page shows the room it
 * has; the operation's adds what is only its to decide — the assuntos of a video and which companies see it.
 */
export default function VideoLibraryPage({ company = false }: { company?: boolean }) {
  const [params, setParams] = useSearchParams();
  const query = params.get('q') ?? '';
  // '' every video, 'none' those without an assunto, or one assunto
  const subjectFilter = params.get('assunto') ?? '';
  // the videos whose assuntos and companies are being set (one from its menu, or the selection)
  const [associating, setAssociating] = useState<string[] | null>(null);
  // the video playing, in its own card (one at a time)
  const [playing, setPlaying] = useState<string | null>(null);
  const [addingLink, setAddingLink] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [page, setPage] = useState(0);
  const [size, setSize] = usePageSize();
  const queue = useUploadQueue();
  const plan = usePlan();

  const { items, room, subjects, setSubjects, videoSubjects, setVideoSubjectMap, companies, videoCompanies, load } = useLibraryVideos(company, setError);

  // success notices leave on their own
  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(''), 6000);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const setParam = (key: string, value: string) => { setPage(0); setParams(current => {
    const next = new URLSearchParams(current);
    if (value) next.set(key, value); else next.delete(key);
    return next;
  }, { replace: true }); };

  // what this browser is sending already shows in its own progress card above
  const sendingHere = useMemo(() => new Set(queue.items.map(item => item.videoId).filter(Boolean)), [queue.items]);
  const all = useMemo(() => (items ?? []).filter(item => item.video.status !== 'Uploading' || !sendingHere.has(item.video.id)), [items, sendingHere]);
  const shown = useMemo(() => {
    const term = plain(query.trim());
    return all.filter(item => {
      if (term && !plain(item.video.title).includes(term)) return false;
      if (!subjectFilter) return true;
      const ids = videoSubjects.get(item.video.id) ?? [];
      return subjectFilter === 'none' ? ids.length === 0 : ids.includes(subjectFilter);
    });
  }, [all, query, subjectFilter, videoSubjects]);

  // a removal may leave the page asked for past the end
  const currentPage = Math.min(page, Math.max(0, Math.ceil(shown.length / size) - 1));
  const onPage = useMemo(() => shown.slice(currentPage * size, (currentPage + 1) * size), [shown, currentPage, size]);
  const onPageIds = useMemo(() => onPage.map(item => item.video.id), [onPage]);
  // a video whose card left the screen stops: coming back to its page does not start it again
  if (playing && items && !onPageIds.includes(playing)) setPlaying(null);

  const names = useMemo(() => ({
    subjects: new Map(subjects.map(item => [item.id, item.title])),
    companies: new Map(companies.map(item => [item.id, item.title])),
  }), [subjects, companies]);

  // the operation always sends; a company, when its plan has its own videos
  // on a plan without them the page is there to be tried: the files chosen open the upgrade
  const tasting = company && plan.locked('videos');
  const canSend = !company || tasting || !!room?.canSend;
  const needsTerms = company && !tasting && !!room && !room.termsAccepted;
  const sending = queue.items.filter(item => isActive(item.status) || item.status === 'failed');
  const totalBytes = all.reduce((sum, item) => sum + (item.video.sizeBytes ?? 0), 0);
  const narrowed = query.trim() !== '' || subjectFilter !== '';

  function send(files: FileList | File[] | null) {
    if (!files || files.length === 0) return;
    if (tasting) { plan.ask('videos'); return; }
    setError('');
    const list = Array.from(files);
    const refused = list.map(file => ({ file, problem: checkVideoFile(file) })).find(item => item.problem);
    if (refused) setError(`${refused.file.name}: ${refused.problem}`);
    enqueueUploads(list.filter(file => !checkVideoFile(file)).map(file => ({ file, title: titleFromFileName(file.name) })));
  }

  async function agree() {
    setError('');
    try { await acceptCompanyVideoTerms(); await load(); } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function rename(item: LibraryItem, title: string) {
    const next = title.trim();
    if (!next || next === item.video.title) return;
    try { await renameVideo(item.video.id, next, company); await load(); } catch (failure) { setError(getErrorMessage(failure)); }
  }

  async function changeThumbnail(item: LibraryItem, image: File | null) {
    setError('');
    try {
      if (image) await setVideoThumbnail(item.video.id, image, company); else await removeVideoThumbnail(item.video.id, company);
      await load();
      setNotice(image ? `Miniatura de "${item.video.title}" trocada.` : `"${item.video.title}" voltou a mostrar um quadro do vídeo.`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  const { captionsAsked, caption, captionsOff, translateCaptions, dubVideo, putInFront, uploadCaptions, downloadCaptions } = useCaptionActions({ all, setError, setNotice, setBusy });
  const { selected, setSelected, toggle, remove, removeSelected } = useVideoSelection({ all, shownIds: onPageIds, listKeys: [query, subjectFilter, currentPage, size], company, load, setError, setNotice, setBusy });

  if ((!items && !error) || (company && !plan.settled)) return <LoadingState>Carregando os vídeos...</LoadingState>;

  return <Page>
    {tasting && <TasteBanner lock="videos" />}
    <PageHeader
      description={company
        ? 'Os vídeos da sua empresa, só para ela. Depois de enviados, entram na lista de vídeos dos seus treinamentos.'
        : 'Os vídeos da plataforma. Depois de enviados, entram nos treinamentos e na lista de vídeos das empresas.'}
      eyebrow={company ? 'Só da sua empresa' : 'Acervo da plataforma'} title={company ? 'Vídeos da empresa' : 'Biblioteca de vídeos'} />
    {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}

    {company && !tasting && room && !room.canSend && <EmptyState description={`Enviar vídeos da própria empresa faz parte do plano ${planOf('videos')}. Fale com a operação para mudar de plano.`} title={`Disponível ${whereItIs('videos')}`} />}
    {/* a company that came down from the plan still finds (and may delete) the videos it sent */}
    {tasting && all.length > 0 && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm text-warning" role="status">{`Os vídeos que a sua empresa já enviou continuam aqui, fora dos treinamentos novos. Para voltar a usá-los e enviar outros, faça upgrade para o ${planOf('videos')}.`}</p>}

    {canSend && (needsTerms
      ? <section className="grid justify-items-start gap-3 rounded-3xl border border-border bg-card p-6">
        <p className="m-0 max-w-prose text-[0.9375rem] leading-relaxed">Os vídeos que você enviar são da sua empresa: ela tem o direito de usá-los e a autorização de imagem de quem aparece neles.</p>
        <Button data-write onClick={() => void agree()}>Concordo, quero enviar</Button>
      </section>
      : <div className="grid gap-2.5 sm:flex sm:items-center">
        <div className="grid min-w-0 flex-1"><DropZone compact={sending.length > 0 || all.length > 0} onFiles={send} /></div>
        <Button data-write onClick={() => { setError(''); setAddingLink(true); }} variant="outline"><Link2 /> YouTube ou Vimeo</Button>
      </div>)}
    {/* a link takes no room and needs no plan: a company that does not send files still adds YouTube and Vimeo */}
    {company && (!canSend || needsTerms) && <Button className="justify-self-start" data-write onClick={() => { setError(''); setAddingLink(true); }} variant="outline"><Link2 /> YouTube ou Vimeo</Button>}

    {tasting && all.length === 0 && <SampleVideos onOpen={() => plan.ask('videos')} />}

    {!company && all.length > 0 && <CaptionsPanel refresh={captionsAsked} />}

    {all.length > 0 && <LibrarySearch company={company} narrowed={narrowed} onClear={() => { setPage(0); setParams(new URLSearchParams(), { replace: true }); }} onParam={setParam}
      query={query} shown={shown.length} subjectFilter={subjectFilter} subjects={subjects} total={all.length} totalBytes={totalBytes} />}

    {shown.length > 0 && <SelectionBar busy={busy} company={company} onAssociate={() => setAssociating([...selected])} onCaption={() => void caption([...selected])}
      onRemove={() => void removeSelected()} onSelect={setSelected} selected={selected} shownIds={onPageIds} />}

    {all.length > 0 && shown.length === 0 && <EmptyState description="Tente outro nome ou outro assunto." title="Nenhum vídeo encontrado." />}

    {(sending.length > 0 || shown.length > 0) && <ul aria-label="Vídeos" className={cn(
      // on a phone the one column is bounded too: left to its content, a card playing its video (1920 px wide by nature) stretched the whole page
      'm-0 grid list-none grid-cols-[minmax(0,1fr)] gap-x-6 gap-y-8 p-0 sm:grid-cols-[repeat(2,minmax(0,1fr))] lg:grid-cols-[repeat(3,minmax(0,1fr))]', cascade)}>
      {sending.map(item => <li className="min-w-0" key={item.id}><SendingCard item={item} /></li>)}
      {onPage.map(item => <li className="min-w-0" key={item.video.id}>
        <VideoCard checked={selected.has(item.video.id)} item={item} onCheck={checked => toggle(item.video.id, checked)}
          onAssociate={company ? undefined : () => setAssociating([item.video.id])} onCaption={company ? undefined : () => void caption([item.video.id])}
          onCaptionsOff={company ? undefined : (off: boolean) => captionsOff(item, off)} onDownloadCaptions={company ? undefined : (language?: string) => void downloadCaptions(item, language)}
          onTranslateCaptions={company ? undefined : (language?: 'es' | 'libras') => translateCaptions(item, language)} onUploadCaptions={company ? undefined : (file: File) => uploadCaptions(item, file)} onDub={company ? undefined : (voice: DubVoice) => dubVideo(item, voice)} onFront={company ? undefined : (language: string, dub: boolean) => putInFront(item, language, dub)} onPlay={() => setPlaying(item.video.id)} onRemove={() => void remove(item)}
          onRename={title => void rename(item, title)} onThumbnail={image => void changeThumbnail(item, image)} playing={playing === item.video.id}
          privateTo={(videoCompanies.get(item.video.id) ?? []).map(id => names.companies.get(id) ?? 'empresa removida')}
          subjects={(videoSubjects.get(item.video.id) ?? []).flatMap(id => names.subjects.get(id) ?? [])} />
      </li>)}
    </ul>}

    {shown.length > 0 && <Pagination label="Paginação dos vídeos" onPage={setPage} onSize={setSize} page={currentPage} size={size} total={shown.length} />}

    {company && room?.canSend && <RoomMeter quotaBytes={room.quotaBytes} usedBytes={room.usedBytes} />}

    {addingLink && <AddLinkDialog company={!!company} onClose={() => setAddingLink(false)} onAdded={async title => {
      setAddingLink(false);
      await load();
      setNotice(`O vídeo "${title}" está na biblioteca.`);
    }} />}

    {associating && <AssociateVideosDialog companies={companies} onClose={() => setAssociating(null)} subjects={subjects}
      onSubjectCreated={subject => setSubjects(current => current.some(item => item.id === subject.id)
        ? current : [...current, subject].sort((a, b) => a.title.localeCompare(b.title, 'pt-BR')))}
      onSubjectDeleted={subjectId => {
        setSubjects(current => current.filter(item => item.id !== subjectId));
        setVideoSubjectMap(current => new Map([...current].map(([videoId, ids]) => [videoId, ids.filter(id => id !== subjectId)])));
      }}
      videoCompanies={videoCompanies} videoIds={associating} videoSubjects={videoSubjects}
      onSaved={async message => {
        setAssociating(null);
        setSelected(new Set());
        await load();
        setNotice(message);
      }} />}
  </Page>;
}
