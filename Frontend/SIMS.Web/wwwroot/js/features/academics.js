(() => {
    document.querySelectorAll('[data-reference-picker]').forEach(picker => {
        const select = picker.querySelector('select');
        const input = picker.querySelector('input[type="search"]');
        const button = picker.querySelector('[data-reference-find]');
        const status = picker.querySelector('[role="status"]');
        input.addEventListener('keydown', event => { if (event.key === 'Enter') { event.preventDefault(); button.click(); } });
        button.addEventListener('click', async () => {
            const query = input.value.trim();
            if (query.length > 128) { status.textContent = 'Từ khóa tối đa 128 ký tự.'; return; }
            const selected = select.value;
            button.disabled = true; status.textContent = 'Đang tìm…';
            try {
                const params = new URLSearchParams({ kind: picker.dataset.kind, query });
                if (picker.dataset.except) params.set('exceptId', picker.dataset.except);
                if (selected) params.set('currentId', selected);
                const response = await fetch((picker.dataset.endpoint || '/Admin/Courses/References') + '?' + params, { redirect: 'error', headers: { Accept: 'application/json' } });
                if (!response.ok) throw new Error('reference');
                const rows = await response.json();
                select.replaceChildren(new Option('Không chọn', ''));
                rows.forEach(row => select.add(new Option(row.label + (row.available ? '' : ' (không khả dụng)'), row.id)));
                select.value = selected;
                status.textContent = rows.length ? 'Đã tải kết quả. Chọn mục phù hợp; thay đổi có hiệu lực khi gửi form.' : 'Không có kết quả phù hợp.';
            } catch { status.textContent = 'Không tải được tham chiếu. Kiểm tra phiên đăng nhập hoặc thử lại.'; }
            finally { button.disabled = false; }
        });
    });
})();
