import { useRef, useState } from 'react';
import type { CompanyCapabilities, PlatformCourse, SipatEvent, SipatPlanSummary } from '@/api';
import type { DaySlots } from './model';

export type AutoSaveState = 'idle' | 'saving' | 'saved' | 'failed';

/** The training on the board and where its saving is: what every part of the builder reads and changes. */
export function useBuilderState(isNew: boolean) {
  const [sipat, setSipat] = useState<SipatEvent | null>(null);
  // the address of one that does not exist, or that is of another unit
  const [missing, setMissing] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [stage, setStage] = useState<'setup' | 'grid'>(isNew ? 'setup' : 'grid');
  const [name, setName] = useState('');
  const [dayCount, setDayCount] = useState(5);
  const [startDate, setStartDate] = useState('');
  const [days, setDays] = useState<DaySlots[]>([]);
  const [dirty, setDirty] = useState(false);
  // the draft saves itself a few seconds after each change: 'saving' while it goes, 'saved' once it is on the server
  const [autoSave, setAutoSave] = useState<AutoSaveState>('idle');
  // the save on its way, so a second one waits for it (and never creates the training twice)
  const saving = useRef<Promise<string | null> | null>(null);
  // a new name on its way to the server; answers whether it got there
  const naming = useRef<Promise<boolean> | null>(null);
  // what the screen holds right now, read after a save to know whether something changed meanwhile
  const latest = useRef({ name: '', days: [] as DaySlots[], limit: '', opensByDay: false });
  // the training once created, read by a save that waited for another
  const sipatRef = useRef<SipatEvent | null>(null);
  // the last day the training can be taken, when it runs past its last day ('': it ends with its last day)
  const [limit, setLimit] = useState('');
  // the days open to the participants each on its own date, instead of all at once
  const [opensByDay, setOpensByDay] = useState(false);
  const [busy, setBusy] = useState(false);
  // where the save is: a published training is saved and then goes to its participants, one after the other
  const [doing, setDoing] = useState<'saving' | 'updating' | null>(null);
  // saved, and what was saved did not get to the participants: the page does not let go of it before it is said
  const [undelivered, setUndelivered] = useState(false);
  // the last day removed, kept for a few seconds so it can be put back
  const [removed, setRemoved] = useState<{ day: DaySlots; index: number } | null>(null);
  // problems are only shown after a save or publish attempt, then they update live as they get fixed
  const [showIssues, setShowIssues] = useState(false);
  // a template of the operation: what its name is saved with
  const [templateCourse, setTemplateCourse] = useState<PlatformCourse | null>(null);
  const [others, setOthers] = useState<SipatEvent[]>([]);
  const [plans, setPlans] = useState<SipatPlanSummary[]>([]);
  // what the company's plan allows; unknown (null) leaves everything open and the server decides
  const [capabilities, setCapabilities] = useState<CompanyCapabilities | null>(null);

  latest.current = { name, days, limit, opensByDay };
  sipatRef.current = sipat;

  return {
    sipat, setSipat, missing, setMissing, loading, setLoading, error, setError, notice, setNotice, stage, setStage, name, setName, dayCount, setDayCount,
    startDate, setStartDate, days, setDays, dirty, setDirty, autoSave, setAutoSave, saving, naming, latest, sipatRef, limit, setLimit, opensByDay, setOpensByDay,
    busy, setBusy, doing, setDoing, undelivered, setUndelivered, removed, setRemoved, showIssues, setShowIssues, templateCourse, setTemplateCourse,
    others, setOthers, plans, setPlans, capabilities, setCapabilities,
  };
}

export type BuilderState = ReturnType<typeof useBuilderState>;
