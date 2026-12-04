/**
 * Liga e desliga o personagem 3D. Desligado por padrão: a plataforma mostra o cartão sem o boneco.
 * O super admin liga neste aparelho pela tela de empresas; a escolha fica salva só neste navegador.
 */
export const BUDDY_3D_DEFAULT = false;

const flagKey = 'sipat:buddy-3d';

export function buddy3dEnabled(): boolean {
  try {
    const saved = localStorage.getItem(flagKey);
    return saved === null ? BUDDY_3D_DEFAULT : saved === '1';
  } catch {
    return BUDDY_3D_DEFAULT;
  }
}

export function setBuddy3dEnabled(on: boolean) {
  try { localStorage.setItem(flagKey, on ? '1' : '0'); } catch { /* sem armazenamento: volta ao padrão */ }
}
