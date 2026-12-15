mergeInto(LibraryManager.library, {
  // Unity sees a press a frame after the browser does, outside the user gesture, so window.open there
  // is blocked as a popup. Arm the link instead and open it on the release that ends this press.
  CDOpenLinkOnRelease: function(urlPtr) {
    var url;
    try { url = new URL(UTF8ToString(urlPtr)); } catch (e) { return 0; }
    if (url.protocol !== "https:") return 0;
    if (window.cursorDashLinkDisarm) window.cursorDashLinkDisarm();
    var done = false, timer = 0;
    function disarm() {
      if (done) return;
      done = true;
      window.removeEventListener("pointerup", open, true);
      window.removeEventListener("touchend", open, true);
      window.removeEventListener("mouseup", open, true);
      clearTimeout(timer);
      window.cursorDashLinkDisarm = null;
    }
    function open() {
      if (done) return;
      disarm();
      var w = window.open(url.href, "_blank", "noopener");
      if (w) { try { w.opener = null; } catch (e) {} }
    }
    // A mouse press, or a tap already lifted, has activated the page: open now. A finger still down
    // activates the page only when it lifts, so wait for that release.
    var activation = navigator.userActivation;
    if (activation && activation.isActive) { open(); return 1; }
    window.addEventListener("pointerup", open, true);
    window.addEventListener("touchend", open, true);
    window.addEventListener("mouseup", open, true);
    timer = setTimeout(disarm, 1500);
    window.cursorDashLinkDisarm = disarm;
    return 1;
  }
});
