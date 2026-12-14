import { changeCompanyAvatar3d, changeCompanyDemo, changeCompanySignup, type PlatformCompanyOverview } from '@/api';

/** What the operator turns on or off for a company with one click, in the menu of its line. */
export interface CompanySwitch {
  /** Turns it to the other side, and answers with what to tell the operator. */
  turn: (company: PlatformCompanyOverview) => Promise<string>;
  failure: string;
}

/** The 3D character of the company's people. Nothing is lost either way. */
export const avatarSwitch: CompanySwitch = {
  failure: 'Não foi possível alterar o personagem 3D.',
  turn: async company => {
    const enabled = !company.avatar3d;
    await changeCompanyAvatar3d(company.id, enabled);
    return enabled
      ? `${company.name}: personagem 3D ligado. Cada pessoa vê ao abrir o portal de novo.`
      : `${company.name}: personagem 3D desligado. O avatar aparece como imagem.`;
  }
};

/** Whether the company is a demonstration, or a client. */
export const demoSwitch: CompanySwitch = {
  failure: 'Não foi possível alterar a empresa.',
  turn: async company => {
    const isDemo = !company.isDemo;
    await changeCompanyDemo(company.id, isDemo);
    return isDemo
      ? `${company.name} é uma empresa de demonstração: não conta como cliente.`
      : `${company.name} volta a contar como cliente.`;
  }
};

/** The signup of the company's login page. Who is waiting stays in the line, and a link with a key goes on working. */
export const signupSwitch: CompanySwitch = {
  failure: 'Não foi possível alterar o cadastro na tela de login.',
  turn: async company => {
    const enabled = company.loginSignup === false;
    await changeCompanySignup(company.id, enabled);
    return enabled
      ? `${company.name}: cadastro na tela de login ligado.`
      : `${company.name}: cadastro na tela de login desligado. Só se cadastra quem tiver um link da empresa.`;
  }
};
