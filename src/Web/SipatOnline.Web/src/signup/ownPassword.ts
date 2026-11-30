import { passwordMinLength } from '@/lib/passwordRules';

/**
 * The password a person chooses for themselves, as the server judges it (SignupPassword): what the platform asks of any,
 * except that it is not the login itself, which is printed on the badge and colleagues know.
 */
export const isLongEnough = (password: string): boolean => password.length >= passwordMinLength;

export const isTheLogin = (password: string, login: string): boolean => login !== '' && password.trim().toUpperCase() === login.toUpperCase();
