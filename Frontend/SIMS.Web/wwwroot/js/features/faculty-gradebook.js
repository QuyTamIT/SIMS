/**
 * SIMS — Faculty Gradebook Interactive Enhancements
 * Handles: Segmented tab switching, real-time dirty save tracking, floating save bar,
 *          table keyboard navigation, live grade validation & evaluation preview.
 */
(() => {
    'use strict';

    document.addEventListener('DOMContentLoaded', () => {
        initTabs();
        initTableKeyboardNav();
        initGradeValidationAndDirtyTracking();
    });

    function initTabs() {
        const tabBtns = document.querySelectorAll('[data-gradebook-tab]');
        if (!tabBtns.length) return;

        tabBtns.forEach(btn => {
            btn.addEventListener('click', () => {
                const targetTab = btn.getAttribute('data-gradebook-tab');
                if (!targetTab) return;

                // Update active state on tab buttons
                tabBtns.forEach(b => {
                    const isActive = b === btn;
                    b.classList.toggle('active', isActive);
                    b.setAttribute('aria-selected', isActive ? 'true' : 'false');
                });

                // Update panel visibility
                const panels = document.querySelectorAll('[data-gradebook-panel]');
                panels.forEach(panel => {
                    const isTarget = panel.getAttribute('data-gradebook-panel') === targetTab;
                    panel.hidden = !isTarget;
                });

                // Synchronize hidden input in filter form
                const filterTabInput = document.getElementById('gradebook-filter-tab');
                if (filterTabInput) {
                    filterTabInput.value = targetTab;
                }

                // Keep URL query parameter in sync without page reload
                const url = new URL(window.location.href);
                url.searchParams.set('tab', targetTab);
                window.history.replaceState({}, '', url.toString());
            });
        });
    }

    function initTableKeyboardNav() {
        const gradeInputs = Array.from(document.querySelectorAll('.gradebook-input-control'));
        if (!gradeInputs.length) return;

        gradeInputs.forEach((input, index) => {
            input.addEventListener('keydown', (e) => {
                if (e.key === 'Enter' || e.key === 'ArrowDown') {
                    e.preventDefault();
                    if (index + 1 < gradeInputs.length) {
                        gradeInputs[index + 1].focus();
                        gradeInputs[index + 1].select();
                    }
                } else if (e.key === 'ArrowUp') {
                    e.preventDefault();
                    if (index - 1 >= 0) {
                        gradeInputs[index - 1].focus();
                        gradeInputs[index - 1].select();
                    }
                }
            });
        });
    }

    function initGradeValidationAndDirtyTracking() {
        const inputs = Array.from(document.querySelectorAll('.gradebook-input-control'));
        const floatingBar = document.getElementById('floating-save-bar');
        const dirtyCountDisplay = document.getElementById('dirty-count-display');
        const btnRevert = document.getElementById('btn-revert-changes');
        const btnFloatingSave = document.getElementById('btn-floating-save');
        const confirmCheck = document.getElementById('confirm-batch');

        function updateDirtyState() {
            let dirtyCount = 0;

            inputs.forEach(input => {
                const originalVal = (input.getAttribute('data-original-val') || '').trim();
                const currentVal = input.value.trim();
                const rowIndex = input.getAttribute('data-row-index');
                const row = document.getElementById(`grade-row-${rowIndex}`);
                const statusPill = document.getElementById(`row-status-${rowIndex}`);
                const previewBadge = document.getElementById(`preview-badge-${rowIndex}`);

                const isDirty = originalVal !== currentVal;
                if (isDirty) dirtyCount++;

                input.classList.toggle('is-dirty', isDirty);
                if (row) row.classList.toggle('row-dirty', isDirty);

                if (statusPill && !input.disabled) {
                    if (isDirty) {
                        statusPill.className = 'grade-status-pill status-dirty';
                        statusPill.innerHTML = '<span class="status-dot"></span><span class="status-text">Chưa lưu</span>';
                    } else {
                        statusPill.className = 'grade-status-pill status-saved';
                        statusPill.innerHTML = '<span class="status-dot"></span><span class="status-text">Đã lưu</span>';
                    }
                }

                // Live grade pass/fail preview badge
                if (previewBadge) {
                    if (!currentVal) {
                        previewBadge.textContent = 'Chờ đánh giá';
                        previewBadge.style.background = 'transparent';
                        previewBadge.style.color = 'var(--sims-muted)';
                    } else {
                        const num = parseFloat(currentVal);
                        if (!isNaN(num) && num >= 0 && num <= 10) {
                            const isPassed = num >= 5.0;
                            previewBadge.textContent = isPassed ? 'Đạt' : 'Không đạt';
                            previewBadge.style.background = isPassed ? 'var(--sims-tint)' : 'rgba(194, 59, 59, 0.1)';
                            previewBadge.style.color = isPassed ? 'var(--sims-primary)' : 'var(--sims-danger)';
                        }
                    }
                }
            });

            if (floatingBar && dirtyCountDisplay) {
                dirtyCountDisplay.textContent = dirtyCount.toString();
                floatingBar.hidden = dirtyCount === 0;
            }
        }

        inputs.forEach(input => {
            input.addEventListener('input', () => {
                const val = input.value.trim();
                if (!val) {
                    input.setCustomValidity('');
                } else {
                    const num = parseFloat(val);
                    if (isNaN(num) || num < 0 || num > 10) {
                        input.setCustomValidity('Điểm phải từ 0 đến 10.');
                    } else {
                        input.setCustomValidity('');
                    }
                }
                updateDirtyState();
            });
        });

        // Revert all changes
        if (btnRevert) {
            btnRevert.addEventListener('click', () => {
                inputs.forEach(input => {
                    const originalVal = input.getAttribute('data-original-val') || '';
                    input.value = originalVal;
                    input.setCustomValidity('');
                });
                updateDirtyState();
            });
        }

        // Floating Save Button triggering form submit
        if (btnFloatingSave) {
            btnFloatingSave.addEventListener('click', () => {
                if (confirmCheck && !confirmCheck.checked) {
                    confirmCheck.checked = true;
                }
                const form = btnFloatingSave.closest('form') || document.querySelector('form[action="/Faculty/Grades/Batch"]');
                if (form) {
                    if (typeof form.requestSubmit === 'function') {
                        form.requestSubmit();
                    } else {
                        form.submit();
                    }
                }
            });
        }

        // Also check standalone single edit form if present
        const singleGradeInput = document.querySelector('input[name="Grade"]');
        if (singleGradeInput && !singleGradeInput.classList.contains('gradebook-input-control')) {
            singleGradeInput.addEventListener('input', () => {
                const val = singleGradeInput.value.trim();
                if (!val) {
                    singleGradeInput.setCustomValidity('');
                } else {
                    const num = parseFloat(val);
                    if (isNaN(num) || num < 0 || num > 10) {
                        singleGradeInput.setCustomValidity('Điểm phải từ 0 đến 10.');
                    } else {
                        singleGradeInput.setCustomValidity('');
                    }
                }
            });
        }
    }
})();
