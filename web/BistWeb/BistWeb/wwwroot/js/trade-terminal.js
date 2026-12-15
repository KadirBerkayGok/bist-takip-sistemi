(() => {
  const form = document.getElementById("paperTradeForm");
  if (!form) return;

  const endpoint = form.dataset.terminalEndpoint;
  const chartBaseUrl = form.dataset.chartUrl;
  const hasUsers = form.dataset.hasUsers === "1";
  const stock = document.getElementById("paperStock");
  const user = document.getElementById("paperUser");
  const quantity = document.getElementById("paperQuantity");
  const priceInput = document.getElementById("paperPrice");
  const risk = document.getElementById("paperRisk");
  const stop = document.getElementById("paperStop");
  const target = document.getElementById("paperTarget");
  const submit = document.getElementById("paperSubmit");
  const submitText = document.getElementById("paperSubmitText");
  const svg = document.getElementById("paperChart");
  const loading = document.getElementById("paperChartLoading");
  const tl = new Intl.NumberFormat("tr-TR", { style: "currency", currency: "TRY", maximumFractionDigits: 2 });
  const number = new Intl.NumberFormat("tr-TR", { maximumFractionDigits: 2 });
  const compact = new Intl.NumberFormat("tr-TR", { notation: "compact", maximumFractionDigits: 1 });
  const ns = "http://www.w3.org/2000/svg";
  let market = null;
  let period = 126;
  let requestNo = 0;

  const byId = id => document.getElementById(id);
  const setText = (id, value) => { const el = byId(id); if (el) el.textContent = value; };
  const priceText = value => value == null ? "—" : tl.format(Number(value));
  const valueText = value => value == null ? "—" : number.format(Number(value));

  function svgNode(name, attributes = {}, text = null) {
    const node = document.createElementNS(ns, name);
    Object.entries(attributes).forEach(([key, value]) => node.setAttribute(key, String(value)));
    if (text != null) node.textContent = text;
    return node;
  }

  function linePath(points, key, x, y) {
    let path = "";
    let active = false;
    points.forEach((point, index) => {
      const value = point[key];
      if (value == null) { active = false; return; }
      path += (active ? " L" : "M") + " " + x(index).toFixed(2) + " " + y(Number(value)).toFixed(2);
      active = true;
    });
    return path;
  }

  function drawChart() {
    if (!market?.seri?.length) {
      svg.replaceChildren(svgNode("text", { x: 480, y: 260, "text-anchor": "middle", class: "paper-empty-text" }, "Fiyat verisi bulunamadı"));
      return;
    }

    const points = market.seri.slice(-period);
    const width = 960;
    const left = 58;
    const right = 62;
    const top = 28;
    const priceBottom = 382;
    const volumeTop = 412;
    const volumeBottom = 482;
    const chartWidth = width - left - right;
    const values = [];
    points.forEach(point => {
      ["yuksek", "dusuk", "sma20", "sma50", "bollingerUst", "bollingerAlt"].forEach(key => {
        if (point[key] != null) values.push(Number(point[key]));
      });
    });
    if (!values.length) return;
    let min = Math.min(...values);
    let max = Math.max(...values);
    const pad = Math.max((max - min) * 0.07, max * 0.005);
    min -= pad;
    max += pad;
    const maxVolume = Math.max(...points.map(point => Number(point.hacim || 0)), 1);
    const step = chartWidth / Math.max(points.length, 1);
    const candleWidth = Math.max(1.3, Math.min(8, step * 0.6));
    const x = index => left + step * (index + 0.5);
    const y = value => top + (max - value) * (priceBottom - top) / (max - min);
    const volumeY = value => volumeBottom - value / maxVolume * (volumeBottom - volumeTop);
    const nodes = [];

    const background = svgNode("g", { class: "paper-grid-lines" });
    for (let i = 0; i <= 5; i++) {
      const py = top + (priceBottom - top) * i / 5;
      const value = max - (max - min) * i / 5;
      background.append(
        svgNode("line", { x1: left, x2: width - right, y1: py, y2: py }),
        svgNode("text", { x: width - right + 8, y: py + 4 }, number.format(value))
      );
    }
    for (let i = 0; i <= 6; i++) {
      const px = left + chartWidth * i / 6;
      background.appendChild(svgNode("line", { x1: px, x2: px, y1: top, y2: volumeBottom }));
    }
    background.appendChild(svgNode("line", { x1: left, x2: width - right, y1: volumeTop, y2: volumeTop }));
    nodes.push(background);

    const upper = [];
    const lower = [];
    points.forEach((point, index) => {
      if (point.bollingerUst != null && point.bollingerAlt != null) {
        upper.push(x(index) + "," + y(Number(point.bollingerUst)));
        lower.unshift(x(index) + "," + y(Number(point.bollingerAlt)));
      }
    });
    if (upper.length > 1) {
      nodes.push(svgNode("polygon", { points: [...upper, ...lower].join(" "), class: "paper-band-fill" }));
    }

    const candles = svgNode("g", { class: "paper-candles" });
    points.forEach((point, index) => {
      const open = Number(point.acilis ?? point.kapanis);
      const close = Number(point.kapanis);
      const high = Number(point.yuksek ?? close);
      const low = Number(point.dusuk ?? close);
      const rising = close >= open;
      const color = rising ? "#21c77a" : "#f04f64";
      const cx = x(index);
      const bodyTop = Math.min(y(open), y(close));
      const bodyHeight = Math.max(1.5, Math.abs(y(open) - y(close)));
      const group = svgNode("g");
      group.append(
        svgNode("line", { x1: cx, x2: cx, y1: y(high), y2: y(low), stroke: color, "stroke-width": 1.05 }),
        svgNode("rect", { x: cx - candleWidth / 2, y: bodyTop, width: candleWidth, height: bodyHeight, fill: color, rx: 0.5 })
      );
      group.appendChild(svgNode("title", {}, point.tarih + " · A " + number.format(open) + " · Y " + number.format(high) + " · D " + number.format(low) + " · K " + number.format(close)));
      candles.appendChild(group);

      const vy = volumeY(Number(point.hacim || 0));
      candles.appendChild(svgNode("rect", {
        x: cx - candleWidth / 2,
        y: vy,
        width: candleWidth,
        height: Math.max(1, volumeBottom - vy),
        fill: color,
        opacity: 0.55,
      }));
    });
    nodes.push(candles);

    [
      ["bollingerUst", "paper-line-band"],
      ["bollingerAlt", "paper-line-band"],
      ["sma20", "paper-line-sma20"],
      ["sma50", "paper-line-sma50"],
    ].forEach(([key, className]) => {
      const d = linePath(points, key, x, y);
      if (d) nodes.push(svgNode("path", { d, class: className }));
    });

    const last = points.at(-1);
    if (last) {
      const lastY = y(Number(last.kapanis));
      nodes.push(
        svgNode("line", { x1: left, x2: width - right, y1: lastY, y2: lastY, class: "paper-last-line" }),
        svgNode("rect", { x: width - right + 2, y: lastY - 11, width: 57, height: 22, rx: 2, class: "paper-last-label" }),
        svgNode("text", { x: width - right + 30, y: lastY + 4, "text-anchor": "middle", class: "paper-last-text" }, number.format(last.kapanis))
      );
    }

    const axis = svgNode("g", { class: "paper-date-axis" });
    for (let i = 0; i <= 6; i++) {
      const index = Math.min(points.length - 1, Math.round((points.length - 1) * i / 6));
      const date = points[index]?.tarih?.slice(5).split("-").reverse().join("/");
      axis.appendChild(svgNode("text", { x: x(index), y: 510, "text-anchor": i === 0 ? "start" : i === 6 ? "end" : "middle" }, date || ""));
    }
    axis.appendChild(svgNode("text", { x: left + 5, y: volumeTop + 13 }, "HACİM"));
    nodes.push(axis);
    svg.replaceChildren(...nodes);
  }

  function updateTable(rows) {
    const body = byId("paperPriceRows");
    body.replaceChildren();
    (rows || []).forEach(row => {
      const tr = document.createElement("tr");
      const values = [
        row.tarih,
        valueText(row.acilis),
        valueText(row.yuksek),
        valueText(row.dusuk),
        valueText(row.kapanis),
        row.hacim == null ? "—" : compact.format(row.hacim),
      ];
      values.forEach((value, index) => {
        const td = document.createElement("td");
        td.textContent = value;
        if (index === 4 && row.acilis != null) td.className = Number(row.kapanis) >= Number(row.acilis) ? "paper-up" : "paper-down";
        tr.appendChild(td);
      });
      body.appendChild(tr);
    });
    if (!body.children.length) {
      const tr = document.createElement("tr");
      const td = document.createElement("td");
      td.colSpan = 6;
      td.textContent = "Fiyat kaydı bulunamadı.";
      tr.appendChild(td);
      body.appendChild(tr);
    }
  }

  function applyRiskDefaults() {
    if (!market?.sonFiyat) return;
    const value = Number(risk.value || 2);
    const sell = byId("turSatis")?.checked;
    const price = Number(market.sonFiyat);
    stop.value = (price * (sell ? 1 + value / 100 : 1 - value / 100)).toFixed(2);
    target.value = (price * (sell ? 1 - value * 2 / 100 : 1 + value * 2 / 100)).toFixed(2);
    setText("paperRiskLabel", (value <= 1 ? "Düşük" : value <= 3 ? "Orta" : "Yüksek") + " · %" + value);
  }

  function evaluatePlan() {
    if (!market) return;
    const price = Number(market.sonFiyat || 0);
    const lots = Math.max(0, Number(quantity.value || 0));
    const total = price * lots;
    const sell = byId("turSatis")?.checked;
    const stopValue = Number(stop.value || 0);
    const targetValue = Number(target.value || 0);
    let score = Number(market.puan || 50);
    let planNote = market.aciklama || "";
    let invalid = false;
    let reason = "";

    if (!sell && stopValue > 0 && targetValue > price && stopValue < price) {
      const ratio = (targetValue - price) / Math.max(price - stopValue, 0.0001);
      if (ratio >= 2) { score += 10; planNote += " · risk/getiri güçlü"; }
      else if (ratio < 1) { score -= 10; planNote += " · risk/getiri zayıf"; }
    }
    if (sell) score = 100 - score;
    score = Math.max(0, Math.min(100, score));

    if (!hasUsers || Number(user.value || 0) <= 0) {
      invalid = true;
      reason = "İşlem için müşteri hesabı seçin.";
    } else if (lots < 1) {
      invalid = true;
      reason = "Lot miktarı en az 1 olmalı.";
    } else if (!sell && market.bakiye != null && total > Number(market.bakiye)) {
      invalid = true;
      reason = "Bu işlem için nakit bakiye yetersiz.";
    } else if (sell && lots > Number(market.eldeki || 0)) {
      invalid = true;
      reason = "Satış miktarı eldeki lottan fazla.";
    }

    setText("paperTotal", total > 0 ? tl.format(total) : "—");
    setText("paperSubmitText", sell ? "Sanal satış emrini gerçekleştir" : "Sanal alış emrini gerçekleştir");
    const title = invalid ? "İşlem koşulu eksik" : score >= 65 ? (sell ? "Satış için uygun" : "Alış için olumlu") : score <= 35 ? "Temkinli ol" : "Nötr / izlenebilir";
    setText("paperDecisionTitle", title);
    setText("paperDecisionText", invalid ? reason : planNote);
    byId("paperScoreBar").style.width = score + "%";
    byId("paperDecision").dataset.level = invalid ? "invalid" : score >= 65 ? "positive" : score <= 35 ? "negative" : "neutral";
    submit.disabled = invalid;
  }

  function updateMarketUi() {
    const change = market.degisimYuzde == null ? null : Number(market.degisimYuzde);
    setText("paperHeaderSymbol", market.sembol);
    setText("paperHeaderPrice", priceText(market.sonFiyat));
    setText("paperHeaderChange", change == null ? "—" : (change > 0 ? "+" : "") + number.format(change) + "%");
    byId("paperHeaderChange").className = change > 0 ? "paper-up" : change < 0 ? "paper-down" : "";
    setText("paperCompany", market.sembol + " · " + market.sirketAdi);
    setText("paperMeta", market.sektorAdi + " · BIST · Günlük");
    setText("paperSma20", valueText(market.sma20));
    setText("paperSma50", valueText(market.sma50));
    setText("paperRsi", valueText(market.rsi14 ?? market.rsI14));
    setText("paperTrend", market.trend || "—");
    setText("paperSignal", market.sonSinyal || "—");
    setText("paperMarketPrice", priceText(market.sonFiyat));
    setText("paperCash", market.bakiye == null ? "Müşteri seçin" : priceText(market.bakiye));
    setText("paperHolding", (market.eldeki || 0) + " lot");
    priceInput.value = market.sonFiyat || 0;
    byId("paperFullChart").href = chartBaseUrl + "/" + market.hisseId;
    document.querySelectorAll("[data-paper-stock]").forEach(button => {
      button.classList.toggle("active", button.dataset.paperStock === String(market.hisseId));
    });
    applyRiskDefaults();
    drawChart();
    updateTable(market.sonGunler);
    evaluatePlan();
  }

  async function loadMarket() {
    const hisseId = Number(stock.value || 0);
    if (!hisseId) return;
    const currentRequest = ++requestNo;
    loading.hidden = false;
    try {
      const url = new URL(endpoint, window.location.origin);
      url.searchParams.set("hisseId", String(hisseId));
      if (Number(user.value || 0) > 0) url.searchParams.set("kullaniciId", user.value);
      const response = await fetch(url, { cache: "no-store", headers: { Accept: "application/json" } });
      if (!response.ok) throw new Error("HTTP " + response.status);
      const data = await response.json();
      if (currentRequest !== requestNo) return;
      data.sma20 = data.sma20 ?? data.smA20;
      data.sma50 = data.sma50 ?? data.smA50;
      data.rsi14 = data.rsi14 ?? data.rsI14;
      data.seri = (data.seri || []).map(point => ({
        ...point,
        sma20: point.sma20 ?? point.smA20,
        sma50: point.sma50 ?? point.smA50,
      }));
      market = data;
      updateMarketUi();
    } catch {
      setText("paperDecisionTitle", "Veri yüklenemedi");
      setText("paperDecisionText", "Piyasa verisi alınamadı. Sayfayı yenileyip tekrar deneyin.");
      submit.disabled = true;
    } finally {
      if (currentRequest === requestNo) loading.hidden = true;
    }
  }

  document.querySelectorAll("[data-paper-stock]").forEach(button => {
    button.addEventListener("click", () => {
      stock.value = button.dataset.paperStock;
      loadMarket();
    });
  });
  byId("paperStockSearch")?.addEventListener("input", event => {
    const query = event.target.value.trim().toLocaleUpperCase("tr-TR");
    document.querySelectorAll("[data-paper-search]").forEach(button => {
      button.hidden = query && !button.dataset.paperSearch.toLocaleUpperCase("tr-TR").includes(query);
    });
  });
  document.querySelectorAll("[data-paper-period]").forEach(button => {
    button.addEventListener("click", () => {
      period = Number(button.dataset.paperPeriod);
      document.querySelectorAll("[data-paper-period]").forEach(item => item.classList.toggle("active", item === button));
      drawChart();
    });
  });
  stock.addEventListener("change", loadMarket);
  user.addEventListener("change", loadMarket);
  quantity.addEventListener("input", evaluatePlan);
  stop.addEventListener("input", evaluatePlan);
  target.addEventListener("input", evaluatePlan);
  risk.addEventListener("input", () => { applyRiskDefaults(); evaluatePlan(); });
  document.querySelectorAll('input[name="IslemTuru"]').forEach(input => {
    input.addEventListener("change", () => { applyRiskDefaults(); evaluatePlan(); });
  });
  form.addEventListener("submit", event => {
    evaluatePlan();
    if (submit.disabled) event.preventDefault();
  });

  if (!stock.value || stock.value === "0") {
    const first = document.querySelector("[data-paper-stock]");
    if (first) stock.value = first.dataset.paperStock;
  }
  loadMarket();
})();
