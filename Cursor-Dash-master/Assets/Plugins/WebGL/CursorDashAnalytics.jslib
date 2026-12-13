// Data tracking: the one event a page can still send while it goes away. When the tab is hidden or closed the
// browser posts `session_end` (with what the player was doing) straight to Firebase `events/uid`, using a
// request the browser finishes even after the page is gone. It can still be lost (a killed mobile app), so the
// metrics page also ends a session after a stretch with no events.
mergeInto(LibraryManager.library, {
  CursorDashAnalytics_Configure: function (urlPtr, sessionPtr) {
    var state = window.cursorDashAnalytics || (window.cursorDashAnalytics = { phase: 'menu', sent: false, bound: false });
    state.url = UTF8ToString(urlPtr);
    state.session = UTF8ToString(sessionPtr);
    if (state.bound) return;
    state.bound = true;
    var leave = function () {
      var s = window.cursorDashAnalytics;
      if (!s || !s.url || s.sent) return;
      s.sent = true;
      var body = JSON.stringify({ name: 'session_end', session: s.session, time: { '.sv': 'timestamp' }, during: s.phase });
      // text/plain keeps the request simple enough for a beacon; the database reads the JSON body regardless.
      try {
        var queued = navigator.sendBeacon && navigator.sendBeacon(s.url, new Blob([body], { type: 'text/plain' }));
        if (!queued) fetch(s.url, { method: 'POST', body: body, keepalive: true, headers: { 'Content-Type': 'text/plain' } });
      } catch (e) { }
    };
    document.addEventListener('visibilitychange', function () {
      var s = window.cursorDashAnalytics;
      if (document.visibilityState === 'hidden') leave();
      else if (s) s.sent = false;   // back on the page: a later leave is reported again
    });
    window.addEventListener('pagehide', leave);
  },
  CursorDashAnalytics_SetPhase: function (phasePtr) {
    var s = window.cursorDashAnalytics;
    if (s) s.phase = UTF8ToString(phasePtr);
  },
  CursorDashAnalytics_Clear: function () {
    var s = window.cursorDashAnalytics;
    if (s) s.url = null;
  }
});
