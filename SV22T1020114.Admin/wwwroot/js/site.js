// Hiển thị ảnh được chọn từ input file lên thẻ img
// (Thẻ input có thuộc tính data-img-preview trỏ đến id của thẻ img dung để hiển thị ảnh)
function previewImage(input) {
    if (!input.files || !input.files[0]) return;

    const previewId = input.dataset.imgPreview; // lấy data-img-preview
    if (!previewId) return;

    const img = document.getElementById(previewId);
    if (!img) return;

    const reader = new FileReader();
    reader.onload = function (e) {
        img.src = e.target.result;
    };
    reader.readAsDataURL(input.files[0]);
}

// Tìm kiếm phân trang bằng AJAX
function paginationSearch(event, form, page) {
    if (event) event.preventDefault();
    if (!form) return;

    const url = form.action;
    const method = (form.method || "GET").toUpperCase();
    const targetId = form.dataset.target;

    const formData = new FormData(form);
    formData.append("page", page);

    let fetchUrl = url;
    if (method === "GET") {
        // Build URL robustly (preserve existing query params like area=Admin)
        try {
            // Build from base path but preserve/normalize any existing query-like fragment
            const parts = url.split('?');
            const baseOnly = parts[0];
            const u = new URL(baseOnly, window.location.origin);

            // preserve existing query-like fragments (some actions incorrectly contain '?' inside)
            if (parts.length > 1) {
                // join all parts after first and replace extra '?' with '&'
                const rawQ = parts.slice(1).join('?').replace(/\?/g, '&');
                const pairs = rawQ.split('&').filter(p => p.indexOf('=') >= 0);
                pairs.forEach(p => {
                    const kv = p.split('=');
                    const k = decodeURIComponent(kv[0] || '').trim();
                    const v = decodeURIComponent((kv[1] || '')).trim();
                    if (k) u.searchParams.set(k, v);
                });
            }

            // add form values (override existing keys)
            for (const pair of formData.entries()) {
                u.searchParams.set(pair[0], pair[1]);
            }
            fetchUrl = u.toString();
        } catch (e) {
            // fallback
            const params = new URLSearchParams(formData).toString();
            const sep = url.indexOf('?') >= 0 ? '&' : '?';
            fetchUrl = url + sep + params;
        }
    }

    let targetEl = null;
    if (targetId) {
        targetEl = document.getElementById(targetId);
        if (targetEl) {
            targetEl.innerHTML = `
                <div class="text-center py-4">
                    <span>Đang tải dữ liệu...</span>
                </div>`;
        }
    }

    // Debug: ensure Status param present when client-side FormData has issues
    try {
        const udbg = new URL(fetchUrl);
        const statusEl = form.querySelector('[name="Status"]');
        if (statusEl) {
            udbg.searchParams.set('Status', statusEl.value);
            fetchUrl = udbg.toString();
        }
    } catch (e) { }

    console.log('paginationSearch ->', fetchUrl);

    fetch(fetchUrl, {
        method: method,
        body: method === "GET" ? null : formData
    })
        .then(res => res.text())
        .then(html => {
            if (targetEl) {
                targetEl.innerHTML = html;
            }
        })
        .catch(() => {
            if (targetEl) {
                targetEl.innerHTML = `
                <div class="text-danger">
                    Không tải được dữ liệu
                </div>`;
            }
        });
}

// Mở modal và load nội dung từ link vào modal
(function () {
    //dialogModal là id của modal dùng chung đuơc định nghĩa trong _Layout.cshtml
    const modalEl = document.getElementById("dialogModal");
    if (!modalEl) return;

    const modalContent = modalEl.querySelector(".modal-content");

    // Clear nội dung khi modal đóng
    modalEl.addEventListener('hidden.bs.modal', function () {
        modalContent.innerHTML = '';
    });

    window.openModal = function (event, link) {
        if (!link) return;
        if (event) event.preventDefault();

        const url = link.getAttribute("href");

        // Hiển thị loading
        modalContent.innerHTML = `
            <div class="modal-body text-center py-5">
                <span>Đang tải dữ liệu...</span>
            </div>`;

        // Khởi tạo modal (chỉ tạo 1 lần)
        let modal = bootstrap.Modal.getInstance(modalEl);
        if (!modal) {
            modal = new bootstrap.Modal(modalEl, {
                backdrop: 'static',
                keyboard: false
            });
        }

        modal.show();

        // Load nội dung
        fetch(url)
            .then(res => res.text())
            .then(html => {
                // Insert HTML
                modalContent.innerHTML = html;
                // Execute any inline scripts in the loaded partial
                // (scripts added via innerHTML aren't run automatically)
                const scripts = modalContent.querySelectorAll('script');
                scripts.forEach(oldScript => {
                    const newScript = document.createElement('script');
                    // copy attributes
                    for (let i = 0; i < oldScript.attributes.length; i++) {
                        const attr = oldScript.attributes[i];
                        newScript.setAttribute(attr.name, attr.value);
                    }
                    newScript.text = oldScript.innerHTML;
                    oldScript.parentNode.replaceChild(newScript, oldScript);
                });
            })
            .catch(() => {
                modalContent.innerHTML = `
                    <div class="modal-body text-danger">
                        Không tải được dữ liệu
                    </div>`;
            });
    };
})();

// Generic handler: intercept submits from forms loaded into modal that have class 'ajax-modal-form'
(function () {
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || !form.classList) return;
        if (!form.classList.contains('ajax-modal-form')) return;
        e.preventDefault();

        var action = form.getAttribute('action') || window.location.href;
        var submitBtn = form.querySelector('button[type=submit]');
        var resultEl = form.querySelector('.modal-result');
        if (submitBtn) {
            submitBtn.disabled = true;
            var originalHtml = submitBtn.innerHTML;
            submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Đang xử lý';
        }

        var formData = new FormData(form);

        fetch(action, {
            method: 'POST',
            body: formData,
            credentials: 'same-origin'
        })
            .then(function (res) {
                // try parse JSON, otherwise return text
                return res.text().then(function (text) {
                    try { return JSON.parse(text); } catch { return text; }
                });
            })
            .then(function (data) {
                if (data && typeof data === 'object' && data.Code && data.Code > 0) {
                    try { var modalEl = document.getElementById('dialogModal'); var modalInstance = bootstrap.Modal.getInstance(modalEl); if (modalInstance) modalInstance.hide(); } catch { }
                    setTimeout(function () { location.reload(); }, 250);
                } else if (typeof data === 'string') {
                    // server returned HTML/text — show it (likely happened because antiforgery failed or redirect)
                    if (resultEl) resultEl.innerHTML = '<div class="alert alert-danger">' + data + '</div>';
                    else console.log(data);
                } else {
                    if (resultEl) resultEl.innerHTML = '<div class="alert alert-danger">' + (data?.Message || 'Xử lý không thành công') + '</div>';
                }
            })
            .catch(function () {
                if (resultEl) resultEl.innerHTML = '<div class="alert alert-danger">Lỗi khi gửi yêu cầu</div>';
            })
            .finally(function () {
                if (submitBtn) {
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = originalHtml;
                }
            });
    });
})();




