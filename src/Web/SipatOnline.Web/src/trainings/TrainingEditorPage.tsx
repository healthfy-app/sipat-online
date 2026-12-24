import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  companyEditorLinks, getSipatCatalog, getTrainingEditor, launchSipat, listGameModules, setEditorScope,
  type GameModule, type PlatformLibraryVideo, type TrainingEditorData,
} from '@/api';
import CourseEditor from '@/courseEditor/CourseEditor';
import LoadingState from '@/LoadingState';
import { usePlan } from '@/plans/PlanContext';
import { cameUndelivered, deliverOnLeaving } from './deliverOnLeaving';
import { getErrorMessage } from '@/lib/errorMessage';
import { PageContent } from '@/components/ui/page';

/**
 * The video editor for a company's own training, opened by its administrator from the pencil on the training.
 * It is the editor the operation has in Conteúdo. What the company's plan does not allow is there to be tried, with a
 * lock: what would be kept offers the upgrade.
 */
export default function TrainingEditorPage({ basePath }: { basePath: string }) {
  const navigate = useNavigate();
  const location = useLocation();
  const { ask } = usePlan();
  const { sipatId = '' } = useParams();
  const [data, setData] = useState<TrainingEditorData | null>(null);
  const [library, setLibrary] = useState<PlatformLibraryVideo[]>([]);
  const [modules, setModules] = useState<GameModule[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  // saved, and not with the participants yet
  const changed = useRef(cameUndelivered(location.state));
  const published = useRef(false);
  published.current = data?.sipatStatus === 'Published';

  const load = useCallback(async (propagate = false) => {
    // the editor's own calls go to the company's routes while this page is open
    setEditorScope('company');
    setError('');
    try {
      const [training, catalog, games] = await Promise.all([getTrainingEditor(sipatId), getSipatCatalog(), listGameModules()]);
      setData(training);
      setLibrary(companyEditorLinks(catalog.videos));
      setModules(games);
    } catch (failure) {
      setError(getErrorMessage(failure));
      if (propagate) throw failure;
    } finally { setLoading(false); }
  }, [sipatId]);

  useEffect(() => {
    void load();
    return () => setEditorScope('platform');
  }, [load]);

  // left by another way (the browser's own back): what was saved goes to the participants all the same
  useEffect(() => () => { if (published.current && changed.current) launchSipat(sipatId).catch(() => undefined); }, [sipatId]);

  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(''), 5000);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const locks = useMemo(() => data && {
    details: !data.access.editDetails,
    grid: !data.access.editGrid,
    activities: !data.access.editActivities,
    plan: data.access.plan,
    onLockedGames: () => ask('games'),
    onLocked: ask,
  }, [data, ask]);

  // what changed in a published training goes to its participants when the editor closes
  const back = async (saved: boolean) => {
    if (data?.sipatStatus === 'Published' && (saved || changed.current) && !(await deliverOnLeaving(() => launchSipat(sipatId)))) return;
    changed.current = false;
    navigate(`${basePath}/${sipatId}`);
  };
  const unavailable = (data?.unavailableVideoIds ?? []).map(id => data?.course.videos.find(video => video.id === id)?.title ?? 'vídeo');

  if (loading) return <LoadingState>Carregando o treinamento...</LoadingState>;
  if (!data || !locks) {
    return <PageContent><div className="empty-state">
      <p>{error || 'Treinamento não encontrado.'}</p>
      <button className="button" onClick={() => navigate(basePath)} type="button">Voltar aos treinamentos</button>
    </div></PageContent>;
  }

  // it also reaches others: a coordinator sees it on its board, and changes nothing of it
  if (data.access.own === false) {
    return <PageContent><div className="empty-state">
      <p>Este treinamento é da empresa e também chega a outras unidades: quem o altera é o administrador.</p>
      <button className="button" onClick={() => navigate(`${basePath}/${sipatId}`)} type="button">Ver a grade do treinamento</button>
    </div></PageContent>;
  }

  return <PageContent className="course-workspace">
    {notice && <p className="success-message" role="status">{notice}</p>}
    {/* a video of the training the company can no longer use (made private to another company, or out of its plan) does not play: say so instead of a player that fails */}
    {unavailable.length > 0 && <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm font-medium text-warning" role="status">
      {unavailable.length === 1 ? `O vídeo "${unavailable[0]}" não está mais disponível` : `${unavailable.length} vídeos deste treinamento não estão mais disponíveis`} para a sua empresa e não vai tocar. Tire-o do treinamento ou fale com a operação.
    </p>}
    <CourseEditor
      course={data.course}
      error={error}
      key={data.course.id}
      library={library}
      locks={locks}
      modules={modules}
      onBack={back}
      onChanged={async (message, delivers = true) => { if (delivers) changed.current = true; await load(true); setNotice(message); }}
      onDuplicate={() => undefined}
      onError={setError}
      week={{ sipatTitle: data.sipatTitle, companyName: `Plano ${data.access.plan}` }}
    />
  </PageContent>;
}
