import type { Dispatch, SetStateAction } from 'react';
import AddLinkDialog from './AddLinkDialog';
import AssociateVideosDialog from './AssociateVideosDialog';
import type { useLibraryVideos } from './useLibraryVideos';

type Props = {
  company: boolean;
  library: ReturnType<typeof useLibraryVideos>;
  addingLink: boolean;
  setAddingLink: Dispatch<SetStateAction<boolean>>;
  /** The videos whose assuntos and companies are being set. */
  associating: string[] | null;
  setAssociating: Dispatch<SetStateAction<string[] | null>>;
  onAssociated: () => void;
  onNotice: (notice: string) => void;
};

/** The windows of the library: a link to add, and the assuntos and companies of the videos picked. */
export default function LibraryDialogs({ company, library, addingLink, setAddingLink, associating, setAssociating, onAssociated, onNotice }: Props) {
  const { subjects, setSubjects, videoSubjects, setVideoSubjectMap, companies, videoCompanies, load } = library;
  return <>
    {addingLink && <AddLinkDialog company={company} onClose={() => setAddingLink(false)} onAdded={async title => {
      setAddingLink(false);
      await load();
      onNotice(`O vídeo "${title}" está na biblioteca.`);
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
        onAssociated();
        await load();
        onNotice(message);
      }} />}
  </>;
}
