/* ==========================================================================
   SIMS — Fresnel Studio Spotlight & Interactive Navigation (Reference Image 1)
   Pivoting lamp head, aligned volumetric light beam, and sliding spotlight spot
   ========================================================================== */
(() => {
    const initFresnelSpotlight = () => {
        const stage = document.getElementById('fresnel-stage');
        if (!stage) return;

        const headGroup = stage.querySelector('.fresnel-head-group');
        const fresnelBar = stage.querySelector('.fresnel-bar');
        const fresnelList = stage.querySelector('.fresnel-list');
        const fresnelSpot = stage.querySelector('.fresnel-spot');
        const links = [...stage.querySelectorAll('.fresnel-link')];
        if (!headGroup || !fresnelBar || !fresnelSpot || !links.length) return;

        let targetAngle = 0;
        let currentAngle = 0;
        let targetSpotX = 0;
        let currentSpotX = 0;
        let targetSpotW = 110;
        let currentSpotW = 110;
        let isHovering = false;
        let returnTimer = null;
        let rafId = null;

        // Calculate angular tilt and spot placement for a target navigation link
        const calcTarget = (link) => {
            const barRect = fresnelBar.getBoundingClientRect();
            const linkRect = link.getBoundingClientRect();

            // Horizontal delta from center of the bar
            const linkCenterX = linkRect.left + linkRect.width / 2;
            const barCenterX = barRect.left + barRect.width / 2;
            const deltaX = linkCenterX - barCenterX;
            const deltaY = 200; // vertical projection distance

            // Calculate pivot angle in degrees with natural damping
            const angleRad = Math.atan2(deltaX, deltaY);
            const angleDeg = (angleRad * 180 / Math.PI) * 0.72;

            // Spot position inside the horizontal list container
            const listRect = fresnelList.getBoundingClientRect();
            const spotX = linkRect.left - listRect.left;
            const spotW = linkRect.width;

            return { angle: angleDeg, spotX, spotW };
        };

        // Spring physics animation loop
        const updatePhysics = () => {
            const ease = 0.16;
            currentAngle += (targetAngle - currentAngle) * ease;
            currentSpotX += (targetSpotX - currentSpotX) * ease;
            currentSpotW += (targetSpotW - currentSpotW) * ease;

            // Pivot the lamp head group (lens + volumetric beam share the exact pivot: 300px 50px)
            headGroup.style.transformOrigin = '300px 50px';
            headGroup.style.transform = `rotate(${currentAngle.toFixed(2)}deg)`;

            // Glide the warm spotlight oval
            fresnelSpot.style.transform = `translate3d(${currentSpotX.toFixed(1)}px, 0, 0)`;
            fresnelSpot.style.width = `${currentSpotW.toFixed(1)}px`;
            fresnelSpot.style.opacity = isHovering ? '1' : '0.45';

            if (Math.abs(targetAngle - currentAngle) > 0.04 || Math.abs(targetSpotX - currentSpotX) > 0.4) {
                rafId = requestAnimationFrame(updatePhysics);
            } else {
                rafId = null;
            }
        };

        const startAnimation = () => {
            if (!rafId) {
                rafId = requestAnimationFrame(updatePhysics);
            }
        };

        const setTargetLink = (link) => {
            clearTimeout(returnTimer);
            isHovering = true;
            const { angle, spotX, spotW } = calcTarget(link);
            targetAngle = angle;
            targetSpotX = spotX;
            targetSpotW = spotW;
            links.forEach(l => l.classList.toggle('is-lit', l === link));
            startAnimation();
        };

        const resetToDefault = () => {
            isHovering = false;
            // Center link as default resting anchor (index 2: "Cách bắt đầu")
            const defaultLink = links[2] || links[0];
            if (defaultLink) {
                const { spotX, spotW } = calcTarget(defaultLink);
                targetAngle = 0; // Point straight downward in neutral rest
                targetSpotX = spotX;
                targetSpotW = spotW;
            } else {
                targetAngle = 0;
            }
            links.forEach(l => l.classList.remove('is-lit'));
            startAnimation();
        };

        // Attach pointer & keyboard focus listeners
        links.forEach(link => {
            link.addEventListener('mouseenter', () => setTargetLink(link));
            link.addEventListener('focus', () => setTargetLink(link));
            link.addEventListener('click', () => {
                stage.classList.add('is-stage-clicking');
                setTimeout(() => stage.classList.remove('is-stage-clicking'), 320);
            });
        });

        fresnelBar.addEventListener('mouseleave', () => {
            clearTimeout(returnTimer);
            returnTimer = setTimeout(resetToDefault, 240);
        });

        fresnelBar.addEventListener('focusout', (event) => {
            if (!fresnelBar.contains(event.relatedTarget)) {
                clearTimeout(returnTimer);
                returnTimer = setTimeout(resetToDefault, 240);
            }
        });

        window.addEventListener('resize', () => {
            if (isHovering) {
                const active = stage.querySelector('.fresnel-link.is-lit');
                if (active) setTargetLink(active);
            } else {
                resetToDefault();
            }
        });

        // Initialize at neutral center
        requestAnimationFrame(() => {
            resetToDefault();
            currentAngle = targetAngle;
            currentSpotX = targetSpotX;
            currentSpotW = targetSpotW;
            updatePhysics();
        });
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initFresnelSpotlight);
    } else {
        initFresnelSpotlight();
    }
})();
