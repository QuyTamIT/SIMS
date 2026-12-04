"use strict";
(() => {
    const id = document.querySelector('input[name="UserId"]');
    const token = document.querySelector('input[name="Token"]');
    const form = document.querySelector("[data-reset-password-form]");
    const missing = document.querySelector("[data-reset-missing]");

    function readResetLink() {
        if (id && token && location.hash.length > 1) {
            const query = new URLSearchParams(location.hash.slice(1));
            const userId = query.get("userId") || "";
            const resetToken = query.get("token") || "";
            const valid = query.getAll("userId").length === 1 && query.getAll("token").length === 1 &&
                userId.length > 0 && userId.length <= 450 && resetToken.length > 0 && resetToken.length <= 4096;
            id.value = valid ? userId : "";
            token.value = valid ? resetToken : "";
            history.replaceState(null, "", location.pathname);
            document.querySelector("[data-password-complete]")?.setAttribute("hidden", "");
            document.querySelector("[data-password-entry]")?.removeAttribute("hidden");
        }
        if (form && missing && id && token) {
            const ready = id.value.length > 0 && token.value.length > 0;
            form.hidden = !ready;
            missing.hidden = ready;
        }
    }

    readResetLink();
    if (id && token) window.addEventListener("hashchange", readResetLink);

    const linkField = document.querySelector("[data-reset-link]");
    if (linkField && linkField.value.startsWith("/Account/ResetPassword#")) {
        linkField.value = new URL(linkField.value, location.origin).href;
    }

    const copyBtn = document.querySelector("[data-copy-reset-link]");
    const copyStatus = document.querySelector("[data-copy-reset-status]");
    if (copyBtn && linkField) {
        copyBtn.addEventListener("click", async () => {
            try {
                if (navigator.clipboard?.writeText) {
                    await navigator.clipboard.writeText(linkField.value);
                } else {
                    linkField.select();
                    document.execCommand("copy");
                }
                if (copyStatus) copyStatus.textContent = "Đã sao chép liên kết đặt lại mật khẩu vào khay nhớ tạm.";
            } catch {
                linkField.select();
                if (copyStatus) copyStatus.textContent = "Hãy sao chép thủ công liên kết trong ô bên trên.";
            }
        });
    }
})();
