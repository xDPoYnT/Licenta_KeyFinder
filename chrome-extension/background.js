// background.js — Service Worker (Manifest V3)
// Buclă automată: cere URL de scrapit → deschide tab → primește prețul → trimite la server → închide tab

// ── Configurare ────────────────────────────────────────────────────────────
const DEFAULT_API_BASE = "http://localhost:5000";
const POLL_INTERVAL_MS = 15_000;   // 15 secunde între scrape-uri
const TAB_LOAD_WAIT_MS = 4_000;    // timp de așteptare după încărcarea paginii (render JS)
const TAB_TIMEOUT_MS   = 30_000;   // timeout maxim per tab

let isRunning    = false;
let apiBase      = DEFAULT_API_BASE;
let stats        = { scraped: 0, failed: 0, lastError: null, lastSuccess: null };

// ── Inițializare ──────────────────────────────────────────────────────────
chrome.runtime.onInstalled.addListener(async () => {
  const stored = await chrome.storage.local.get("apiBase");
  if (stored.apiBase) apiBase = stored.apiBase;
  await chrome.storage.local.set({ running: false, stats });
  console.log("[KeyFinder] Extensie instalată. API:", apiBase);
});

chrome.runtime.onStartup.addListener(async () => {
  const stored = await chrome.storage.local.get(["apiBase", "running"]);
  if (stored.apiBase) apiBase = stored.apiBase;
  if (stored.running) startLoop();
});

// ── Mesaje din popup ──────────────────────────────────────────────────────
chrome.runtime.onMessage.addListener((msg, _sender, sendResponse) => {
  if (msg.type === "START") {
    startLoop();
    sendResponse({ ok: true });
  } else if (msg.type === "STOP") {
    stopLoop();
    sendResponse({ ok: true });
  } else if (msg.type === "SET_API") {
    apiBase = msg.apiBase.replace(/\/$/, "");
    chrome.storage.local.set({ apiBase });
    sendResponse({ ok: true });
  } else if (msg.type === "GET_STATUS") {
    sendResponse({ isRunning, stats, apiBase });
  } else if (msg.type === "PRICE_RESULT") {
    // Primit din content.js via tab messaging
    handlePriceResult(msg.data);
    sendResponse({ ok: true });
  }
  return true; // async response
});

// ── Loop principal ────────────────────────────────────────────────────────
let loopTimeout = null;

function startLoop() {
  if (isRunning) return;
  isRunning = true;
  chrome.storage.local.set({ running: true });
  console.log("[KeyFinder] Loop pornit");
  runOnce();
}

function stopLoop() {
  isRunning = false;
  chrome.storage.local.set({ running: false });
  if (loopTimeout) { clearTimeout(loopTimeout); loopTimeout = null; }
  console.log("[KeyFinder] Loop oprit");
}

async function runOnce() {
  if (!isRunning) return;

  try {
    // 1. Cere următorul URL de scrapit
    const resp = await fetch(`${apiBase}/api/scraper/next`, {
      headers: { "Accept": "application/json" }
    });

    if (!resp.ok) {
      console.warn("[KeyFinder] /api/scraper/next HTTP", resp.status);
      scheduleNext(POLL_INTERVAL_MS * 2);
      return;
    }

    const job = await resp.json();

    if (!job || !job.url) {
      // Nu e nimic de scrapit, asteaptă mai mult
      console.log("[KeyFinder] Nimic de scrapit, astept...");
      scheduleNext(POLL_INTERVAL_MS * 4);
      return;
    }

    console.log(`[KeyFinder] Scraping: ${job.gameTitle} @ ${job.storeName} → ${job.url}`);

    // 2. Deschide tab, extrage prețul, actualizează
    await scrapeTab(job);

  } catch (err) {
    stats.failed++;
    stats.lastError = err.message;
    console.error("[KeyFinder] Eroare loop:", err.message);
    scheduleNext(POLL_INTERVAL_MS * 2);
    return;
  }

  scheduleNext(POLL_INTERVAL_MS);
}

function scheduleNext(delay) {
  if (!isRunning) return;
  loopTimeout = setTimeout(runOnce, delay);
}

// ── Scraping unui tab ─────────────────────────────────────────────────────
async function scrapeTab(job) {
  let tabId = null;
  const timeout = new Promise((_, reject) =>
    setTimeout(() => reject(new Error("Tab timeout")), TAB_TIMEOUT_MS)
  );

  try {
    // Deschide tab în fundal
    const tab = await chrome.tabs.create({ url: job.url, active: false });
    tabId = tab.id;

    // Asteaptă încărcarea completă
    await Promise.race([waitForTabLoad(tabId), timeout]);

    // Asteaptă renderizarea JavaScript (React, Vue etc.)
    await sleep(TAB_LOAD_WAIT_MS);

    // Injectează content script și extrage prețul
    const results = await chrome.scripting.executeScript({
      target: { tabId },
      func:   extractPriceFromPage,
      args:   [job.storeName, job.url]
    });

    const result = results?.[0]?.result;

    if (result?.price > 0) {
      // Trimite prețul la server
      await sendPriceToServer(job.id, result.price, result.currency || "RON");
      stats.scraped++;
      stats.lastSuccess = `${job.gameTitle} @ ${job.storeName}: ${result.price} ${result.currency}`;
      console.log(`[KeyFinder] ✓ ${job.gameTitle} @ ${job.storeName}: ${result.price} ${result.currency}`);
    } else {
      stats.failed++;
      stats.lastError = `${job.gameTitle} @ ${job.storeName}: preț negăsit`;
      console.warn(`[KeyFinder] ✗ ${job.gameTitle} @ ${job.storeName}: preț negăsit`);
    }

    await chrome.storage.local.set({ stats });

  } finally {
    // Închide tab-ul întotdeauna
    if (tabId) {
      try { await chrome.tabs.remove(tabId); } catch (_) {}
    }
  }
}

function waitForTabLoad(tabId) {
  return new Promise((resolve) => {
    const listener = (id, info) => {
      if (id === tabId && info.status === "complete") {
        chrome.tabs.onUpdated.removeListener(listener);
        resolve();
      }
    };
    chrome.tabs.onUpdated.addListener(listener);
  });
}

function sleep(ms) {
  return new Promise(resolve => setTimeout(resolve, ms));
}

// ── Trimite prețul la server ───────────────────────────────────────────────
async function sendPriceToServer(id, price, currency) {
  const resp = await fetch(`${apiBase}/api/scraper/update`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ id, price, currency, available: true })
  });
  if (!resp.ok) throw new Error(`/api/scraper/update HTTP ${resp.status}`);
  return resp.json();
}

function handlePriceResult(data) {
  if (data?.price > 0) {
    sendPriceToServer(data.id, data.price, data.currency || "RON")
      .catch(err => console.error("[KeyFinder] sendPriceToServer:", err));
  }
}

// ── Funcție injectată în pagina web (rulează în contextul tab-ului) ────────
// IMPORTANT: Această funcție NU poate accesa variabile din background.js.
// Tot codul necesar trebuie să fie inline.
function extractPriceFromPage(storeName, url) {
  const EUR_TO_RON = 4.97;
  const USD_TO_RON = 4.62;
  const GBP_TO_RON = 5.85;

  function toRON(amount, currency) {
    const cur = (currency || "RON").toUpperCase();
    if (cur === "EUR") return Math.round(amount * EUR_TO_RON * 100) / 100;
    if (cur === "USD") return Math.round(amount * USD_TO_RON * 100) / 100;
    if (cur === "GBP") return Math.round(amount * GBP_TO_RON * 100) / 100;
    return Math.round(amount * 100) / 100;
  }

  function parseNum(s) {
    if (s == null) return 0;
    const v = parseFloat(String(s).replace(/,/g, "").trim());
    return isFinite(v) && v > 0 && v < 2000 ? v : 0;
  }

  // ── 1. JSON-LD schema.org/Product ────────────────────────────────────────
  function tryJsonLd(defaultCurrency) {
    const scripts = document.querySelectorAll('script[type="application/ld+json"]');
    let best = { price: 0, currency: defaultCurrency };

    for (const s of scripts) {
      try {
        const data = JSON.parse(s.textContent);
        const items = Array.isArray(data) ? data : [data];
        for (const item of items) {
          if (!item["@type"]?.toString().includes("Product")) continue;
          const offers = item.offers || item.Offers;
          if (!offers) continue;
          const list = Array.isArray(offers) ? offers : [offers];
          for (const o of list) {
            if ((o.availability || "").includes("OutOfStock")) continue;
            const cur = o.priceCurrency || defaultCurrency;
            for (const f of ["price", "lowPrice", "salePrice"]) {
              const v = parseNum(o[f]);
              if (v > 0 && (best.price === 0 || v < best.price))
                best = { price: v, currency: cur };
            }
          }
        }
      } catch (_) {}
    }
    return best.price > 0 ? best : null;
  }

  // ── 2. meta itemprop="price" ─────────────────────────────────────────────
  function tryMetaItemprop(defaultCurrency) {
    const meta    = document.querySelector('meta[itemprop="price"]');
    const metaCur = document.querySelector('meta[itemprop="priceCurrency"]');
    if (!meta) return null;
    const content = meta.getAttribute("content") || "";
    if (content.includes("{") || content.includes("%")) return null; // template Magento
    const v   = parseNum(content);
    const cur = metaCur?.getAttribute("content") || defaultCurrency;
    return v > 0 ? { price: v, currency: cur } : null;
  }

  // ── 3. __APOLLO_STATE__ (Eneba) ───────────────────────────────────────────
  function tryApolloState() {
    const el = document.getElementById("__APOLLO_STATE__");
    if (!el) return null;
    try {
      const data = JSON.parse(el.textContent);
      for (const [key, val] of Object.entries(data)) {
        if (!key.startsWith("Product::") || typeof val !== "object") continue;
        for (const field of ["lowestListingPrice", "cheapestPrice", "price"]) {
          if (!val[field]) continue;
          const pf = val[field];
          const v  = typeof pf === "object" ? parseNum(pf.amount ?? pf.value) : parseNum(pf);
          if (v > 0) return { price: v, currency: "EUR" };
        }
      }
    } catch (_) {}
    return null;
  }

  // ── 4. window._preloadedState (Kinguin) ───────────────────────────────────
  function tryKinguinState() {
    // Legim din <script> tag, nu din window (content scripts au world izolat)
    const scripts = document.querySelectorAll("script:not([src])");
    for (const s of scripts) {
      if (!s.textContent.includes("_preloadedState")) continue;
      // salesPrices
      const sp = s.textContent.match(/"salesPrices"\s*:\s*\{([^}]+)\}/);
      if (sp) {
        for (const field of ["steam_price", "uplay_price", "origin_price",
                              "battlenet_price", "gog_price"]) {
          const m = sp[1].match(new RegExp(`"${field}"\\s*:\\s*"?([0-9]+\\.?[0-9]*)"?`));
          if (m) {
            const v = parseNum(m[1]);
            if (v > 0) return { price: v, currency: "USD" };
          }
        }
      }
      // priceEur fallback
      const eur = s.textContent.match(/"priceEur"\s*:\s*([0-9]+\.?[0-9]*)/);
      if (eur) { const v = parseNum(eur[1]); if (v > 0) return { price: v, currency: "EUR" }; }
    }
    return null;
  }

  // ── 5. DOM selectori specifici per site ───────────────────────────────────
  function tryDomSelectors(storeLower) {
    const selectors = {
      "eneba":    ['[data-e2e="product-price"] span', '[class*="Price__price"]',
                   '[class*="price__amount"]', '.price-value'],
      "g2a":      ['[class*="price"][class*="sale"]', '[data-locator*="price"]',
                   '[class*="lowest"][class*="price"]', '.price--main'],
      "kinguin":  ['[class*="price"][class*="cheapest"]', '.offer-price__value',
                   '[class*="PriceComponent"]', '[class*="cheapest-price"]'],
      "cdkeys":   ['.price-wrapper .price', '[class*="price-box"] .price',
                   '.pdp-price .price', 'span.price'],
      "gamivo":   ['[class*="price"][class*="regular"]', '[itemprop="price"]',
                   '[class*="ProductPrice"]', '.product-price__value'],
      "hrk game": ['[itemprop="price"]', '.price-info .price',
                   '[class*="product-price"]', '.price'],
    };

    const list = selectors[storeLower] || [];
    for (const sel of list) {
      try {
        const el = document.querySelector(sel);
        if (!el) continue;
        const text = (el.getAttribute("content") || el.textContent || "")
          .replace(/[^0-9.,]/g, "").trim();
        const v = parseNum(text);
        if (v > 0) return { price: v, currency: "EUR" };
      } catch (_) {}
    }
    return null;
  }

  // ── Dispecer ──────────────────────────────────────────────────────────────
  const store = storeName.toLowerCase().trim();
  const urlL  = url.toLowerCase();

  let result = null;
  let defaultCurrency = "EUR";
  if (urlL.includes("hrkgame.com") || urlL.includes("g2a.com")) defaultCurrency = "USD";
  if (urlL.includes("cdkeys.com")) defaultCurrency = "GBP";

  // Încearcă în ordinea fiabilității
  if (urlL.includes("kinguin.net")) result = tryKinguinState();
  if (!result && urlL.includes("eneba.com"))  result = tryApolloState();
  if (!result) result = tryJsonLd(defaultCurrency);
  if (!result) result = tryMetaItemprop(defaultCurrency);
  if (!result) result = tryDomSelectors(store);

  if (!result || result.price <= 0) {
    console.warn("[KeyFinder content] Preț negăsit pe", url);
    return null;
  }

  // Convertim în RON
  const priceRON = toRON(result.price, result.currency);
  console.log(`[KeyFinder content] Preț: ${result.price} ${result.currency} = ${priceRON} RON`);
  return { price: priceRON, currency: "RON", rawPrice: result.price, rawCurrency: result.currency };
}
