import { getMyProfile } from '@/api';
import { keptAnswer } from '@/lib/keptAnswer';

/** The person's own profile, asked once for the pages that show their picture. */
export const myPhoto = keptAnswer(() => getMyProfile());
/** The picture changes on "Meu perfil": passing there makes the next page ask again. */
export const forgetMyPhoto = myPhoto.forget;
