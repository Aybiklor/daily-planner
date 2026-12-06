(() => {
    const storageKey = "daily-planner-settings";
    const fields = [
        "pref-name",
        "pref-email",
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

    const applyProfile = settings => {
        const name = typeof settings["pref-name"] === "string" && settings["pref-name"].trim()
            ? settings["pref-name"].trim()
            : "Иван Иванов";
        const displayName = document.getElementById("profile-display-name");
        const initials = document.getElementById("profile-initials");
        const greeting = document.getElementById("dashboard-user-name");

        if (displayName) displayName.textContent = name;
        if (initials) initials.textContent = name.split(/\s+/).slice(0, 2).map(part => part[0]).join("").toUpperCase();
        if (greeting) greeting.textContent = name.split(/\s+/)[0];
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
                applyProfile(settings);
                if (status) status.textContent = "Изменения сохранены в этом браузере.";
            } catch {
                if (status) status.textContent = "Браузер не разрешил сохранить изменения.";
            }
        });
    }

    applyProfile(savedSettings);
})();
