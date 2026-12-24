import { existsSync } from 'node:fs';

/** These files of the app, each with what only it brings. One that is not there any more stops the build. */
function ours(...names: string[]): (id: string) => boolean {
  const gone = names.filter(name => !existsSync(new URL(`./src/${name}`, import.meta.url)));
  if (gone.length > 0) throw new Error(`codeGroups.ts names what is not in the app any more: ${gone.join(', ')}`);
  return id => {
    const path = id.replaceAll('\\', '/');
    return names.some(name => path.endsWith(`/SipatOnline.Web/src/${name}`));
  };
}

const icons = /lucide-react[\\/]dist[\\/]esm[\\/]icons/;

/**
 * What comes in one file. Left alone, the bundler writes a file for each set of pages that share something: the
 * participant's home came in thirty, most of them under 1 KB, and a phone asks and unpacks them one by one. Here the
 * start is one file, the participant's home another, and what almost every page uses a third; every other page keeps
 * its own. Measured by hand: joining more than this makes who opens a day download pages they do not open.
 */
export const codeGroups = [
  { name: 'start', tags: ['$initial' as const], priority: 20 },
  {
    name: 'basics', priority: 18,
    test: ours('app/usePortalShell.ts', 'profile/Avatar.tsx', 'lib/format.ts', 'access/dates.ts', 'ui/motion.ts', 'components/ui/sparkle.tsx', 'lib/keptAnswer.ts',
      'shell/portalFrame.ts', 'trainings/defaultTraining.ts', 'trainings/trainingFormat.ts', 'trainings/dayOpening.ts', 'learning/Stage.tsx'),
  },
  { name: 'basics', priority: 18, test: icons, minShareCount: 8 },
  { name: 'home', priority: 17, test: ours('app/LearnerPortal.tsx', 'learning/LearningPage.tsx') },
  { name: 'icons', priority: 1, test: icons },
];
