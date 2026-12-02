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

    if (toggleBtn) {
        toggleBtn.addEventListener("click", () => {
            const next = root.getAttribute("data-theme") === "dark" ? "light" : "dark";
            root.setAttribute("data-theme", next);
            localStorage.setItem("mdms-theme", next);
            updateIcon(next);
        });
    }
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
