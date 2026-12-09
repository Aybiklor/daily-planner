(() => {
    // Keep server-side dates aligned with the device's time zone, including DST.
    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    if (zone) {
        const current = document.cookie.split("; ").find(part => part.startsWith("planner_tz="))?.slice(11);
        if (current !== encodeURIComponent(zone)) {
            document.cookie = `planner_tz=${encodeURIComponent(zone)}; Path=/; SameSite=Lax; Max-Age=31536000`;
            if (document.cookie.split("; ").some(part => part === `planner_tz=${encodeURIComponent(zone)}`)) {
                window.location.reload();
                return;
            }
        }
    }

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

})();
