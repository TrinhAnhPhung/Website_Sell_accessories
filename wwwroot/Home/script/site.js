// ====== MEGA MENU AUTO-BUILDER & MOBILE TOGGLE ======
(function () {
    const PLACEHOLDER_COLS = [
        {
            title: 'Danh mục',
            items: ['Mục A', 'Mục B', 'Mục C', 'Mục D', 'Mục E', 'Mục F']
        },
        {
            title: 'Chủ đề',
            items: ['Gợi ý 1', 'Gợi ý 2', 'Gợi ý 3', 'Gợi ý 4', 'Gợi ý 5', 'Gợi ý 6']
        }
    ];

    function createPlaceholderMega(titleText) {
        const wrap = document.createElement('div');
        wrap.className = 'mega-menu';

        // 2 cột link
        PLACEHOLDER_COLS.forEach(col => {
            const colEl = document.createElement('div');
            colEl.className = 'mega-col';

            const h = document.createElement('h4');
            h.textContent = col.title;
            colEl.appendChild(h);

            const ul = document.createElement('ul');
            ul.className = 'mega-list';

            col.items.forEach(t => {
                const li = document.createElement('li');
                const a = document.createElement('a');
                a.href = '#';
                a.textContent = t;
                li.appendChild(a);
                ul.appendChild(li);
            });

            colEl.appendChild(ul);
            wrap.appendChild(colEl);
        });

        // Cột banner
        const banner = document.createElement('div');
        banner.className = 'mega-col mega-banner';

        const hero = document.createElement('div');
        hero.className = 'mega-hero';
        hero.innerHTML = `
      <span class="mega-badge">NEW</span>
      <h3>${titleText || 'Khám phá'}</h3>
      <p>Sưu tập mới – Ưu đãi giới hạn</p>
      <a href="#" class="mega-cta">Xem ngay</a>
    `;
        banner.appendChild(hero);
        wrap.appendChild(banner);

        return wrap;
    }

    // Tự gắn mega cho các item chưa có
    document.querySelectorAll('.category-nav .nav-item.has-mega').forEach(item => {
        const hasMega = item.querySelector('.mega-menu');
        if (!hasMega) {
            const title = (item.querySelector('a')?.textContent || '').trim();
            item.appendChild(createPlaceholderMega(title));
        }
    });

    // Mobile: click để mở/đóng
    const isTouch = () => window.matchMedia('(max-width: 1024px)').matches;

    function closeAll() {
        document.querySelectorAll('.category-nav .nav-item.has-mega.open')
            .forEach(el => el.classList.remove('open'));
    }

    document.querySelectorAll('.category-nav .nav-item.has-mega > a').forEach(a => {
        a.addEventListener('click', function (e) {
            if (!isTouch()) return; // desktop dùng hover
            e.preventDefault();
            const parent = this.closest('.nav-item.has-mega');
            const opened = parent.classList.contains('open');
            closeAll();
            if (!opened) parent.classList.add('open');
        });
    });

    // Click ngoài để đóng
    document.addEventListener('click', function (e) {
        if (!isTouch()) return;
        const nav = document.querySelector('.category-nav');
        if (nav && !nav.contains(e.target)) closeAll();
    });
})();
