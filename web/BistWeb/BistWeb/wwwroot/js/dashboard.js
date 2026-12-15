(() => {
  const canvas = document.getElementById("marketChart");
  if (!canvas) return;

  const ctx = canvas.getContext("2d");
  const tooltip = document.getElementById("chartTooltip");
  const symbols = [...document.querySelectorAll(".chart-symbol")];
  const ranges = [...document.querySelectorAll("[data-range]")];
  let prices = [], symbol = "", range = 0, hover = -1;

  const money = n => new Intl.NumberFormat("tr-TR", {
    minimumFractionDigits: 2, maximumFractionDigits: 2
  }).format(n) + " ₺";

  function series() {
    return range ? prices.slice(-range) : prices;
  }

  function draw() {
    const bounds = canvas.getBoundingClientRect();
    if (!bounds.width || !bounds.height) return;
    const ratio = window.devicePixelRatio || 1;
    canvas.width = Math.round(bounds.width * ratio);
    canvas.height = Math.round(bounds.height * ratio);
    ctx.setTransform(ratio, 0, 0, ratio, 0, 0);

    const w = bounds.width, h = bounds.height;
    const pad = { l: 12, r: 65, t: 22, b: 28 };
    const data = series();
    ctx.clearRect(0, 0, w, h);

    if (data.length < 2) {
      ctx.fillStyle = "#94a3b8";
      ctx.font = "13px sans-serif";
      ctx.fillText("Grafik için yeterli fiyat geçmişi yok.", 22, h / 2);
      return;
    }

    const min0 = Math.min(...data), max0 = Math.max(...data);
    const margin = (max0 - min0 || 1) * .12;
    const min = min0 - margin, max = max0 + margin;
    const x = i => pad.l + i * (w - pad.l - pad.r) / (data.length - 1);
    const y = v => pad.t + (max - v) / (max - min) * (h - pad.t - pad.b);

    ctx.font = "11px sans-serif";
    ctx.textAlign = "left";
    for (let i = 0; i <= 4; i++) {
      const value = min + (max - min) * i / 4;
      const yy = y(value);
      ctx.strokeStyle = "rgba(125,145,175,.16)";
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(pad.l, yy);
      ctx.lineTo(w - pad.r + 5, yy);
      ctx.stroke();
      ctx.fillStyle = "#94a3b8";
      ctx.fillText(value.toFixed(2), w - pad.r + 12, yy + 4);
    }

    const up = data.at(-1) >= data[0];
    const color = up ? "#22c55e" : "#f87171";
    const gradient = ctx.createLinearGradient(0, pad.t, 0, h - pad.b);
    gradient.addColorStop(0, up ? "rgba(34,197,94,.28)" : "rgba(248,113,113,.25)");
    gradient.addColorStop(1, "rgba(34,197,94,0)");

    ctx.beginPath();
    data.forEach((v, i) => i ? ctx.lineTo(x(i), y(v)) : ctx.moveTo(x(i), y(v)));
    ctx.lineTo(x(data.length - 1), h - pad.b);
    ctx.lineTo(x(0), h - pad.b);
    ctx.closePath();
    ctx.fillStyle = gradient;
    ctx.fill();

    ctx.beginPath();
    data.forEach((v, i) => i ? ctx.lineTo(x(i), y(v)) : ctx.moveTo(x(i), y(v)));
    ctx.strokeStyle = color;
    ctx.lineWidth = 2.4;
    ctx.lineJoin = "round";
    ctx.stroke();

    if (hover >= 0 && hover < data.length) {
      const xx = x(hover), yy = y(data[hover]);
      ctx.strokeStyle = "#64748b";
      ctx.setLineDash([4, 4]);
      ctx.beginPath();
      ctx.moveTo(xx, pad.t);
      ctx.lineTo(xx, h - pad.b);
      ctx.stroke();
      ctx.setLineDash([]);
      ctx.beginPath();
      ctx.arc(xx, yy, 5, 0, Math.PI * 2);
      ctx.fillStyle = color;
      ctx.fill();
      ctx.strokeStyle = "#fff";
      ctx.lineWidth = 2;
      ctx.stroke();
    }
  }

  function update() {
    const data = series();
    document.getElementById("chartTitle").textContent =
      symbol ? symbol + " · Fiyat Grafiği" : "Hisse Performansı";
    document.getElementById("chartLastPrice").textContent =
      data.length ? money(data.at(-1)) : "—";

    const change = document.getElementById("chartChange");
    if (data.length > 1 && data[0] !== 0) {
      const pct = (data.at(-1) - data[0]) / data[0] * 100;
      change.textContent = (pct >= 0 ? "▲ +" : "▼ ") + pct.toFixed(2) + "%";
      change.className = "terminal-change " + (pct >= 0 ? "positive" : "negative");
    } else {
      change.textContent = "";
    }
    draw();
  }

  symbols.forEach(button => button.addEventListener("click", () => {
    symbols.forEach(b => b.classList.remove("active"));
    button.classList.add("active");
    symbol = button.dataset.symbol;
    try {
      prices = JSON.parse(button.dataset.prices).map(Number).filter(Number.isFinite);
    } catch { prices = []; }
    hover = -1;
    tooltip.hidden = true;
    update();
  }));

  ranges.forEach(button => button.addEventListener("click", () => {
    ranges.forEach(b => b.classList.remove("active"));
    button.classList.add("active");
    range = Number(button.dataset.range);
    hover = -1;
    tooltip.hidden = true;
    update();
  }));

  canvas.addEventListener("mousemove", event => {
    const data = series();
    if (data.length < 2) return;
    const rect = canvas.getBoundingClientRect();
    const usable = rect.width - 12 - 65;
    hover = Math.max(0, Math.min(data.length - 1,
      Math.round((event.clientX - rect.left - 12) / usable * (data.length - 1))));
    tooltip.textContent = symbol + " · " + money(data[hover]) +
      " · " + (hover + 1) + "/" + data.length;
    tooltip.hidden = false;
    tooltip.style.left = Math.min(rect.width - 165, Math.max(8, event.clientX - rect.left + 12)) + "px";
    tooltip.style.top = "20px";
    draw();
  });

  canvas.addEventListener("mouseleave", () => {
    hover = -1;
    tooltip.hidden = true;
    draw();
  });

  document.querySelectorAll("[data-movers]").forEach(button => {
    button.addEventListener("click", () => {
      document.querySelectorAll("[data-movers]").forEach(b =>
        b.classList.toggle("active", b === button));
      document.querySelectorAll("[data-movers-panel]").forEach(panel =>
        panel.hidden = panel.dataset.moversPanel !== button.dataset.movers);
    });
  });

  window.addEventListener("resize", draw);
  if (symbols.length) symbols[0].click();
  else update();
})();
