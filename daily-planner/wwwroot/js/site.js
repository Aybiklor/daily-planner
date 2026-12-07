(() => {
    const greetingElement = document.getElementById("dashboard-greeting");
    if (greetingElement) {
        const updateGreeting = () => {
            const hour = new Date().getHours();
            greetingElement.textContent = hour >= 5 && hour < 12 ? "Доброе утро"
                : hour >= 12 && hour < 18 ? "Добрый день"
                : hour >= 18 && hour < 23 ? "Добрый вечер"
                : "Доброй ночи";
        };
        updateGreeting();
        window.setInterval(updateGreeting, 60_000);
    }

    const storageKey = `daily-planner-settings-${document.body.dataset.userId || "anonymous"}`;
    const fields = [
        "pref-deadlines",
        "pref-daily-summary",
        "pref-sprint-reminder",
        "pref-week-start",
        "pref-time-format",
        "pref-show-completed"
    ];

    const getStoredSettings = () => {
        try {
            return JSON.parse(localStorage.getItem(storageKey) || "{}");
        } catch {
            return {};
        }
    };

    const savedSettings = getStoredSettings();
    const settingsForm = document.getElementById("settings-form");

    if (settingsForm) {
        for (const id of fields) {
            const field = document.getElementById(id);
            if (!field || !(id in savedSettings)) continue;
            if (field.type === "checkbox") field.checked = Boolean(savedSettings[id]);
            else field.value = savedSettings[id];
        }

        settingsForm.addEventListener("submit", event => {
            event.preventDefault();
            const settings = {};
            for (const id of fields) {
                const field = document.getElementById(id);
                if (field) settings[id] = field.type === "checkbox" ? field.checked : field.value;
            }

            const status = document.getElementById("settings-save-status");
            try {
                localStorage.setItem(storageKey, JSON.stringify(settings));
                if (status) status.textContent = "Изменения сохранены в этом браузере.";
            } catch {
                if (status) status.textContent = "Браузер не разрешил сохранить изменения.";
            }
        });
    }

})();
