mergeInto(LibraryManager.library, {
  CDGoogleOpen: function(receiver, serial, locationPtr, clientPtr, languagePtr, link) {
    if (window.cursorDashGoogleClose || !window.cursorDashUnity) return 0;
    var url = new URL(UTF8ToString(locationPtr), document.baseURI);
    if (url.origin !== location.origin) return 0;
    var objectName = UTF8ToString(receiver);
    url.searchParams.set("client", UTF8ToString(clientPtr));
    url.searchParams.set("lang", UTF8ToString(languagePtr));
    url.searchParams.set("flow", link ? "link" : "login");
    var previous = document.activeElement;
    var dialog = document.createElement("dialog");
    dialog.setAttribute("aria-label", "CursorDash · Google");
    dialog.style.cssText = "position:fixed;inset:0;width:100%;height:100%;max-width:none;max-height:none;box-sizing:border-box;margin:0;padding:12px;border:0;background:rgba(5,9,18,.72);z-index:2147483646;align-items:center;justify-content:center;";
    var frame = document.createElement("iframe");
    frame.title = "CursorDash · Google";
    frame.allow = "identity-credentials-get";
    frame.style.cssText = "width:min(352px,100%);height:min(286px,100%);border:0;border-radius:10px;background:#101b27;";
    frame.src = url.href;
    dialog.appendChild(frame);
    var closed = false;
    function dispose() {
      if (closed) return;
      closed = true;
      window.removeEventListener("message", receive);
      dialog.remove();
      if (previous && previous.isConnected && previous.focus) previous.focus({preventScroll:true});
      window.cursorDashGoogleClose = null;
    }
    function finish(value) {
      if (closed) return;
      dispose();
      window.cursorDashUnity.SendMessage(objectName, "ReceiveGoogle", serial + "\n" + value);
    }
    function receive(e) {
      if (e.origin !== location.origin || e.source !== frame.contentWindow || !e.data || e.data.type !== "cursordash-google") return;
      if (e.data.result === "ok" && typeof e.data.credential === "string" && e.data.credential.length > 0 && e.data.credential.length <= 16384)
        finish("ok\n" + e.data.credential);
      else if (e.data.result === "cancel") finish("cancel");
      else if (e.data.result === "error") finish("error");
    }
    window.cursorDashGoogleClose = dispose;
    window.addEventListener("message", receive);
    dialog.addEventListener("cancel", function(e) { e.preventDefault(); finish("cancel"); });
    dialog.addEventListener("click", function(e) { if (e.target === dialog) finish("cancel"); });
    frame.onerror = function() { finish("error"); };
    document.body.appendChild(dialog);
    try { if (dialog.showModal) dialog.showModal(); else dialog.setAttribute("open", ""); }
    catch (e) { dispose(); return 0; }
    dialog.style.display = "flex";
    return 1;
  },
  CDGoogleClose: function() {
    if (window.cursorDashGoogleClose) window.cursorDashGoogleClose();
  }
});
