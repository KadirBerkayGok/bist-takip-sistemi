(() => {
  const themeKey = "bist-platform-theme";
  let theme = "dark";
  try { theme = localStorage.getItem(themeKey) || "dark"; } catch {}

  function setTheme(value) {
    document.documentElement.dataset.theme = value;
    document.querySelectorAll(".theme-toggle").forEach(button => {
      button.textContent = value === "dark" ? "☀" : "☾";
      button.title = value === "dark" ? "Açık temaya geç" : "Koyu temaya geç";
    });
  }

  function setMarketTab(name) {
    document.querySelectorAll("[data-market-tab]").forEach(button => {
      button.classList.toggle("active", button.dataset.marketTab === name);
    });
    document.querySelectorAll("[data-market-pane]").forEach(pane => {
      pane.classList.toggle("active", pane.dataset.marketPane === name);
    });
  }

  setTheme(theme);

  document.addEventListener("click", event => {
    const themeButton = event.target.closest(".theme-toggle");
    if (themeButton) {
      theme = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
      setTheme(theme);
      try { localStorage.setItem(themeKey, theme); } catch {}
    }

    const sidebar = document.getElementById("platformSidebar");
    const overlay = document.getElementById("sidebarOverlay");
    if (event.target.closest("#sidebarToggle")) {
      sidebar?.classList.toggle("is-open");
      overlay?.classList.toggle("is-open");
    }
    if (event.target.closest("#sidebarOverlay") || event.target.closest(".terminal-rail .rail-link")) {
      sidebar?.classList.remove("is-open");
      overlay?.classList.remove("is-open");
    }

    const tabButton = event.target.closest("[data-market-tab]");
    if (tabButton) setMarketTab(tabButton.dataset.marketTab);

    const tool = event.target.closest("[data-chart-tool]");
    if (tool) {
      const surface = document.querySelector(".chart-surface");
      const workspace = document.querySelector(".trade-workspace");
      const name = tool.dataset.chartTool;
      if (name === "crosshair") {
        surface?.classList.toggle("crosshair-on");
        tool.classList.toggle("active", surface?.classList.contains("crosshair-on"));
      }
      if (name === "grid") {
        surface?.classList.toggle("grid-off");
        tool.classList.toggle("active", !surface?.classList.contains("grid-off"));
      }
      if (name === "expand") {
        workspace?.classList.toggle("chart-expanded");
        tool.classList.toggle("active", workspace?.classList.contains("chart-expanded"));
      }
      if (name === "reset") {
        surface?.scrollTo({ left: 0, top: 0, behavior: "smooth" });
      }
    }
  });

  const search = document.getElementById("watchlistSearch");
  search?.addEventListener("input", () => {
    const query = search.value.trim().toLocaleUpperCase("tr-TR");
    document.querySelectorAll("[data-watch-symbol]").forEach(row => {
      const haystack = (row.dataset.watchSymbol || "").toLocaleUpperCase("tr-TR");
      row.hidden = query.length > 0 && !haystack.includes(query);
    });
  });

  const surface = document.querySelector(".chart-surface");
  const svg = surface?.querySelector("svg[data-terminal-chart]");
  const vertical = svg?.querySelector("[data-crosshair-x]");
  const horizontal = svg?.querySelector("[data-crosshair-y]");
  if (surface && svg && vertical && horizontal) {
    surface.classList.add("crosshair-on");
    surface.addEventListener("pointermove", event => {
      const matrix = svg.getScreenCTM();
      if (!matrix) return;
      const point = svg.createSVGPoint();
      point.x = event.clientX;
      point.y = event.clientY;
      const local = point.matrixTransform(matrix.inverse());
      const box = svg.viewBox.baseVal;
      const x = Math.max(box.x, Math.min(box.x + box.width, local.x));
      const y = Math.max(box.y, Math.min(box.y + box.height, local.y));
      vertical.setAttribute("x1", x);
      vertical.setAttribute("x2", x);
      horizontal.setAttribute("y1", y);
      horizontal.setAttribute("y2", y);
    });
  }
})();
