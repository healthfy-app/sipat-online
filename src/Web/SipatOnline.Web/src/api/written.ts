/** Said on the window around every change sent to the server: what a screen kept of a read is stale (see collaborators/companyPeople). */
export const written = 'sipat:written';

export const sayWritten = () => { if (typeof window !== 'undefined') window.dispatchEvent(new Event(written)); };
