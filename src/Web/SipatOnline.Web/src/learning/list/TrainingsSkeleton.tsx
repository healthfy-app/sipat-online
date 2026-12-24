/** The shape of the boxes while the answer comes. */
export function TrainingsSkeleton() {
  return <div aria-busy="true" className="grid gap-6 @min-[42rem]:grid-cols-2 @min-[62rem]:grid-cols-3" role="status">
    <span className="sr-only">Carregando os seus treinamentos...</span>
    {[0, 1, 2].map(item => <div aria-hidden="true" className="overflow-hidden rounded-[1.5rem] bg-white shadow-[0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)] nth-[n+2]:max-[640px]:hidden" key={item}>
      <div className="aspect-video animate-pulse bg-moss-85 motion-reduce:animate-none" />
      <div className="grid gap-3 px-5 pt-6 pb-8">
        <div className="h-6 w-3/5 animate-pulse rounded-lg bg-mist-62 motion-reduce:animate-none" />
        <div className="h-4 w-2/5 animate-pulse rounded-lg bg-mist-62 motion-reduce:animate-none" />
        <div className="mt-4 h-11 w-32 animate-pulse rounded-full bg-mist-62 motion-reduce:animate-none" />
      </div>
    </div>)}
  </div>;
}
