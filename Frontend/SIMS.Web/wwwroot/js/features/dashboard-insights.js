/* Progressive chart tooltips; the SVG labels and data table work without JavaScript. */
(() => {
    document.querySelectorAll('.dashboard-chart').forEach((chart, index) => {
        const points = [...chart.querySelectorAll('[data-chart-tip]')];
        if (!points.length) return;
        const tooltip = document.createElement('div');
        tooltip.className = 'chart-tooltip';
        tooltip.id = `dashboard-chart-tooltip-${index}`;
        tooltip.setAttribute('role', 'tooltip');
        tooltip.hidden = true;
        chart.append(tooltip);
        const hide = () => { tooltip.hidden = true; };
        const show = point => {
            tooltip.textContent = point.dataset.chartTip;
            tooltip.hidden = false;
            const parent = chart.getBoundingClientRect();
            const anchor = point.getBoundingClientRect();
            tooltip.style.left = `${Math.max(8, Math.min(anchor.left - parent.left, parent.width - tooltip.offsetWidth - 8))}px`;
            tooltip.style.top = `${Math.max(8, anchor.top - parent.top - tooltip.offsetHeight - 8)}px`;
        };
        points.forEach(point => {
            point.setAttribute('aria-describedby', tooltip.id);
            point.addEventListener('pointerenter', () => show(point));
            point.addEventListener('pointerleave', hide);
            point.addEventListener('focus', () => show(point));
            point.addEventListener('blur', hide);
            point.addEventListener('keydown', event => { if (event.key === 'Escape') hide(); });
        });
        chart.querySelector('.chart-scroll')?.addEventListener('scroll', hide, { passive: true });
        window.addEventListener('resize', hide, { passive: true });
    });
})();
