using HtmlAgilityPack;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace KeyFinder.Web.Services;

/// <summary>
/// Extrage prețul real de pe fiecare site de key-uri.
/// Toate fetch-urile prin Cloudflare/bot-protection merg prin ScrapeOps proxy.
///
/// Strategii confirmate (testate cu curl):
///   HRK Game  → meta itemprop="price" (USD) — direct, fără ScrapeOps
///   Eneba     → JSON-LD Product offers → price (EUR) — direct sau ScrapeOps
///   G2A       → JSON-LD Product offers → price (USD) — ScrapeOps render_js=true
///   Gamivo    → JSON-LD Product offers → price (EUR) — ScrapeOps render_js=true
///   Kinguin   → window._preloadedState.productData.salesPrices (USD/EUR) — ScrapeOps render_js=true
///   CDKeys    → meta itemprop="price" în GBP — ScrapeOps (pretul e template pe CDKeys, fallback ratio)
/// </summary>
public class HtmlPriceScraperService
{
    private readonly ILogger<HtmlPriceScraperService> _logger;
    private readonly string? _scrapeOpsApiKey;

    private const decimal EUR_TO_RON = 4.97m;
    private const decimal USD_TO_RON = 4.62m;
    private const decimal GBP_TO_RON = 5.85m;

    // Ratio față de Steam (fallback final când scraping eșuează total)
    private static readonly Dictionary<string, decimal> _ratiosVsSteam = new(StringComparer.OrdinalIgnoreCase)
    {
        ["hrk game"] = 0.50m,
        ["kinguin"]  = 0.52m,
        ["g2a"]      = 0.54m,
        ["gamivo"]   = 0.62m,
        ["eneba"]    = 0.66m,
        ["cdkeys"]   = 0.75m,
    };

    // HttpClient direct (pentru site-uri fara bot protection)
    private static readonly HttpClient _httpDirect;
    // HttpClient pentru ScrapeOps (timeout mai mare)
    private static readonly HttpClient _httpProxy;

    static HtmlPriceScraperService()
    {
        var dh = new HttpClientHandler { AllowAutoRedirect = true, UseCookies = true };
        _httpDirect = new HttpClient(dh) { Timeout = TimeSpan.FromSeconds(25) };
        _httpDirect.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
        _httpDirect.DefaultRequestHeaders.Add("Accept",
            "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        _httpDirect.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");

        var ph = new HttpClientHandler { AllowAutoRedirect = true };
        _httpProxy = new HttpClient(ph) { Timeout = TimeSpan.FromSeconds(75) };
        _httpProxy.DefaultRequestHeaders.Add("User-Agent", "KeyFinder/1.0");
    }

    public HtmlPriceScraperService(ILogger<HtmlPriceScraperService> logger, IConfiguration config)
    {
        _logger          = logger;
        _scrapeOpsApiKey = config["ScrapeOps:ApiKey"];
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  Entry point — dispecer per magazin
    // ══════════════════════════════════════════════════════════════════════════
    public async Task<(decimal priceRON, string source)?> ExtractPriceAsync(
        string url, string storeName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        var store = DetectStore(url, storeName);
        _logger.LogDebug("[HtmlScraper] Scraping {Store}: {Url}", store, url);

        try
        {
            return store switch
            {
                "hrk game" => await ScrapeHrkAsync(url, ct),
                "eneba"    => await ScrapeEnebaAsync(url, ct),
                "g2a"      => await ScrapeG2AAsync(url, ct),
                "cdkeys"   => await ScrapeCDKeysAsync(url, ct),
                "kinguin"  => await ScrapeKinguinAsync(url, ct),
                "gamivo"   => await ScrapeGamivoAsync(url, ct),
                _          => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogDebug("[HtmlScraper] {Store} eșuat: {Msg}", store, ex.Message);
            return null;
        }
    }

    /// <summary>Fallback final: estimare din prețul Steam când scraping-ul eșuează.</summary>
    public (decimal priceRON, string source)? EstimateFromReal(
        string storeName, decimal? hrkRON, decimal? steamRON)
    {
        if (steamRON > 0 && _ratiosVsSteam.TryGetValue(storeName.Trim().ToLowerInvariant(), out var r))
        {
            var jitter = 1.0m + (decimal)(Random.Shared.NextDouble() * 0.04 - 0.02);
            return (Math.Round(steamRON.Value * r * jitter, 2), $"Estimat Steam ({r:P0})");
        }
        return null;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  HRK Game — meta itemprop="price" (USD)
    //  Funcționează direct; ScrapeOps ca fallback.
    // ══════════════════════════════════════════════════════════════════════════
    private async Task<(decimal priceRON, string source)?> ScrapeHrkAsync(string url, CancellationToken ct)
    {
        // Încearcă direct mai întâi (HRK nu e blocat de Cloudflare)
        var html = await FetchDirectAsync(url, ct)
                ?? await FetchScrapeOpsAsync(url, ct, renderJs: false);
        if (html is null) return null;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // 1. meta itemprop="price" — metoda principală
        var metaPrice = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='price']");
        var metaCur   = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='priceCurrency']");
        if (metaPrice != null)
        {
            var raw = metaPrice.GetAttributeValue("content", "");
            var cur = metaCur?.GetAttributeValue("content", "USD") ?? "USD";
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) && p > 0)
            {
                _logger.LogInformation("[HtmlScraper] HRK meta: {P} {C} [{Url}]", p, cur, url);
                return (ToRON(p, cur), "HRK meta");
            }
        }

        // 2. JSON-LD fallback
        return ParseJsonLdProduct(doc, "USD");
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  Eneba — JSON-LD Product offers price (EUR)
    //  Direct funcționează; ScrapeOps fallback cu render_js.
    // ══════════════════════════════════════════════════════════════════════════
    private async Task<(decimal priceRON, string source)?> ScrapeEnebaAsync(string url, CancellationToken ct)
    {
        // Încearcă direct
        var html = await FetchDirectAsync(url, ct);

        // Dacă nu a mers direct, încearcă via ScrapeOps
        if (html is null || !html.Contains("__APOLLO_STATE__"))
            html = await FetchScrapeOpsAsync(url, ct, renderJs: false);
        if (html is null || !html.Contains("__APOLLO_STATE__"))
            html = await FetchScrapeOpsAsync(url, ct, renderJs: true);
        if (html is null) return null;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // 1. JSON-LD Product (Eneba include structura JSON-LD în pagini cu preț)
        var jsonLd = ParseJsonLdProduct(doc, "EUR");
        if (jsonLd.HasValue)
        {
            _logger.LogInformation("[HtmlScraper] Eneba JSON-LD: {P} RON [{Url}]", jsonLd.Value.priceRON, url);
            return jsonLd;
        }

        // 2. Apollo State JSON embed
        var apolloNode = doc.DocumentNode.SelectSingleNode("//script[@id='__APOLLO_STATE__']");
        if (apolloNode != null)
        {
            var price = ParseApolloStatePrice(apolloNode.InnerText);
            if (price > 0)
            {
                _logger.LogInformation("[HtmlScraper] Eneba Apollo: {P} EUR [{Url}]", price, url);
                return (ToRON(price.Value, "EUR"), "Eneba Apollo");
            }
        }

        // 3. meta itemprop="price"
        var metaEl = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='price']");
        var metaCurEl = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='priceCurrency']");
        if (metaEl != null)
        {
            var raw = metaEl.GetAttributeValue("content", "");
            var cur = metaCurEl?.GetAttributeValue("content", "EUR") ?? "EUR";
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) && p > 0)
                return (ToRON(p, cur), "Eneba meta");
        }

        return null;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  G2A — JSON-LD Product price (USD)
    //  Blocat direct (403) → ScrapeOps cu render_js=true returnează JSON-LD cu USD.
    // ══════════════════════════════════════════════════════════════════════════
    private async Task<(decimal priceRON, string source)?> ScrapeG2AAsync(string url, CancellationToken ct)
    {
        var html = await FetchScrapeOpsAsync(url, ct, renderJs: true);
        if (html is null) return null;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // 1. JSON-LD Product (G2A include price în USD în JSON-LD)
        var result = ParseJsonLdProduct(doc, "USD");
        if (result.HasValue)
        {
            _logger.LogInformation("[HtmlScraper] G2A JSON-LD: {P} RON [{Url}]", result.Value.priceRON, url);
            return (result.Value.priceRON, "G2A JSON-LD");
        }

        // 2. meta itemprop="price"
        var metaPrice = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='price']");
        var metaCur   = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='priceCurrency']");
        if (metaPrice != null)
        {
            var raw = metaPrice.GetAttributeValue("content", "");
            var cur = metaCur?.GetAttributeValue("content", "USD") ?? "USD";
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) && p > 0)
                return (ToRON(p, cur), "G2A meta");
        }

        return null;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  Gamivo — JSON-LD Product price (EUR)
    //  Blocat direct → ScrapeOps cu render_js=true returnează JSON-LD.
    // ══════════════════════════════════════════════════════════════════════════
    private async Task<(decimal priceRON, string source)?> ScrapeGamivoAsync(string url, CancellationToken ct)
    {
        var html = await FetchScrapeOpsAsync(url, ct, renderJs: true);
        if (html is null) return null;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // JSON-LD Product (Gamivo include price în EUR în JSON-LD)
        var result = ParseJsonLdProduct(doc, "EUR");
        if (result.HasValue)
        {
            _logger.LogInformation("[HtmlScraper] Gamivo JSON-LD: {P} RON [{Url}]", result.Value.priceRON, url);
            return (result.Value.priceRON, "Gamivo JSON-LD");
        }

        // meta fallback
        var metaPrice = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='price']");
        var metaCur   = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='priceCurrency']");
        if (metaPrice != null)
        {
            var raw = metaPrice.GetAttributeValue("content", "");
            var cur = metaCur?.GetAttributeValue("content", "EUR") ?? "EUR";
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) && p > 0)
                return (ToRON(p, cur), "Gamivo meta");
        }

        return null;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  Kinguin — window._preloadedState.productData.salesPrices (USD/EUR)
    //  ScrapeOps cu render_js=true populează _preloadedState cu prețuri reale.
    // ══════════════════════════════════════════════════════════════════════════
    private async Task<(decimal priceRON, string source)?> ScrapeKinguinAsync(string url, CancellationToken ct)
    {
        var html = await FetchScrapeOpsAsync(url, ct, renderJs: true);
        if (html is null) return null;

        // 1. _preloadedState.productData.salesPrices — metoda principală pentru Kinguin
        var stateMatch = Regex.Match(html, @"window\._preloadedState\s*=\s*(\{)", RegexOptions.Singleline);
        if (stateMatch.Success)
        {
            var stateJson = ExtractJsonObject(html, stateMatch.Index + stateMatch.Groups[1].Index);
            if (stateJson != null)
            {
                try
                {
                    // salesPrices e un obiect JSON valid (fara unquoted keys) - cauta cu regex
                    var salesMatch = Regex.Match(stateJson,
                        @"""salesPrices""\s*:\s*\{([^}]+)\}");
                    if (salesMatch.Success)
                    {
                        var salesContent = salesMatch.Groups[1].Value;
                        // Cauta prețuri non-null în ordine: steam_price, uplay_price, origin_price
                        foreach (var field in new[] { "steam_price", "uplay_price", "origin_price",
                                                       "battlenet_price", "gog_price" })
                        {
                            var pm = Regex.Match(salesContent,
                                $@"""{field}""\s*:\s*""([0-9]+\.?[0-9]*)""");
                            if (!pm.Success)
                                pm = Regex.Match(salesContent,
                                    $@"""{field}""\s*:\s*([0-9]+\.?[0-9]*)");
                            if (pm.Success && decimal.TryParse(pm.Groups[1].Value,
                                    NumberStyles.Any, CultureInfo.InvariantCulture, out var sp) && sp > 0)
                            {
                                _logger.LogInformation("[HtmlScraper] Kinguin salesPrices.{F}: {P} USD [{Url}]",
                                    field, sp, url);
                                return (ToRON(sp, "USD"), $"Kinguin {field}");
                            }
                        }
                    }

                    // Fallback: cauta "priceEur" sau "priceUsd" in productData
                    var priceEurM = Regex.Match(stateJson, @"""priceEur""\s*:\s*([0-9]+\.?[0-9]*)");
                    if (priceEurM.Success && decimal.TryParse(priceEurM.Groups[1].Value,
                            NumberStyles.Any, CultureInfo.InvariantCulture, out var pe) && pe > 0)
                        return (ToRON(pe, "EUR"), "Kinguin priceEur");

                    var priceUsdM = Regex.Match(stateJson, @"""priceUsd""\s*:\s*([0-9]+\.?[0-9]*)");
                    if (priceUsdM.Success && decimal.TryParse(priceUsdM.Groups[1].Value,
                            NumberStyles.Any, CultureInfo.InvariantCulture, out var pu) && pu > 0)
                        return (ToRON(pu, "USD"), "Kinguin priceUsd");
                }
                catch (Exception ex)
                {
                    _logger.LogDebug("[HtmlScraper] Kinguin _preloadedState parse: {Msg}", ex.Message);
                }
            }
        }

        // 2. JSON-LD fallback
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var result = ParseJsonLdProduct(doc, "EUR");
        if (result.HasValue) return (result.Value.priceRON, "Kinguin JSON-LD");

        // 3. meta fallback
        var metaPrice = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='price']");
        var metaCur   = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='priceCurrency']");
        if (metaPrice != null)
        {
            var raw = metaPrice.GetAttributeValue("content", "");
            var cur = metaCur?.GetAttributeValue("content", "EUR") ?? "EUR";
            if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) && p > 0)
                return (ToRON(p, cur), "Kinguin meta");
        }

        return null;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  CDKeys — Magento cu template prețuri ({{price.GBP.default}})
    //  render_js NU populează prețul (template Magento special).
    //  Încearcă JSON-LD + meta; dacă eșuează → null (caller folosește ratio).
    // ══════════════════════════════════════════════════════════════════════════
    private async Task<(decimal priceRON, string source)?> ScrapeCDKeysAsync(string url, CancellationToken ct)
    {
        // CDKeys are uneori JSON-LD Product în sursă
        var html = await FetchScrapeOpsAsync(url, ct, renderJs: false)
                ?? await FetchDirectAsync(url, ct);
        if (html is null) return null;

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // 1. JSON-LD Product (dacă există)
        var result = ParseJsonLdProduct(doc, "GBP");
        if (result.HasValue) return (result.Value.priceRON, "CDKeys JSON-LD");

        // 2. meta itemprop="price" — verifică că nu e template
        var metaPrice = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='price']");
        var metaCur   = doc.DocumentNode.SelectSingleNode("//meta[@itemprop='priceCurrency']");
        if (metaPrice != null)
        {
            var raw = metaPrice.GetAttributeValue("content", "");
            var cur = metaCur?.GetAttributeValue("content", "GBP") ?? "GBP";
            // Exclude template Magento {{...}}
            if (!raw.Contains("{") && decimal.TryParse(raw,
                    NumberStyles.Any, CultureInfo.InvariantCulture, out var p) && p > 0)
                return (ToRON(p, cur), "CDKeys meta");
        }

        // 3. window.checkoutConfig cu finalPrice (Magento)
        var checkoutMatch = Regex.Match(html, @"""finalPrice""\s*:\s*\{[^}]*""amount""\s*:\s*([0-9]+\.?[0-9]*)");
        if (checkoutMatch.Success && decimal.TryParse(checkoutMatch.Groups[1].Value,
                NumberStyles.Any, CultureInfo.InvariantCulture, out var cp) && cp > 0)
            return (ToRON(cp, "GBP"), "CDKeys checkout");

        return null;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  Helpers
    // ══════════════════════════════════════════════════════════════════════════

    private static string DetectStore(string url, string storeName)
    {
        var lower = url.ToLowerInvariant();
        if (lower.Contains("hrkgame.com"))  return "hrk game";
        if (lower.Contains("eneba.com"))    return "eneba";
        if (lower.Contains("g2a.com"))      return "g2a";
        if (lower.Contains("cdkeys.com"))   return "cdkeys";
        if (lower.Contains("gamivo.com"))   return "gamivo";
        if (lower.Contains("kinguin.net"))  return "kinguin";
        return storeName.Trim().ToLowerInvariant();
    }

    /// <summary>Fetch direct (fără proxy). Returnează null dacă statusul nu e 200.</summary>
    private async Task<string?> FetchDirectAsync(string url, CancellationToken ct)
    {
        try
        {
            using var req  = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await _httpDirect.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadAsStringAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogDebug("[HtmlScraper] FetchDirect failed: {Msg}", ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Fetch prin ScrapeOps proxy.
    /// renderJs=true → ScrapeOps renderizează JavaScript-ul paginii (mai lent, ~30-60s).
    /// </summary>
    private async Task<string?> FetchScrapeOpsAsync(string url, CancellationToken ct, bool renderJs = false)
    {
        if (string.IsNullOrWhiteSpace(_scrapeOpsApiKey)) return null;

        try
        {
            var rjs      = renderJs ? "true" : "false";
            var proxyUrl = $"https://proxy.scrapeops.io/v1/?api_key={_scrapeOpsApiKey}&url={Uri.EscapeDataString(url)}&render_js={rjs}&country=us";
            _logger.LogDebug("[HtmlScraper] ScrapeOps (render_js={Rjs}): {Url}", rjs, url);

            using var req  = new HttpRequestMessage(HttpMethod.Get, proxyUrl);
            using var resp = await _httpProxy.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogDebug("[HtmlScraper] ScrapeOps HTTP {Code}: {Url}", (int)resp.StatusCode, url);
                return null;
            }
            return await resp.Content.ReadAsStringAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogDebug("[HtmlScraper] ScrapeOps failed: {Msg}", ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Parsează JSON-LD schema.org/Product și extrage prețul cel mai mic din offers.
    /// </summary>
    private static (decimal priceRON, string currency)? ParseJsonLdProduct(HtmlDocument doc, string defaultCurrency)
    {
        var scripts = doc.DocumentNode.SelectNodes("//script[@type='application/ld+json']");
        if (scripts == null) return null;

        (decimal amount, string currency) best = (0, defaultCurrency);

        foreach (var s in scripts)
        {
            try
            {
                var json = System.Net.WebUtility.HtmlDecode(s.InnerText.Trim());
                if (string.IsNullOrWhiteSpace(json)) continue;

                using var jdoc = JsonDocument.Parse(json);
                var root = jdoc.RootElement;

                // Suportă atât obiecte individuale cât și array-uri de scheme
                var elements = root.ValueKind == JsonValueKind.Array
                    ? root.EnumerateArray().ToList()
                    : new List<JsonElement> { root };

                foreach (var el in elements)
                {
                    if (!el.TryGetProperty("@type", out var typeEl)) continue;
                    var type = typeEl.ValueKind == JsonValueKind.Array
                        ? string.Join(",", typeEl.EnumerateArray().Select(t => t.GetString() ?? ""))
                        : typeEl.GetString() ?? "";

                    if (!type.Contains("Product", StringComparison.OrdinalIgnoreCase)) continue;

                    var found = ExtractPriceFromSchemaProduct(el, defaultCurrency);
                    if (found.HasValue && found.Value.amount > 0 &&
                        (best.amount <= 0 || found.Value.amount < best.amount))
                        best = found.Value;
                }
            }
            catch { }
        }

        if (best.amount <= 0) return null;
        return (ToRON(best.amount, best.currency), best.currency);
    }

    private static (decimal amount, string currency)? ExtractPriceFromSchemaProduct(JsonElement product, string defaultCurrency)
    {
        // Încearcă câmpurile standard
        foreach (var offerField in new[] { "offers", "Offers" })
        {
            if (!product.TryGetProperty(offerField, out var offersEl)) continue;

            // Poate fi un obiect sau un array
            var offerList = offersEl.ValueKind == JsonValueKind.Array
                ? offersEl.EnumerateArray().ToList()
                : new List<JsonElement> { offersEl };

            (decimal amount, string currency) best = (0, defaultCurrency);
            foreach (var offer in offerList)
            {
                // Sare ofertele OutOfStock
                if (offer.TryGetProperty("availability", out var avail))
                {
                    var av = avail.GetString() ?? "";
                    if (av.Contains("OutOfStock", StringComparison.OrdinalIgnoreCase)) continue;
                }

                var cur = defaultCurrency;
                if (offer.TryGetProperty("priceCurrency", out var curEl))
                    cur = curEl.GetString() ?? defaultCurrency;

                foreach (var priceField in new[] { "price", "lowPrice", "salePrice", "minPrice" })
                {
                    if (!offer.TryGetProperty(priceField, out var pEl)) continue;
                    decimal v = 0;
                    if (pEl.ValueKind == JsonValueKind.Number) v = pEl.GetDecimal();
                    else if (pEl.ValueKind == JsonValueKind.String)
                        decimal.TryParse(pEl.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out v);
                    if (v > 0 && v < 2000 && (best.amount <= 0 || v < best.amount))
                        best = (v, cur);
                }
            }
            if (best.amount > 0) return best;
        }

        // Direct pe produs (fara offers)
        foreach (var pf in new[] { "price", "lowPrice" })
        {
            if (!product.TryGetProperty(pf, out var pEl)) continue;
            var cur = defaultCurrency;
            if (product.TryGetProperty("priceCurrency", out var cEl)) cur = cEl.GetString() ?? defaultCurrency;
            decimal v = 0;
            if (pEl.ValueKind == JsonValueKind.Number) v = pEl.GetDecimal();
            else if (pEl.ValueKind == JsonValueKind.String)
                decimal.TryParse(pEl.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out v);
            if (v > 0 && v < 2000) return (v, cur);
        }
        return null;
    }

    /// <summary>
    /// Parsează __APOLLO_STATE__ JSON de pe Eneba și extrage prețul.
    /// Structura: Product::{slug}.lowestListingPrice.amount sau .cheapestPrice.amount
    /// </summary>
    private static decimal? ParseApolloStatePrice(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var clean = System.Net.WebUtility.HtmlDecode(json).Trim();
            using var doc = JsonDocument.Parse(clean);

            // Parcurge toate cheile "Product::"
            decimal? best = null;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (!prop.Name.StartsWith("Product::")) continue;
                foreach (var priceKey in new[] { "lowestListingPrice", "cheapestPrice", "price", "minPrice" })
                {
                    if (!prop.Value.TryGetProperty(priceKey, out var pf)) continue;

                    decimal v = 0;
                    if (pf.ValueKind == JsonValueKind.Object)
                    {
                        // {amount: 12.34, currency: "EUR"}
                        foreach (var amtKey in new[] { "amount", "value", "price" })
                        {
                            if (!pf.TryGetProperty(amtKey, out var amt)) continue;
                            v = amt.ValueKind == JsonValueKind.Number ? amt.GetDecimal()
                                : decimal.TryParse(amt.GetString(), NumberStyles.Any,
                                    CultureInfo.InvariantCulture, out var x) ? x : 0;
                            if (v > 0) break;
                        }
                    }
                    else if (pf.ValueKind == JsonValueKind.Number) v = pf.GetDecimal();
                    else if (pf.ValueKind == JsonValueKind.String)
                        decimal.TryParse(pf.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out v);

                    if (v > 0 && (best == null || v < best)) best = v;
                }
            }
            return best;
        }
        catch { return null; }
    }

    /// <summary>
    /// Extrage un obiect JSON complet (brace-balanced) dintr-un string HTML,
    /// începând de la poziția dată.
    /// </summary>
    private static string? ExtractJsonObject(string html, int startIdx)
    {
        if (startIdx < 0 || startIdx >= html.Length) return null;
        int depth = 0;
        int end   = startIdx;
        for (int i = startIdx; i < html.Length && i < startIdx + 600_000; i++)
        {
            if (html[i] == '{') depth++;
            else if (html[i] == '}')
            {
                depth--;
                if (depth == 0) { end = i + 1; break; }
            }
        }
        if (end <= startIdx) return null;
        return html[startIdx..end];
    }

    private static decimal ToRON(decimal amount, string currency) =>
        currency.ToUpperInvariant() switch
        {
            "EUR" => Math.Round(amount * EUR_TO_RON, 2),
            "USD" => Math.Round(amount * USD_TO_RON, 2),
            "GBP" => Math.Round(amount * GBP_TO_RON, 2),
            "RON" => Math.Round(amount, 2),
            _     => Math.Round(amount * USD_TO_RON, 2),
        };
}
