// content.js — rulează automat pe paginile magazine-urilor configurate
// Trimite prețul detectat la background.js dacă pagina a fost deschisă de extensie

(function () {
  // Verifică dacă pagina a fost deschisă de extensia noastră
  // (background.js injectează direct via executeScript, deci content.js e mai mult un fallback)
  const url   = window.location.href;
  const store = detectStore(url);
  if (!store) return;

  // Asteaptă puțin pentru render JS complet
  setTimeout(() => {
    const result = extractPrice(store, url);
    if (result?.price > 0) {
      chrome.runtime.sendMessage({ type: "PRICE_FOUND", data: result, url });
    }
  }, 3000);

  function detectStore(url) {
    const u = url.toLowerCase();
    if (u.includes("eneba.com"))   return "eneba";
    if (u.includes("g2a.com"))     return "g2a";
    if (u.includes("kinguin.net")) return "kinguin";
    if (u.includes("cdkeys.com"))  return "cdkeys";
    if (u.includes("gamivo.com"))  return "gamivo";
    if (u.includes("hrkgame.com")) return "hrk game";
    return null;
  }

  function parseNum(s) {
    if (!s) return 0;
    const v = parseFloat(String(s).replace(/,/g, "").trim());
    return isFinite(v) && v > 0 && v < 2000 ? v : 0;
  }

  function extractPrice(store, url) {
    // JSON-LD
    const scripts = document.querySelectorAll('script[type="application/ld+json"]');
    for (const s of scripts) {
      try {
        const data  = JSON.parse(s.textContent);
        const items = Array.isArray(data) ? data : [data];
        for (const item of items) {
          if (!item["@type"]?.toString().includes("Product")) continue;
          const offers = item.offers || item.Offers;
          if (!offers) continue;
          const list = Array.isArray(offers) ? offers : [offers];
          for (const o of list) {
            if ((o.availability || "").includes("OutOfStock")) continue;
            const cur = o.priceCurrency || "EUR";
            for (const f of ["price", "lowPrice", "salePrice"]) {
              const v = parseNum(o[f]);
              if (v > 0) return { price: v, currency: cur };
            }
          }
        }
      } catch (_) {}
    }

    // meta itemprop
    const meta    = document.querySelector('meta[itemprop="price"]');
    const metaCur = document.querySelector('meta[itemprop="priceCurrency"]');
    if (meta) {
      const c = meta.getAttribute("content") || "";
      if (!c.includes("{")) {
        const v = parseNum(c);
        if (v > 0) return { price: v, currency: metaCur?.getAttribute("content") || "EUR" };
      }
    }

    // Apollo State (Eneba)
    const apollo = document.getElementById("__APOLLO_STATE__");
    if (apollo) {
      try {
        const data = JSON.parse(apollo.textContent);
        for (const [key, val] of Object.entries(data)) {
          if (!key.startsWith("Product::")) continue;
          for (const f of ["lowestListingPrice", "cheapestPrice", "price"]) {
            if (!val[f]) continue;
            const pf = val[f];
            const v  = typeof pf === "object" ? parseNum(pf.amount ?? pf.value) : parseNum(pf);
            if (v > 0) return { price: v, currency: "EUR" };
          }
        }
      } catch (_) {}
    }

    return null;
  }
})();
