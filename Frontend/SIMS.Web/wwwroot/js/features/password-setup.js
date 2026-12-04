"use strict";
(() => {
    const id = document.querySelector('input[name="UserId"]');
    const token = document.querySelector('input[name="Token"]');
    const form = document.querySelector("[data-password-setup-form]");
    const missing = document.querySelector("[data-setup-missing]");
    function readSetupLink() {
        if (id && token && location.hash.length > 1) {
            const query = new URLSearchParams(location.hash.slice(1));
            const userId = query.get("userId") || "";
            const setupToken = query.get("token") || "";
            const valid = query.getAll("userId").length === 1 && query.getAll("token").length === 1 &&
                userId.length > 0 && userId.length <= 450 && setupToken.length > 0 && setupToken.length <= 4096;
            id.value = valid ? userId : "";
            token.value = valid ? setupToken : "";
            history.replaceState(null, "", location.pathname);
            document.querySelector("[data-password-complete]")?.setAttribute("hidden", "");
            document.querySelector("[data-password-entry]")?.removeAttribute("hidden");
        }
        if (form && missing && id && token) {
            const ready = id.value.length > 0 && token.value.length > 0;
            form.hidden = !ready; missing.hidden = ready;
        }
    }
    readSetupLink();
    if (id && token) window.addEventListener("hashchange", readSetupLink);
    const link = document.querySelector("[data-setup-link]");
    if (link && link.value.startsWith("/Account/SetPassword#")) link.value = new URL(link.value, location.origin).href;
})();
