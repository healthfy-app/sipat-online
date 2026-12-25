import type { GameModule } from '@/api';
import GameCard from './GameCard';
import type { CatalogVideo, Subject } from '@/sipatBuilder/model';
import TrayCard from './TrayCard';
import type { TrayShown } from './trayModes';
import VideoCard from './VideoCard';

/**
 * The shelves of videos, games and subjects scroll sideways, and a box that scrolls cuts what goes past its edges: they
 * keep room around the cards for a card that lifts under the pointer, its border and its shadow, and take that room back
 * with negative margins, so the cards stay where they were.
 */
const shelf = 'm-0 -mx-1.5 -mt-1.5 flex list-none gap-2 overflow-x-auto px-1.5 pt-1.5 pb-2 [scrollbar-width:thin]';

/** The cards of what is shown, or why there are none. */
export default function TrayShelf({ current, videos, games, subjects, libraryEmpty, noSubjects, usedIn, gamesUsedIn, onPlay, onOpenGame }: {
  current: Exclude<TrayShown, 'draws'>;
  /** What the search and the filter left. */
  videos: CatalogVideo[]; games: GameModule[]; subjects: Subject[];
  /** There is nothing at all to search in. */
  libraryEmpty: boolean; noSubjects: boolean;
  usedIn?: Map<string, string>; gamesUsedIn?: Map<string, string>; onPlay: (video: CatalogVideo) => void; onOpenGame?: (game: GameModule) => void;
}) {
  return current === 'games'
    ? games.length === 0
      ? <p className="m-0 py-3 text-sm text-muted-foreground">Nenhum jogo encontrado.</p>
      : <ul className={shelf}>
        {games.map(game => <li className="shrink-0" key={game.id}><GameCard game={game} onOpen={onOpenGame} place={gamesUsedIn?.get(game.id)} /></li>)}
      </ul>
  : current === 'videos'
    ? videos.length === 0
      ? <p className="m-0 py-3 text-sm text-muted-foreground">{libraryEmpty ? 'A biblioteca ainda não tem vídeos prontos. Envie em Biblioteca de vídeos.'
        : 'Nenhum vídeo encontrado.'}</p>
        : <ul className={shelf}>
          {videos.map(video => <li className="shrink-0" key={video.id}><VideoCard onPlay={onPlay} place={usedIn?.get(video.id)} video={video} /></li>)}
        </ul>
    : subjects.length === 0
      ? <p className="m-0 py-3 text-sm text-muted-foreground">{noSubjects ? 'Ainda não há assuntos no acervo. Crie em Conteúdo.' : 'Nenhum assunto encontrado.'}</p>
      : <ul className={shelf}>{subjects.map(subject => <li className="shrink-0" key={subject.id}><TrayCard subject={subject} /></li>)}</ul>;
}
