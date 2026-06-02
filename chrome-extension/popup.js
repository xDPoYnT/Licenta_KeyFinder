// popup.js — UI pentru extensia Chrome KeyFinder

const dot       = document.getElementById("dot");
const statusTxt = document.getElementById("statusText");
const btnToggle = document.getElementById("btnToggle");
const apiInput  = document.getElementById("apiBase");
const btnSave   = document.getElementById("btnSave");
const statScrp  = document.getElementById("statScraped");
const statFail  = document.getElementById("statFailed");
const lastMsg   = document.getElementById("lastMsg");

// ── Inițializare ──────────────────────────────────────────────────────────
async function init() {
  const resp = await sendMessage({ type: "GET_STATUS" });
  if (!resp) return;

  updateUI(resp.isRunning, resp.stats);
  apiInput.value = resp.apiBase || "http://localhost:5000";
}

function updateUI(running, stats) {
  if (running) {
    dot.className      = "dot running";
    statusTxt.className = "status-text running";
    statusTxt.textContent = "Rulează...";
    btnToggle.className   = "btn btn-stop";
    btnToggle.textContent = "⏹ Oprește Scraping";
  } else {
    dot.className       = "dot stopped";
    statusTxt.className = "status-text stopped";
    statusTxt.textContent = "Oprit";
    btnToggle.className   = "btn btn-start";
    btnToggle.textContent = "▶ Pornește Scraping";
  }

  if (stats) {
    statScrp.textContent = stats.scraped || 0;
    statFail.textContent = stats.failed  || 0;
    const msg = stats.lastSuccess || stats.lastError || "—";
    lastMsg.textContent  = msg;
    lastMsg.style.color  = stats.lastError && !stats.lastSuccess ? "#EF4444" : "#64748B";
  }
}

// ── Butoane ───────────────────────────────────────────────────────────────
btnToggle.addEventListener("click", async () => {
  const status = await sendMessage({ type: "GET_STATUS" });
  if (!status) return;

  const type = status.isRunning ? "STOP" : "START";
  await sendMessage({ type });

  // Refresh UI
  setTimeout(async () => {
    const newStatus = await sendMessage({ type: "GET_STATUS" });
    if (newStatus) updateUI(newStatus.isRunning, newStatus.stats);
  }, 200);
});

btnSave.addEventListener("click", async () => {
  const val = apiInput.value.trim().replace(/\/$/, "");
  if (!val) return;
  await sendMessage({ type: "SET_API", apiBase: val });
  btnSave.textContent = "✓ Salvat";
  setTimeout(() => (btnSave.textContent = "Salvează"), 1500);
});

// ── Refresh periodic cât popup e deschis ─────────────────────────────────
setInterval(async () => {
  const resp = await sendMessage({ type: "GET_STATUS" });
  if (resp) updateUI(resp.isRunning, resp.stats);
}, 2000);

// ── Helper ────────────────────────────────────────────────────────────────
function sendMessage(msg) {
  return new Promise((resolve) => {
    chrome.runtime.sendMessage(msg, (resp) => {
      if (chrome.runtime.lastError) { resolve(null); return; }
      resolve(resp);
    });
  });
}

init();
