// Sidebar mobile toggle
const menuButton = document.getElementById("menuButton");
const sidebar = document.getElementById("sidebar");

if (menuButton && sidebar) {
    menuButton.addEventListener("click", () => {
        sidebar.classList.toggle("show");
    });
}

// Theme switcher (Light / Dark) persisted in localStorage
(() => {
    const root = document.documentElement;
    const savedTheme = localStorage.getItem("mdms-theme") || "light";
    root.setAttribute("data-theme", savedTheme);

    const toggleBtn = document.getElementById("themeToggle");
    const updateIcon = (theme) => {
        if (toggleBtn) {
            toggleBtn.textContent = theme === "dark" ? "☀" : "☾";
            toggleBtn.title = theme === "dark" ? "Switch to Light Mode" : "Switch to Dark Mode";
        }
    };
    updateIcon(savedTheme);

    const applyChartTheme = (theme) => {
        if (typeof Chart === "undefined") return;
        const isDark = theme === "dark";
        const tickColor = isDark ? "#cbd5e1" : "#475569";
        const gridColor = isDark ? "rgba(148, 163, 184, 0.16)" : "rgba(15, 23, 42, 0.08)";

        Chart.defaults.color = tickColor;
        Chart.defaults.borderColor = gridColor;
        if (Chart.defaults.plugins && Chart.defaults.plugins.legend && Chart.defaults.plugins.legend.labels) {
            Chart.defaults.plugins.legend.labels.color = tickColor;
        }

        if (Chart.instances) {
            Object.values(Chart.instances).forEach((chart) => {
                if (chart.options?.plugins?.legend?.labels) {
                    chart.options.plugins.legend.labels.color = tickColor;
                }
                if (chart.options?.scales) {
                    Object.values(chart.options.scales).forEach((scale) => {
                        if (scale.ticks) scale.ticks.color = tickColor;
                        if (scale.grid) scale.grid.color = gridColor;
                    });
                }
                chart.update();
            });
        }
    };

    if (toggleBtn) {
        toggleBtn.addEventListener("click", () => {
            const next = root.getAttribute("data-theme") === "dark" ? "light" : "dark";
            root.setAttribute("data-theme", next);
            localStorage.setItem("mdms-theme", next);
            updateIcon(next);
            applyChartTheme(next);
        });
    }

    window.addEventListener("DOMContentLoaded", () => {
        applyChartTheme(root.getAttribute("data-theme") || "light");
    });
})();

// Auto-highlight active sidebar link
(() => {
    const currentPath = window.location.pathname.toLowerCase();
    document.querySelectorAll(".sidebar-link").forEach((link) => {
        const href = (link.getAttribute("href") || "").toLowerCase();
        if (href && (currentPath === href || (href !== "/" && currentPath.startsWith(href)))) {
            link.classList.add("active");
        }
    });
})();

// Smooth count-up animation for numeric stat values
(() => {
    const animateValue = (el) => {
        const raw = el.textContent.trim();
        const match = raw.match(/^([^\d\-]*)([\d,]+(?:\.\d+)?)(.*)$/);
        if (!match || raw.includes("/")) return;

        const prefix = match[1];
        const numStr = match[2].replace(/,/g, "");
        const suffix = match[3];
        const target = parseFloat(numStr);
        if (Number.isNaN(target) || target === 0) return;

        const decimals = numStr.includes(".") ? numStr.split(".")[1].length : 0;
        const duration = 550;
        const start = performance.now();

        const step = (now) => {
            const progress = Math.min((now - start) / duration, 1);
            const eased = 1 - Math.pow(1 - progress, 3);
            const current = target * eased;
            el.textContent =
                prefix +
                current.toLocaleString(undefined, {
                    minimumFractionDigits: decimals,
                    maximumFractionDigits: decimals,
                }) +
                suffix;
            if (progress < 1) {
                requestAnimationFrame(step);
            } else {
                el.textContent = raw;
            }
        };

        requestAnimationFrame(step);
    };

    document.querySelectorAll(".stat-value, .card h3").forEach(animateValue);
})();
