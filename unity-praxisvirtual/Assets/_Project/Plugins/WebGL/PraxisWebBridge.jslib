mergeInto(LibraryManager.library, {
  PraxisWeb_DownloadTextFile: function (filenamePtr, contentPtr, mimePtr) {
    try {
      var filename = UTF8ToString(filenamePtr) || "export.txt";
      var content = UTF8ToString(contentPtr) || "";
      var mime = UTF8ToString(mimePtr) || "text/plain;charset=utf-8";
      var blob = new Blob([content], { type: mime });
      var url = URL.createObjectURL(blob);
      var a = document.createElement("a");
      a.href = url;
      a.download = filename;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      setTimeout(function () { URL.revokeObjectURL(url); }, 2500);
    } catch (e) {
      console.warn("[PraxisWebBridge] DownloadTextFile error:", e);
    }
  },

  PraxisWeb_DownloadBase64File: function (filenamePtr, base64Ptr, mimePtr) {
    try {
      var filename = UTF8ToString(filenamePtr) || "export.png";
      var b64 = UTF8ToString(base64Ptr) || "";
      var mime = UTF8ToString(mimePtr) || "image/png";
      var bin = atob(b64);
      var len = bin.length;
      var bytes = new Uint8Array(len);
      for (var i = 0; i < len; i++) bytes[i] = bin.charCodeAt(i);
      var blob = new Blob([bytes], { type: mime });
      var url = URL.createObjectURL(blob);
      var a = document.createElement("a");
      a.href = url;
      a.download = filename;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      setTimeout(function () { URL.revokeObjectURL(url); }, 2500);
    } catch (e) {
      console.warn("[PraxisWebBridge] DownloadBase64File error:", e);
    }
  },

  PraxisWeb_SpeakPtBr: function (textPtr, preferFemale) {
    try {
      if (typeof window === "undefined" || !("speechSynthesis" in window)) return;
      var text = UTF8ToString(textPtr) || "";
      if (!text.trim()) return;
      window.speechSynthesis.cancel();
      var utt = new SpeechSynthesisUtterance(text);
      utt.lang = "pt-BR";
      utt.rate = 1.04;
      utt.pitch = preferFemale ? 1.04 : 0.94;
      var voices = window.speechSynthesis.getVoices() || [];
      var ptVoices = voices.filter(function (v) { return (v.lang || "").toLowerCase().indexOf("pt") === 0; });
      var femHints = ["francisca", "maria", "luciana", "fernanda", "helena", "female", "google português"];
      var maleHints = ["antonio", "daniel", "felipe", "ricardo", "male", "fábio"];
      var hints = preferFemale ? femHints : maleHints;
      var chosen = null;
      for (var h = 0; h < hints.length && !chosen; h++) {
        for (var i = 0; i < ptVoices.length; i++) {
          if ((ptVoices[i].name || "").toLowerCase().indexOf(hints[h]) >= 0) {
            chosen = ptVoices[i];
            break;
          }
        }
      }
      if (!chosen && ptVoices.length > 0) chosen = ptVoices[0];
      if (chosen) utt.voice = chosen;
      window.speechSynthesis.speak(utt);
    } catch (e) {
      console.warn("[PraxisWebBridge] SpeakPtBr error:", e);
    }
  },

  PraxisWeb_StopSpeech: function () {
    try {
      if (typeof window !== "undefined" && "speechSynthesis" in window) {
        window.speechSynthesis.cancel();
      }
    } catch (e) {}
  },

  PraxisWeb_IsSpeaking: function () {
    try {
      if (typeof window !== "undefined" && "speechSynthesis" in window) {
        return window.speechSynthesis.speaking ? 1 : 0;
      }
    } catch (e) {}
    return 0;
  },

  PraxisWeb_GetQueryParam: function (namePtr) {
    var result = "";
    try {
      var name = UTF8ToString(namePtr) || "";
      if (typeof window !== "undefined" && window.location && window.location.search) {
        var params = new URLSearchParams(window.location.search);
        result = params.get(name) || "";
      }
    } catch (e) {
      result = "";
    }
    var bufferSize = lengthBytesUTF8(result) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(result, buffer, bufferSize);
    return buffer;
  },

  PraxisWeb_OpenUrl: function (urlPtr) {
    try {
      var url = UTF8ToString(urlPtr);
      if (url && typeof window !== "undefined") {
        window.open(url, "_blank", "noopener,noreferrer");
      }
    } catch (e) {}
  },

  PraxisWeb_IsTouchDevice: function () {
    try {
      if (typeof window === "undefined") return 0;
      var hasTouch = ("ontouchstart" in window) ||
        (typeof navigator !== "undefined" && (navigator.maxTouchPoints > 0 || navigator.msMaxTouchPoints > 0));
      var coarse = window.matchMedia && window.matchMedia("(pointer: coarse)").matches;
      var mobileUa = typeof navigator !== "undefined" && /Android|iPhone|iPad|iPod|Mobile|Tablet/i.test(navigator.userAgent || "");
      return (hasTouch && (coarse || mobileUa || window.innerWidth <= 1024)) ? 1 : 0;
    } catch (e) {
      return 0;
    }
  },

  PraxisWeb_SaveSimSyncToErp: function (encId, simlabJsonPtr, spaghettiB64Ptr) {
    try {
      if (typeof window === "undefined" || !window.localStorage) return;
      var num = parseInt(encId, 10) || 1;
      var pad = (num < 10 ? "0" : "") + num;
      var simlabJson = UTF8ToString(simlabJsonPtr) || "";
      var spB64 = UTF8ToString(spaghettiB64Ptr) || "";
      var payload = {
        encId: num,
        syncedAt: new Date().toISOString(),
        simlabJson: simlabJson,
        spaghettiDataUrl: spB64 ? ("data:image/png;base64," + spB64) : ""
      };
      var raw = JSON.stringify(payload);
      window.localStorage.setItem("praxis_sim_sync_" + pad, raw);
      window.localStorage.setItem("praxis_sim_sync_latest", JSON.stringify({ encId: num, syncedAt: payload.syncedAt }));
    } catch (e) {
      console.warn("[PraxisWebBridge] SaveSimSyncToErp error:", e);
    }
  },

  PraxisWeb_SaveAndCloseSimulator: function (encId, simlabJsonPtr, spaghettiB64Ptr) {
    try {
      var num = parseInt(encId, 10) || 1;
      var pad = (num < 10 ? "0" : "") + num;
      var simlabJson = UTF8ToString(simlabJsonPtr) || "";
      var spB64 = UTF8ToString(spaghettiB64Ptr) || "";
      if (typeof window !== "undefined" && window.localStorage) {
        var payload = {
          encId: num,
          syncedAt: new Date().toISOString(),
          shiftClosed: true,
          simlabJson: simlabJson,
          spaghettiDataUrl: spB64 ? ("data:image/png;base64," + spB64) : ""
        };
        window.localStorage.setItem("praxis_sim_sync_" + pad, JSON.stringify(payload));
        window.localStorage.setItem("praxis_sim_sync_latest", JSON.stringify({ encId: num, syncedAt: payload.syncedAt, shiftClosed: true }));
      }
      if (typeof window !== "undefined") {
        // Fecha a aba se foi aberta pelo PRAXIS ERP (target=_blank); senão redireciona de volta ao ERP do encontro!
        try { window.close(); } catch (err) {}
        setTimeout(function () {
          try {
            if (!window.closed) {
              window.location.href = "../erp.html?enc=" + pad + "&tab=form&saved=1";
            }
          } catch (err2) {}
        }, 350);
      }
    } catch (e) {
      console.warn("[PraxisWebBridge] SaveAndCloseSimulator error:", e);
    }
  }
});
