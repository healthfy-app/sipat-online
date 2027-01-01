import { personKind, personStep } from '@/collaborators/person/personStep';
import { personView } from '@/collaborators/person/personView';
import type { DrillView, DrillViews } from '@/drill/DrillPanel';
import type { Drill } from '@/drill/useDrill';
import { CompanyPeople } from './CompanyPeople';
import { PeopleByCompany, type CountedCompany } from './PeopleByCompany';
import { companyKind, companyStep, groupKind } from './peopleSteps';

type Group = Omit<DrillView, 'body'> & { companies: readonly CountedCompany[] };

/**
 * What a page that counts the people of many companies shows on its panel: how many are of each one, who they are and, of
 * each person, the training to the last video. `companies`: all the ones the page has; `groupOf`: the ones a count adds
 * up, by what its step is about.
 */
export function companyPeopleViews(drill: Drill, companies: readonly CountedCompany[], groupOf: (about: string) => Group | null): DrillViews {
  return {
    [groupKind]: about => {
      const group = groupOf(about);
      return group && { ...group, body: <PeopleByCompany companies={group.companies} onOpen={id => drill.open(companyStep(id))} /> };
    },
    [companyKind]: id => {
      const company = companies.find(item => item.id === id);
      return company ? { title: company.name, named: true, description: 'Com acesso ativo', body: <CompanyPeople companyId={id} onOpen={person => drill.open(personStep(person, id))} /> } : null;
    },
    [personKind]: about => personView(about),
  };
}
