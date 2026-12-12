// Runs before the first paint: a saved dark choice is applied before the page shows, so it never flashes light.
try { if (localStorage.getItem('theme') === 'dark') document.documentElement.dataset.theme = 'dark'; } catch { /* no storage: the page stays light */ }
