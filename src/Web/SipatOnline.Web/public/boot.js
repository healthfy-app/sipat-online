// Starts the first calls of the portal while the app itself is still downloading, so they run side by side instead
// of one after the other: whose address this is, who is signed in and, on the participant's home, the trainings with
// what their page shows over them (the person's place in the ranking and their draws), so that it opens in one piece.
// The app picks each answer up once (see api/http.ts); anything missing or failed is simply asked again the usual way.
// The built page asks for this file under a name of its own (see bootScript.ts).
(function () {
  // a picture the browser kept broken (version 1.12.2 sent some) is fetched again, once, over the copy it kept
  var again = {};
  document.addEventListener('error', function (event) {
    var picture = event.target, address = picture && picture.tagName === 'IMG' ? picture.src : '';
    if (address.indexOf(location.origin + '/api/') !== 0 || again[address] || !window.fetch) return;
    again[address] = true;
    event.stopImmediatePropagation();
    var retry = function () { if (picture.src === address) picture.src = address; };
    fetch(address, { cache: 'reload', credentials: 'include', headers: { Accept: 'image/webp,*/*' } })
      .then(function (response) { return response.blob(); }).then(retry, retry);
  }, true);
  // the sign of the page is in Portuguese: in the other language its words wait for the app (i18n/language.ts)
  try { if (localStorage.getItem('sipat.language') === 'es') document.documentElement.lang = 'es'; } catch (error) { /* no storage */ }
  // whose portal opened last on this device: its code comes with the page too, and the one of the page of this address,
  // instead of after the session. The build writes the files here; where nobody is signed in there is nothing to bring
  var portals = {};
  try {
    var portal = localStorage.getItem('sipat:portal');
    var address = location.pathname !== '/' ? location.pathname
      : location.hostname.indexOf('ops.') === 0 ? '/platform' : portal === 'management' ? '/admin/dashboard' : '/learning';
    for (var place in portals[portal] || {}) {
      if (address === place || (/^$|\/$/.test(place) && address.indexOf(place) === 0)) portals[portal][place].forEach(function (file) {
        var link = document.createElement('link');
        link.rel = 'modulepreload'; link.crossOrigin = ''; link.href = file;
        document.head.appendChild(link);
      });
    }
  } catch (error) { /* no storage: the code comes after the session */ }
  try {
    // the operation's address has its own sign-in and no participant home: the app asks there as it always did
    if (location.hostname.indexOf('ops.') === 0) {
      // a training link made on the operation's address (before that was fixed): the training is the company's, so
      // the person is sent to the company's own address, where they sign in and land on it
      var training = location.pathname === '/learning' && new URLSearchParams(location.search).get('treinamento');
      if (training && /^[0-9a-f-]{36}$/i.test(training)) {
        document.documentElement.style.visibility = 'hidden';
        var show = function () { document.documentElement.style.visibility = ''; };
        fetch('/api/training-links/' + training, { headers: { Accept: 'application/json' } })
          .then(function (response) { return response.ok ? response.json() : null; })
          .then(function (found) {
            if (found && /^[a-z0-9-]+$/.test(found.companyKey)) {
              location.replace('https://' + found.companyKey + '.' + location.host.slice(4) + '/learning?treinamento=' + training);
            } else show();
          }, show);
      }
      return;
    }
    var get = function (path) { return fetch(path, { credentials: 'include', headers: { Accept: 'application/json' } }); };
    var boot = { branding: get('/api/tenant/branding'), session: get('/api/identity/session') };
    if ((location.pathname === '/' && portal !== 'management') || /^\/learning(\/treinamentos\/|$)/.test(location.pathname)) {
      // the home is only of who learns: asked at once where the last session here was of one, else after the session
      // says so (a visitor without a session, or an administrator, never asks it)
      var learns = false;
      try { learns = localStorage.getItem('sipat:learns') === '1'; } catch (error) { /* no storage */ }
      var learner = learns ? Promise.resolve(true) : boot.session
        .then(function (response) { return response.ok ? response.clone().json() : null; })
        .then(function (session) { return !!(session && session.can && session.can.learn); });
      var ofLearner = function (path) { return learner.then(function (yes) { return yes ? get(path) : null; }); };
      boot.home = ofLearner('/api/learning/home');
      boot.standing = ofLearner('/api/learning/ranking?by=people&scope=all&period=all&top=0');
      boot.draws = ofLearner('/api/learning/draws');
    }
    // a call that fails here must not show as an unhandled error: the app decides what to do with it
    for (var key in boot) boot[key].catch(function () {});
    window.__sipatBoot = boot;
  } catch (error) { /* an old browser: the app loads the usual way */ }
})();
