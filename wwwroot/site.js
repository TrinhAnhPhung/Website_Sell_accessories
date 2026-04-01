// Site-wide JavaScript functionality
document.addEventListener('DOMContentLoaded', function() {
    console.log('Site.js loaded successfully');
    
    // Initialize tooltips if Bootstrap is available
    if (typeof bootstrap !== 'undefined') {
        var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
            return new bootstrap.Tooltip(tooltipTriggerEl);
        });
    }
    
    // Initialize modals if Bootstrap is available
    if (typeof bootstrap !== 'undefined') {
        var modalTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="modal"]'));
        modalTriggerList.forEach(function(modalTriggerEl) {
            modalTriggerEl.addEventListener('click', function() {
                var target = modalTriggerEl.getAttribute('data-bs-target');
                if (target) {
                    var modal = new bootstrap.Modal(document.querySelector(target));
                    modal.show();
                }
            });
        });
    }

    // Add loading state to forms
    const forms = document.querySelectorAll('form');
    forms.forEach(form => {
        form.addEventListener('submit', function() {
            const submitBtn = form.querySelector('button[type="submit"]');
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Loading...';
            }
        });
    });

    // Add confirmation to delete actions
    const deleteLinks = document.querySelectorAll('a[href*="delete"], button[onclick*="delete"]');
    deleteLinks.forEach(link => {
        link.addEventListener('click', function(e) {
            if (!confirm('Bạn có chắc chắn muốn xóa không?')) {
                e.preventDefault();
                return false;
            }
        });

    initNotificationCenter();
});
    });

    initNotificationCenter();
});
});

    initNotificationCenter();
});

// Utility functions
function showAlert(message, type = 'info') {
    const alertDiv = document.createElement('div');
    alertDiv.className = `alert alert-${type} alert-dismissible fade show`;
    alertDiv.innerHTML = `
        ${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    
    const container = document.querySelector('.container-fluid') || document.body;
    container.insertBefore(alertDiv, container.firstChild);
    
    // Auto dismiss after 5 seconds
    setTimeout(() => {
        if (alertDiv && alertDiv.parentNode) {
            alertDiv.remove();
        }
    }, 5000);
}

function formatCurrency(amount) {
    return new Intl.NumberFormat('vi-VN', {
        style: 'currency',
        currency: 'VND'
    }).format(amount);
}

// AJAX helper function
function makeRequest(url, method = 'GET', data = null) {
    const options = {
        method: method,
        headers: {
            'Content-Type': 'application/json',
            'X-Requested-With': 'XMLHttpRequest'
        }
    };
    
    if (data && method !== 'GET') {
        options.body = JSON.stringify(data);
    }
    
    return fetch(url, options)
        .then(response => {
            if (!response.ok) {
                throw new Error('Network response was not ok');
            }
            return response.json();
        })
        .catch(error => {
            console.error('Request failed:', error);
            showAlert('Có lỗi xảy ra. Vui lòng thử lại.', 'danger');
            throw error;
        });
}

function initNotificationCenter() {
    const root = document.querySelector('[data-notification-root]');
    if (!root) {
        return;
    }

    const bell = root.querySelector('[data-notification-bell]');
    const dropdown = root.querySelector('[data-notification-dropdown]');
    const badge = root.querySelector('[data-notification-count]');
    const list = root.querySelector('[data-notification-list]');
    const loader = root.querySelector('[data-notification-loader]');
    const emptyState = root.querySelector('[data-notification-empty]');
    const markAllBtn = root.querySelector('[data-notification-mark-all]');

    const endpoints = {
        latest: root.getAttribute('data-latest-url'),
        unread: root.getAttribute('data-unread-url'),
        markRead: root.getAttribute('data-mark-read-url'),
        markAll: root.getAttribute('data-mark-all-url')
    };

    const csrfToken = document.querySelector('meta[name="request-verification-token"]')?.getAttribute('content');
    const state = { isOpen: false, hasFetched: false, lastUnreadCount: 0, pending: false };
    const emptyTemplate = emptyState ? emptyState.cloneNode(true) : null;
    if (emptyState) {
        emptyState.remove();
    }
    if (emptyTemplate && list) {
        list.appendChild(emptyTemplate.cloneNode(true));
    }

    const requestJson = async (url, options = {}) => {
        if (!url) {
            return null;
        }

        const method = options.method || 'GET';
        const headers = Object.assign({
            'Accept': 'application/json',
            'X-Requested-With': 'XMLHttpRequest'
        }, options.headers || {});

        if (options.body) {
            headers['Content-Type'] = 'application/json';
        }

        if (csrfToken && method !== 'GET') {
            headers['RequestVerificationToken'] = csrfToken;
        }

        const response = await fetch(url, {
            method,
            headers,
            credentials: 'same-origin',
            body: options.body ? JSON.stringify(options.body) : undefined
        });

        if (!response.ok) {
            throw new Error('Request failed');
        }

        return response.json();
    };

    const updateBadge = (count) => {
        if (!badge) {
            return;
        }

        if (count > 0) {
            badge.textContent = count > 9 ? '9+' : count;
            badge.classList.remove('is-hidden');
        } else {
            badge.classList.add('is-hidden');
        }
    };

    const showLoader = (show) => {
        if (!loader) {
            return;
        }
        loader.classList.toggle('is-visible', !!show);
    };

    const renderNotifications = (items = []) => {
        if (!list) {
            return;
        }

        list.innerHTML = '';

        if (!items.length) {
            if (emptyTemplate) {
                list.appendChild(emptyTemplate.cloneNode(true));
            }
            return;
        }

        const fragment = document.createDocumentFragment();
        items.forEach(item => {
            const wrapper = document.createElement('div');
            wrapper.className = 'notification-item' + (item.isRead ? '' : ' unread');
            wrapper.dataset.notificationId = item.id;
            if (item.actionUrl) {
                wrapper.dataset.actionUrl = item.actionUrl;
            }

            const icon = document.createElement('div');
            icon.className = 'notification-item__icon';
            icon.innerHTML = '<i class="ri-shopping-bag-3-line"></i>';

            const body = document.createElement('div');
            body.className = 'notification-item__body';

            const title = document.createElement('p');
            title.className = 'notification-item__title';
            title.textContent = item.title;

            const message = document.createElement('p');
            message.className = 'notification-item__message';
            message.textContent = item.message;

            const time = document.createElement('span');
            time.className = 'notification-item__time';
            time.textContent = formatNotificationTime(item.createdAt, item.createdDate);

            body.appendChild(title);
            body.appendChild(message);
            body.appendChild(time);

            wrapper.appendChild(icon);
            wrapper.appendChild(body);
            fragment.appendChild(wrapper);
        });

        list.appendChild(fragment);
    };

    const fetchUnreadCount = async () => {
        if (!endpoints.unread) {
            return;
        }

        try {
            const data = await requestJson(endpoints.unread);
            if (data?.success) {
                if (data.unread > state.lastUnreadCount && typeof window.showToast === 'function') {
                    window.showToast('Bạn có thông báo mới! ✨', 'success');
                }
                state.lastUnreadCount = data.unread;
                updateBadge(data.unread);
            }
        } catch (error) {
            console.warn('Cannot fetch unread notifications', error);
        }
    };

    const fetchLatestNotifications = async () => {
        if (!endpoints.latest || state.pending) {
            return;
        }

        state.pending = true;
        showLoader(true);
        try {
            const data = await requestJson(endpoints.latest);
            if (data?.success) {
                state.hasFetched = true;
                updateBadge(data.unread || 0);
                renderNotifications(data.items || []);
            }
        } catch (error) {
            console.warn('Cannot load notifications', error);
        } finally {
            showLoader(false);
            state.pending = false;
        }
    };

    const markNotificationAsRead = async (notificationId, itemEl) => {
        if (!notificationId || !endpoints.markRead) {
            return;
        }

        try {
            await requestJson(endpoints.markRead, {
                method: 'POST',
                body: { notificationId }
            });
            itemEl?.classList.remove('unread');
            await fetchUnreadCount();
        } catch (error) {
            console.warn('Cannot mark notification as read', error);
        }
    };

    const markAllNotifications = async () => {
        if (!endpoints.markAll) {
            return;
        }

        markAllBtn?.classList.add('is-loading');
        try {
            await requestJson(endpoints.markAll, { method: 'POST', body: {} });
            document.querySelectorAll('.notification-item.unread').forEach(item => item.classList.remove('unread'));
            updateBadge(0);
        } catch (error) {
            console.warn('Cannot mark all notifications as read', error);
        } finally {
            markAllBtn?.classList.remove('is-loading');
        }
    };

    const toggleDropdown = (forceOpen) => {
        const shouldOpen = typeof forceOpen === 'boolean' ? forceOpen : !state.isOpen;
        state.isOpen = shouldOpen;
        dropdown?.classList.toggle('is-visible', shouldOpen);
        if (shouldOpen && !state.hasFetched) {
            fetchLatestNotifications();
        }
    };

    const handleOutside = (event) => {
        if (!state.isOpen) {
            return;
        }
        if (!root.contains(event.target)) {
            toggleDropdown(false);
        }
    };

    list?.addEventListener('click', async (event) => {
        const item = event.target.closest('.notification-item');
        if (!item) {
            return;
        }

        const notificationId = parseInt(item.dataset.notificationId, 10);
        const targetUrl = item.dataset.actionUrl;
        await markNotificationAsRead(notificationId, item);
        if (targetUrl) {
            window.location.href = targetUrl;
        }
    });

    bell?.addEventListener('click', (event) => {
        event.preventDefault();
        toggleDropdown(!state.isOpen);
        if (!state.isOpen) {
            return;
        }
        fetchLatestNotifications();
    });

    markAllBtn?.addEventListener('click', (event) => {
        event.preventDefault();
        markAllNotifications();
    });

    document.addEventListener('click', handleOutside);
    fetchUnreadCount();
    setInterval(fetchUnreadCount, 60000);
}

function formatNotificationTime(isoString, fallbackDisplay) {
    if (!isoString) {
        return fallbackDisplay || '';
    }

    const parsed = new Date(isoString);
    if (Number.isNaN(parsed.getTime())) {
        return fallbackDisplay || isoString;
    }

    const diffMs = Date.now() - parsed.getTime();
    const diffMinutes = Math.floor(diffMs / 60000);
    if (diffMinutes < 1) {
        return 'Vừa xong';
    }
    if (diffMinutes < 60) {
        return `${diffMinutes} phút trước`;
    }

    const diffHours = Math.floor(diffMinutes / 60);
    if (diffHours < 24) {
        return `${diffHours} giờ trước`;
    }

    return parsed.toLocaleString('vi-VN', {
        hour: '2-digit',
        minute: '2-digit',
        day: '2-digit',
        month: '2-digit'
    });
}
