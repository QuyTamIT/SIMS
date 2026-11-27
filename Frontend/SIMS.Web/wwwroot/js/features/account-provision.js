"use strict";
document.querySelectorAll("[data-account-provision]").forEach(panel => {
    const toggle = panel.querySelector("[data-provision-toggle]");
    function sync() { panel.querySelectorAll("[data-provision-fields] input").forEach(input => { input.disabled = !toggle.checked; input.required = toggle.checked; }); }
    toggle.addEventListener("change", sync); sync();
});
