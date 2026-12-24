/** The frame around the pages: the whole, the body that holds the side menu and the page, and the page. */
export const management = {
  layout: 'min-h-[calc(100vh-0.25rem)] text-[14px] text-ink [font-family:var(--font-sans,Geist),system-ui,sans-serif] [--shell-top:0rem]',
  // the company's strip sits above everything: what sticks, sticks under it
  companyStrip: '[--shell-top:2.75rem] max-[861px]:[--shell-top:4.5rem]',
  body: 'grid min-h-[calc(100vh-var(--shell-top)-0.25rem)] grid-cols-[264px_minmax(0,1fr)] max-[861px]:flex max-[861px]:flex-col',
  // the course editor covers the screen and has no side menu
  editorBody: 'grid min-h-[calc(100vh-4.625rem)] grid-cols-[14.25rem_minmax(0,1fr)] max-[901px]:grid-cols-[1fr] max-[681px]:block max-[681px]:min-h-[calc(100vh-4.0625rem)]',
  // important: PlatformCourses.css still paints `.portal-content:has(.course-workspace)`, which lost to the old rule here
  content: 'min-w-0 bg-(--admin-bg)! px-[32px] pt-[32px] pb-[48px] max-[1201px]:px-[24px] max-[861px]:p-[24px] max-[601px]:p-[16px]',
};

/** Of who only takes trainings. The class `portal-layout-learner` beside it is what turns the participant's colours on. */
export const learner = {
  layout: '[--shell-top:0rem]',
  body: 'grid min-h-[calc(100vh-0.25rem)] grid-cols-[248px_minmax(0,1fr)] bg-paper max-[861px]:block max-[861px]:min-h-screen',
  content: 'mx-auto w-full max-w-none min-w-0 px-[clamp(1rem,3vw,2.5rem)] pt-5 pb-8 [container:learner-content/inline-size] max-[861px]:px-4 max-[861px]:pt-4 max-[861px]:pb-[calc(6rem+env(safe-area-inset-bottom))]',
};
