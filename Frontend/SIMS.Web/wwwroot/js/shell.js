/* Shared sidebar, account popover, lantern navigation, and feedback. */
(() => {
    // -------------------------------------------------------------
    // 1. Account Menu Popover
    // -------------------------------------------------------------
    const initAccountMenu = () => {
        const triggers = [...document.querySelectorAll('[aria-controls="account-menu"]')];
        let trigger = document.getElementById('account-trigger');
        const menu = document.getElementById('account-menu');
        const sidebar = document.getElementById('dashboard-sidebar');
        if (!trigger || !menu) return;

        const nativePopover = typeof menu.showPopover === 'function';
        const isOpen = () => nativePopover ? menu.matches(':popover-open') : menu.classList.contains('is-open');
        const syncExpanded = () => triggers.forEach(button => button.setAttribute('aria-expanded', String(isOpen() && button === trigger)));
        const position = () => {
            if (!isOpen()) return;
            const anchor = trigger.getBoundingClientRect();
            const viewport = window.visualViewport;
            const left = viewport?.offsetLeft ?? 0;
            const top = viewport?.offsetTop ?? 0;
            const width = viewport?.width ?? window.innerWidth;
            const height = viewport?.height ?? window.innerHeight;
            const fromHeader = trigger.id === 'topbar-account-trigger';
            const anchorTop = Math.min(anchor.top, top + height - 8);
            menu.style.width = `${Math.min(fromHeader ? 272 : anchor.width, width - 16)}px`;
            menu.style.maxHeight = `${Math.max(0, fromHeader ? top + height - anchor.bottom - 16 : anchorTop - top - 16)}px`;
            menu.style.left = `${Math.max(left + 8, Math.min(fromHeader ? anchor.right - menu.offsetWidth : anchor.left, left + width - menu.offsetWidth - 8))}px`;
            menu.style.top = `${Math.max(top + 8, fromHeader ? anchor.bottom + 8 : anchorTop - menu.offsetHeight - 8)}px`;
        };
        const focusChoice = () => menu.querySelector('input:checked, a[href]')?.focus({ preventScroll: true });
        const close = (restoreFocus = false) => {
            if (!isOpen()) return;
            if (nativePopover) menu.hidePopover();
            else menu.classList.remove('is-open');
            syncExpanded();
            if (restoreFocus) trigger.focus({ preventScroll: true });
        };
        const open = () => {
            if (nativePopover) menu.showPopover();
            else menu.classList.add('is-open');
            syncExpanded(); position(); focusChoice();
        };

        triggers.forEach(button => button.addEventListener('click', event => {
            event.preventDefault();
            const wasOpen = isOpen() && trigger === button;
            close(); trigger = button;
            if (!wasOpen) open();
        }));

        if (nativePopover) {
            menu.addEventListener('toggle', () => { syncExpanded(); position(); });
        } else {
            document.addEventListener('pointerdown', event => {
                if (!menu.contains(event.target) && !triggers.some(button => button.contains(event.target))) close();
            });
        }

        triggers.forEach(button => button.addEventListener('keydown', event => {
            if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
                event.preventDefault();
                if (trigger !== button) close();
                trigger = button;
                if (!isOpen()) open();
                if (event.key === 'ArrowUp') menu.querySelector('button[type="submit"]')?.focus();
                else focusChoice();
            }
        }));

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && isOpen()) {
                event.preventDefault(); event.stopPropagation(); close(true);
            }
        }, true);

        let pointerInMenu = false;
        menu.addEventListener('pointerdown', () => { pointerInMenu = true; });
        document.addEventListener('pointerup', () => { pointerInMenu = false; });
        document.addEventListener('pointercancel', () => { pointerInMenu = false; });
        menu.addEventListener('focusout', () => queueMicrotask(() => {
            if (!pointerInMenu && !menu.contains(document.activeElement) && !triggers.includes(document.activeElement)) close();
        }));

        menu.addEventListener('click', event => { if (event.target.closest('a[href]')) close(); });
        menu.addEventListener('submit', () => close());
        sidebar?.addEventListener('hide.bs.offcanvas', () => close());
        sidebar?.addEventListener('scroll', () => close());
        window.addEventListener('resize', position);
        window.visualViewport?.addEventListener('resize', position);
        window.visualViewport?.addEventListener('scroll', position);
        window.addEventListener('pagehide', () => close());
    };

    // -------------------------------------------------------------
    // 2. Interactive Lantern Sidebar Navigation Effect (Soft Easing & Tactile Animate)
    // -------------------------------------------------------------
    const initLantern = () => {
        const nav = document.querySelector('.workspace-navigation');
        if (!nav) return;

        const navItems = [...nav.querySelectorAll('.dashboard-nav')];
        if (!navItems.length) return;

        // Ensure decorative lantern elements exist (supports both SSR and client hydration)
        let track = nav.querySelector('.lantern-track');
        let carrier = nav.querySelector('.lantern-carrier');

        if (!track) {
            track = document.createElement('div');
            track.className = 'lantern-track';
            track.setAttribute('aria-hidden', 'true');
            track.innerHTML = '<div class="lantern-wire"></div>';
            nav.insertBefore(track, nav.firstChild);
        }

        if (!carrier) {
            carrier = document.createElement('div');
            carrier.className = 'lantern-carrier';
            carrier.setAttribute('aria-hidden', 'true');
            carrier.innerHTML = `
                <div class="lantern-beam"></div>
                <div class="lantern-glow"></div>
                <svg class="lantern-svg" viewBox="0 0 32 48" fill="none" xmlns="http://www.w3.org/2000/svg">
                    <defs>
                        <linearGradient id="sims-lantern-metal" x1="0%" y1="0%" x2="100%" y2="0%">
                            <stop offset="0%" stop-color="#1f2c23" />
                            <stop offset="35%" stop-color="#3b4d40" />
                            <stop offset="70%" stop-color="#243329" />
                            <stop offset="100%" stop-color="#141f17" />
                        </linearGradient>
                        <radialGradient id="sims-lantern-flame" cx="50%" cy="65%" r="50%">
                            <stop offset="0%" stop-color="#ffffff" />
                            <stop offset="25%" stop-color="#fff5b8" />
                            <stop offset="55%" stop-color="#ff9914" />
                            <stop offset="85%" stop-color="#e8590c" />
                            <stop offset="100%" stop-color="#c92a2a" stop-opacity="0.9" />
                        </radialGradient>
                        <radialGradient id="sims-lantern-glass-glow" cx="50%" cy="50%" r="50%">
                            <stop offset="0%" stop-color="#ffb833" stop-opacity="0.85" />
                            <stop offset="50%" stop-color="#ff7b00" stop-opacity="0.4" />
                            <stop offset="100%" stop-color="#ff5500" stop-opacity="0" />
                        </radialGradient>
                        <linearGradient id="sims-lantern-glare" x1="0%" y1="0%" x2="100%" y2="100%">
                            <stop offset="0%" stop-color="#ffffff" stop-opacity="0.4" />
                            <stop offset="40%" stop-color="#ffffff" stop-opacity="0.08" />
                            <stop offset="100%" stop-color="#ffffff" stop-opacity="0.25" />
                        </linearGradient>
                    </defs>
                    <circle cx="16" cy="5" r="3.5" fill="none" stroke="url(#sims-lantern-metal)" stroke-width="1.8" />
                    <rect x="14.5" y="8" width="3" height="2" fill="url(#sims-lantern-metal)" />
                    <path d="M 11.5 10 Q 16 7.5 20.5 10 L 22.5 13 L 9.5 13 Z" fill="url(#sims-lantern-metal)" />
                    <rect x="8" y="13" width="16" height="2.5" rx="1" fill="url(#sims-lantern-metal)" />
                    <rect x="8.5" y="15" width="15" height="1" fill="#141f17" opacity="0.35" />
                    <path d="M 9 15.5 C 5 21, 5 29, 8.5 35.5" stroke="url(#sims-lantern-metal)" stroke-width="1.6" fill="none" stroke-linecap="round" />
                    <path d="M 23 15.5 C 27 21, 27 29, 23.5 35.5" stroke="url(#sims-lantern-metal)" stroke-width="1.6" fill="none" stroke-linecap="round" />
                    <rect x="9.5" y="15.5" width="13" height="20" rx="2.5" fill="rgba(255, 248, 230, 0.15)" stroke="rgba(255, 255, 255, 0.3)" stroke-width="0.75" />
                    <circle cx="16" cy="25" r="8.5" fill="url(#sims-lantern-glass-glow)" />
                    <rect x="14.5" y="32" width="3" height="3" rx="0.5" fill="#36251b" />
                    <g class="lantern-flame">
                        <path d="M 16 19 C 18 22 18.8 25.5 17.8 28.5 C 17.2 30.5 14.8 30.5 14.2 28.5 C 13.2 25.5 14 22 16 19 Z" fill="url(#sims-lantern-flame)" />
                        <path d="M 16 22.5 C 17 24.5 17.4 26.5 16.9 28 C 16.5 29 15.5 29 15.1 28 C 14.6 26.5 15 24.5 16 22.5 Z" fill="#ffffff" opacity="0.95" />
                    </g>
                    <path d="M 11.5 18 L 11.5 32" stroke="url(#sims-lantern-glare)" stroke-width="1.2" stroke-linecap="round" />
                    <rect x="8" y="35.5" width="16" height="3" rx="1" fill="url(#sims-lantern-metal)" />
                    <path d="M 7.5 38.5 L 24.5 38.5 L 23 43.5 Q 16 45 9 43.5 Z" fill="url(#sims-lantern-metal)" />
                    <path d="M 9.5 43.5 Q 16 44.8 22.5 43.5" stroke="rgba(255,255,255,0.25)" stroke-width="0.8" fill="none" />
                </svg>
            `;
            nav.insertBefore(carrier, track.nextSibling);
        }

        let currentTarget = null;
        let returnTimer = null;
        let tiltTimer = null;
        let lastY = 0;

        // Proximity lighting calculation based on flame position
        const updateLightProximity = (flameY) => {
            const span = 110; // influence radius in pixels (~2.5 navigation rows)
            navItems.forEach(item => {
                const itemCenterY = item.offsetTop + item.offsetHeight / 2;
                const d = Math.abs(itemCenterY - flameY) / span;
                const brightness = Math.max(0, Math.min(1, 1 - Math.pow(d, 1.35)));
                item.style.setProperty('--lantern-light', brightness.toFixed(2));
            });
        };

        const moveTo = (targetItem, isHooked = false) => {
            if (!targetItem) return;
            currentTarget = targetItem;

            const targetTop = targetItem.offsetTop;
            const targetHeight = targetItem.offsetHeight;
            const carrierHeight = carrier.offsetHeight || 40;
            const targetY = targetTop + (targetHeight - carrierHeight) / 2;

            // Soft directional tilt with harmonic settle
            const delta = targetY - lastY;
            carrier.classList.remove('is-moving-down', 'is-moving-up');
            clearTimeout(tiltTimer);
            if (Math.abs(delta) > 3) {
                carrier.classList.add(delta > 0 ? 'is-moving-down' : 'is-moving-up');
                tiltTimer = setTimeout(() => {
                    carrier.classList.remove('is-moving-down', 'is-moving-up');
                }, 260);
            }
            lastY = targetY;

            // Smooth hardware-accelerated movement using fluid spring easing
            carrier.style.transform = `translate3d(0, ${Math.round(targetY)}px, 0)`;

            if (isHooked) {
                nav.setAttribute('data-state', 'hooked');
            } else {
                nav.setAttribute('data-state', 'moving');
            }

            const flameY = targetTop + targetHeight / 2;
            updateLightProximity(flameY);
        };

        const returnToActive = () => {
            const activeItem = nav.querySelector('.dashboard-nav.active') || navItems[0];
            if (activeItem) {
                moveTo(activeItem, true);
            }
        };

        // Attach mouse, focus, and tactile click listeners to each navigation item
        navItems.forEach(item => {
            item.addEventListener('mouseenter', () => {
                clearTimeout(returnTimer);
                moveTo(item, false);
            });
            item.addEventListener('focus', () => {
                clearTimeout(returnTimer);
                moveTo(item, false);
            });
            item.addEventListener('pointerdown', () => {
                carrier.classList.add('is-clicking');
                item.classList.add('is-clicked');
            });
            item.addEventListener('click', () => {
                moveTo(item, false);
                carrier.classList.add('is-clicking');
                item.classList.add('is-clicked');
                setTimeout(() => {
                    carrier.classList.remove('is-clicking');
                    item.classList.remove('is-clicked');
                }, 320);
            });
        });

        // Global pointer release cleanup for soft click release
        document.addEventListener('pointerup', () => {
            carrier.classList.remove('is-clicking');
            navItems.forEach(item => item.classList.remove('is-clicked'));
        });
        document.addEventListener('pointercancel', () => {
            carrier.classList.remove('is-clicking');
            navItems.forEach(item => item.classList.remove('is-clicked'));
        });

        // When mouse cursor leaves the sidebar navigation list, gently return to active item
        nav.addEventListener('mouseleave', () => {
            clearTimeout(returnTimer);
            returnTimer = setTimeout(() => {
                returnToActive();
            }, 180);
        });

        // When keyboard focus moves outside the navigation list, gently return to active item
        nav.addEventListener('focusout', (event) => {
            if (!nav.contains(event.relatedTarget)) {
                clearTimeout(returnTimer);
                returnTimer = setTimeout(() => {
                    returnToActive();
                }, 180);
            }
        });

        // Offcanvas drawer support (tablets / mobile devices)
        const sidebar = document.getElementById('dashboard-sidebar');
        if (sidebar) {
            sidebar.addEventListener('shown.bs.offcanvas', () => {
                returnToActive();
            });
        }

        // Window resize and font loading adjustments
        window.addEventListener('resize', () => {
            if (currentTarget) {
                moveTo(currentTarget, nav.getAttribute('data-state') === 'hooked');
            } else {
                returnToActive();
            }
        });

        // Initial setup on active navigation item
        requestAnimationFrame(() => {
            returnToActive();
        });
    };

    // Initialize core components
    initAccountMenu();
    initLantern();

    // -------------------------------------------------------------
    // 3. Responsive Offcanvas auto-hide on large screens
    // -------------------------------------------------------------
    const sidebar = document.getElementById('dashboard-sidebar');
    window.matchMedia('(min-width: 992px)').addEventListener('change', event => {
        if (event.matches && sidebar) bootstrap.Offcanvas.getInstance(sidebar)?.hide();
    });

    // -------------------------------------------------------------
    // 4. Context Search Shortcut
    // -------------------------------------------------------------
    const search = document.querySelector('main form[method="get" i] input[type="search"]');
    const searchTrigger = document.querySelector('[data-context-search]');
    if (search && searchTrigger) {
        searchTrigger.hidden = false;
        searchTrigger.setAttribute('aria-controls', search.id);
        searchTrigger.title = 'Tìm theo bộ lọc: ' + (search.labels?.[0]?.textContent.trim() || 'Tìm kiếm');
        const focusSearch = () => { search.scrollIntoView({ block: 'center', behavior: 'instant' }); search.focus({ preventScroll: true }); };
        searchTrigger.addEventListener('click', focusSearch);
        document.addEventListener('keydown', event => {
            if (event.key === '/' && !event.ctrlKey && !event.altKey && !event.metaKey && !event.target.closest('input, textarea, select, [contenteditable], dialog')) {
                event.preventDefault(); focusSearch();
            }
        });
    }

    // -------------------------------------------------------------
    // 5. Busy / Loading Indicator
    // -------------------------------------------------------------
    const busy = () => {
        document.querySelector('main')?.setAttribute('aria-busy', 'true');
        const loadingEl = document.getElementById('dashboard-loading');
        if (loadingEl) loadingEl.hidden = false;
    };
    document.querySelectorAll('[data-dashboard-submit]').forEach(form => form.addEventListener('submit', busy));
    document.querySelectorAll('[data-dashboard-load]').forEach(link => link.addEventListener('click', event => {
        if (!event.ctrlKey && !event.metaKey && event.button === 0) busy();
    }));
    window.addEventListener('pageshow', () => {
        document.querySelector('main')?.removeAttribute('aria-busy');
        const loadingEl = document.getElementById('dashboard-loading');
        if (loadingEl) loadingEl.hidden = true;
    });

})();