/**
 * Where a training opens, for the operation: a company's, on its days inside that company; a model, on the same board
 * without dates.
 */
export const trainingBoard = ({ courseId, companyId, sipatEventId }: { courseId: string; companyId?: string | null; sipatEventId?: string | null }) =>
  companyId && sipatEventId ? `/platform/companies/${companyId}/treinamentos/${sipatEventId}` : `/platform/courses/${courseId}`;
