/* ==========================================================================
   SIMS — Header Lantern Spotlight Navigation (Reference Image 1)
   Applied STRICTLY to the 3 public navigation items:
   1. Ba phân hệ
   2. Tính năng học vụ
   3. Cách bắt đầu
   Guaranteed ZERO response over Logo, Theme selector, Account request & Login
   ========================================================================== */
(() => {
    if (window.__simsHeaderLanternInitialized) return;
    window.__simsHeaderLanternInitialized = true;

    const initHeaderLantern = () => {
        const nav = document.getElementById('public-explore-nav') || document.querySelector('.public-explore');
        if (!nav) return;

        // Auto-mount SVG track and spotlight if not yet rendered in static HTML
        let track = nav.querySelector('.nav-lantern-track');
        if (!track) {
            track = document.createElement('div');
            track.className = 'nav-lantern-track';
            track.setAttribute('aria-hidden', 'true');
            track.innerHTML = `
                <div class="nav-lantern-wire"></div>
                <div class="nav-lantern-vehicle" id="nav-lantern-vehicle">
                    <div class="nav-lantern-beam"></div>
                    <div class="nav-lantern-halo"></div>
                    <svg class="nav-lantern-svg" viewBox="0 0 44 42" fill="none" xmlns="http://www.w3.org/2000/svg">
                        <defs>
                            <linearGradient id="nav-lamp-metal" x1="0%" y1="0%" x2="100%" y2="0%">
                                <stop offset="0%" stop-color="#141f17" />
                                <stop offset="35%" stop-color="#36493c" />
                                <stop offset="65%" stop-color="#4d6353" />
                                <stop offset="100%" stop-color="#18241b" />
                            </linearGradient>
                            <radialGradient id="nav-lamp-bulb" cx="50%" cy="50%" r="50%">
                                <stop offset="0%" stop-color="#ffffff" />
                                <stop offset="35%" stop-color="#fff0aa" />
                                <stop offset="70%" stop-color="#ffb24e" />
                                <stop offset="100%" stop-color="#d65e00" />
                            </radialGradient>
                            <radialGradient id="nav-lamp-flare" cx="50%" cy="50%" r="50%">
                                <stop offset="0%" stop-color="#ffb24e" stop-opacity="0.9" />
                                <stop offset="50%" stop-color="#ff9a28" stop-opacity="0.3" />
                                <stop offset="100%" stop-color="#ff8400" stop-opacity="0" />
                            </radialGradient>
                        </defs>
                        <line x1="22" y1="0" x2="22" y2="6" stroke="#4d6353" stroke-width="2" />
                        <circle cx="22" cy="7" r="2.5" fill="#2d3d32" stroke="#4d6353" stroke-width="1" />
                        <path d="M 14 15 L 14 10 Q 14 8 22 8 Q 30 8 30 10 L 30 15" fill="none" stroke="#36493c" stroke-width="2" stroke-linecap="round" />
                        <circle cx="13" cy="15" r="1.5" fill="#1b281e" />
                        <circle cx="31" cy="15" r="1.5" fill="#1b281e" />
                        <rect x="15" y="11" width="14" height="15" rx="2" fill="url(#nav-lamp-metal)" stroke="#111a14" stroke-width="0.8" />
                        <line x1="15" y1="14" x2="29" y2="14" stroke="#121b14" stroke-width="1" />
                        <line x1="15" y1="17" x2="29" y2="17" stroke="#121b14" stroke-width="1" />
                        <line x1="15" y1="20" x2="29" y2="20" stroke="#121b14" stroke-width="1" />
                        <line x1="15" y1="23" x2="29" y2="23" stroke="#121b14" stroke-width="1" />
                        <path d="M 15 25 L 10 33 L 13 34 L 17 26 Z" fill="#223026" stroke="#111a14" stroke-width="0.7" />
                        <path d="M 29 25 L 34 33 L 31 34 L 27 26 Z" fill="#223026" stroke="#111a14" stroke-width="0.7" />
                        <ellipse cx="22" cy="26" rx="6.5" ry="2.2" fill="url(#nav-lamp-bulb)" />
                        <ellipse cx="22" cy="26" rx="4" ry="1.4" fill="#ffffff" />
                        <circle cx="22" cy="26" r="9" fill="url(#nav-lamp-flare)" pointer-events="none" />
                    </svg>
                </div>
                <span class="nav-lantern-spot" id="nav-lantern-spot"></span>
            `;
            nav.insertBefore(track, nav.firstChild);
        }

        const vehicle = track.querySelector('.nav-lantern-vehicle');
        const spot = track.querySelector('.nav-lantern-spot');
        const links = Array.from(nav.querySelectorAll('a'));
        if (!vehicle || !spot || links.length === 0) return;

        // Ensure proper classes and indexing
        links.forEach((l, idx) => {
            l.classList.add('explore-nav-link');
            l.setAttribute('data-explore-index', idx);
        });

        let currentX = 0;
        let targetX = 0;
        let currentSpotLeft = 0;
        let targetSpotLeft = 0;
        let currentSpotWidth = 0;
        let targetSpotWidth = 0;
        let rafId = null;
        let returnTimer = null;
        let isHovered = false;

        const updatePosition = (link) => {
            const navRect = nav.getBoundingClientRect();
            const linkRect = link.getBoundingClientRect();
            const linkCenterX = linkRect.left + linkRect.width / 2;

            targetX = linkCenterX - navRect.left;
            targetSpotLeft = linkRect.left - navRect.left;
            targetSpotWidth = linkRect.width;
        };

        const render = () => {
            const ease = 0.22;
            currentX += (targetX - currentX) * ease;
            currentSpotLeft += (targetSpotLeft - currentSpotLeft) * ease;
            currentSpotWidth += (targetSpotWidth - currentSpotWidth) * ease;

            vehicle.style.transform = `translate3d(${currentX.toFixed(1)}px, 0, 0)`;
            spot.style.transform = `translate3d(${currentSpotLeft.toFixed(1)}px, 0, 0)`;
            spot.style.width = `${currentSpotWidth.toFixed(1)}px`;

            if (Math.abs(targetX - currentX) > 0.25 || Math.abs(targetSpotLeft - currentSpotLeft) > 0.25) {
                rafId = requestAnimationFrame(render);
            } else {
                rafId = null;
            }
        };

        const startAnimation = () => {
            if (!rafId) rafId = requestAnimationFrame(render);
        };

        const activateLink = (link) => {
            clearTimeout(returnTimer);
            isHovered = true;
            nav.setAttribute('data-lantern-state', 'active');
            updatePosition(link);
            links.forEach(l => l.classList.toggle('is-lit', l === link));
            startAnimation();
        };

        const deactivate = () => {
            isHovered = false;
            nav.setAttribute('data-lantern-state', 'idle');
            links.forEach(l => l.classList.remove('is-lit'));
            // Center gently on middle item ("Tính năng học vụ") at idle opacity
            const midLink = links[1] || links[0];
            if (midLink) {
                updatePosition(midLink);
                startAnimation();
            }
        };

        // Attach listeners STRICTLY to the 3 navigation links
        links.forEach(link => {
            link.addEventListener('mouseenter', () => activateLink(link));
            link.addEventListener('focus', () => activateLink(link));
        });

        // Mouse leave container -> return to idle
        nav.addEventListener('mouseleave', () => {
            clearTimeout(returnTimer);
            returnTimer = setTimeout(deactivate, 200);
        });

        nav.addEventListener('focusout', (event) => {
            if (!nav.contains(event.relatedTarget)) {
                clearTimeout(returnTimer);
                returnTimer = setTimeout(deactivate, 200);
            }
        });

        // Explicitly deactivate if pointer enters any non-target header elements
        const nonTargetSelectors = [
            '.brand-link',
            '.public-theme-switcher',
            '.public-account',
            '.public-account-request',
            '.account-navigation'
        ];
        nonTargetSelectors.forEach(selector => {
            document.querySelectorAll(selector).forEach(el => {
                el.addEventListener('mouseenter', deactivate);
            });
        });

        // Initialize at center item in idle state
        const initialLink = links[1] || links[0];
        if (initialLink) {
            updatePosition(initialLink);
            currentX = targetX;
            currentSpotLeft = targetSpotLeft;
            currentSpotWidth = targetSpotWidth;
            vehicle.style.transform = `translate3d(${currentX.toFixed(1)}px, 0, 0)`;
            spot.style.transform = `translate3d(${currentSpotLeft.toFixed(1)}px, 0, 0)`;
            spot.style.width = `${currentSpotWidth.toFixed(1)}px`;
            nav.setAttribute('data-lantern-state', 'idle');
        }

        window.addEventListener('resize', () => {
            const active = nav.querySelector('.explore-nav-link.is-lit') || links[1] || links[0];
            if (active) {
                updatePosition(active);
                startAnimation();
            }
        });
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initHeaderLantern);
    } else {
        initHeaderLantern();
    }
})();

