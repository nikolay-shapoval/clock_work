// One key per shift keeps simultaneous tabs independent. Local files work without the collector.
(() => {
  "use strict";
  const prefix = "clockwork.shift.v1.";
  const optOut = "clockwork.stats.off";
  const collector = "https://clock-work-playtests.headyswan128.chatgpt.site";
  const params = new URLSearchParams(location.search);
  const production = location.origin === "https://nikolay-shapoval.github.io" &&
    location.pathname.startsWith("/clock_work/");
  const privacySignal = navigator.doNotTrack === "1" || navigator.globalPrivacyControl === true;
  const revision = document.querySelector('meta[name="clockwork-revision"]');
  const build = revision ? revision.content : "release";
  const test = params.get("cwtest") === "1";
  const browserKey = "clockwork.visitor.v1";
  const testKey = browserKey + ".qa";
  let visitor;
  let disabled = params.get("stats") === "off";
  if (production && (disabled || privacySignal)) {
    try {
      localStorage.removeItem(browserKey);
      localStorage.removeItem(testKey);
    } catch (_) {}
  }
  try {
    if (disabled) localStorage.setItem(optOut, "1");
    if (params.get("stats") === "on") localStorage.removeItem(optOut);
    disabled = disabled || localStorage.getItem(optOut) === "1";
  } catch (_) {}
  const online = () => production && !privacySignal && !disabled;
  const terminal = s => ["completed","restart","title","closed","quit"].includes(s);
  let current = null, serial = 0, lastSend = 0, pending = null, sendTimer = 0, inCache = false;

  // Only an actual play session can create a code. A throwaway ID on every reload
  // would inflate the visitor count when storage is unavailable.
  function browserCode() {
    const key = test ? testKey : browserKey;
    const valid = value => /^[a-f0-9]{32}$/.test(value) && value !== "0".repeat(32);
    try {
      const saved = localStorage.getItem(key);
      if (valid(saved)) return saved;
      const random = crypto.getRandomValues(new Uint8Array(16));
      const code = Array.from(random, b => b.toString(16).padStart(2, "0")).join("");
      localStorage.setItem(key, code);
      const stored = localStorage.getItem(key);
      if (valid(stored)) return stored;
    } catch (_) {}
    return null;
  }

  function history() {
    const rows = [];
    try {
      for (let i=0; i<localStorage.length; i++) {
        const key = localStorage.key(i);
        if (!key || !key.startsWith(prefix)) continue;
        try {
          const data = JSON.parse(localStorage.getItem(key));
          if (data && prefix + data.id === key) rows.push(data);
        } catch (_) {}
      }
    } catch (_) {}
    return rows.sort((a,b) => b.updated - a.updated);
  }

  // Cross-origin writes never send account cookies. Keep only the latest pending snapshot.
  // An old network response cannot overwrite a final record (the server checks sequence).
  function transmit(row) {
    if (!online() || typeof fetch !== "function") return;
    try {
      const packet = { ...row };
      delete packet.version;
      // Keep the persistent code out of the shift history and downloadable files.
      if (visitor === undefined) visitor = browserCode();
      if (visitor) packet.visitor = visitor;
      fetch(collector + "/api/shifts", {
        method:"POST", body:JSON.stringify(packet), credentials:"omit", mode:"cors",
        referrerPolicy:"origin", keepalive:true
      }).catch(() => {});
    } catch (_) {}
  }

  function flush() {
    clearTimeout(sendTimer);
    sendTimer = 0;
    if (!pending) return;
    lastSend = Date.now();
    transmit(pending);
    pending = null;
  }

  function checkpoint(status, immediate) {
    const snap = { ...current, status, sequence:++serial, updated:Math.floor(Date.now()/1000) };
    try { localStorage.setItem(prefix + snap.id, JSON.stringify(snap)); } catch (_) {}
    if (!online()) return;
    pending = snap;
    const wait = 4000 - (Date.now() - lastSend);
    if (immediate || wait <= 0) flush();
    else if (!sendTimer) sendTimer = setTimeout(flush, wait);
  }

  function save(json) {
    try {
      const row = JSON.parse(json);
      const first = !current || current.id !== row.id;
      if (first) {
        flush();
        serial = 0;
        try {
          for (const old of history().slice(99)) localStorage.removeItem(prefix + old.id);
        } catch (_) {}
      }
      const resumed = current && current.status === "paused";
      current = { ...row, build, test };
      checkpoint(!terminal(row.status) && inCache ? "left" :
        document.hidden && row.status === "running" ? "hidden" : row.status,
        first || resumed || row.status !== "running");
    } catch (_) { /* Diagnostics must never interrupt the workshop. */ }
  }

  function page(status) {
    if (!current || terminal(current.status)) return;
    checkpoint(status || current.status, true);
    if (status === "closed") current = null;
  }

  // Browsers may put a navigated-away page in the back-forward cache. It can still
  // resume this very same shift, unlike a closed tab. Visibility events can arrive later.
  function visibility() {
    if (!inCache) page(document.hidden ? "hidden" : null);
  }
  document.addEventListener("visibilitychange", visibility);
  window.addEventListener("pagehide", e => {
    inCache = e.persisted;
    page(inCache ? "left" : "closed");
  });
  window.addEventListener("pageshow", e => {
    if (e.persisted) { inCache = false; visibility(); }
  });
  window.addEventListener("online", visibility);
  window.addEventListener("storage", e => {
    if (e.key === optOut) {
      disabled = e.newValue === "1";
      if (disabled) { pending = null; visitor = null; }
    }
    if (e.key === null || (e.key === (test ? testKey : browserKey) && !e.newValue))
      visitor = null;
  });

  window.ClockWorkJournal = {
    save,
    clock(ms) {
      if (current && current.status === "running") current.elapsedMs = Math.max(current.elapsedMs,ms);
    },
    exportMode: params.get("logs") === "1",
    showExport(lobby, ru) {
      const rows = history();
      const completed = rows.filter(r => r.status === "completed").length;
      const launches = new Set(rows.map(r => r.launch)).size;
      const p = document.createElement("p");
      p.textContent = ru ? "Запусков " + launches + " · Смен " + rows.length + " · Пройдено " + completed :
        "Launches " + launches + " · Shifts " + rows.length + " · Completed " + completed;
      const link = document.createElement("a");
      link.textContent = ru ? "Скачать журнал этого браузера" : "Download this browser’s journal";
      link.download = "Clock-Work-Shifts.json";
      link.href = URL.createObjectURL(new Blob([JSON.stringify(rows,null,2)], {type:"application/json"}));
      const back = document.createElement("a");
      back.href = location.pathname;
      back.textContent = ru ? "Открыть мастерскую" : "Open workshop";
      lobby.replaceChildren(lobby.querySelector("h1"),p,link,back);
    },
    showNotice(lobby, ru) {
      if (!production) return;
      const notice = document.createElement("a");
      notice.href = collector + "/";
      notice.target = "_blank";
      notice.rel = "noopener noreferrer";
      notice.className = "privacy";
      notice.textContent = online() ? (ru ? "Статистика посещений · Настройки" : "Play stats · Settings") :
        (ru ? "Отправка статистики отключена" : "Play stats disabled");
      lobby.appendChild(notice);
    }
  };
})();
