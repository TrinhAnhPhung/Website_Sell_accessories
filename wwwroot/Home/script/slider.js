document.addEventListener('DOMContentLoaded', function () {
    const slides = document.querySelectorAll('.slide');
    const dots = document.querySelectorAll('.dot');
    const prevBtn = document.querySelector('.slider-btn.prev');
    const nextBtn = document.querySelector('.slider-btn.next');
    const mainSlider = document.querySelector('.main-slider');

    // Kiểm tra các phần tử có tồn tại không
    if (!slides.length || !mainSlider) {
        console.error('Slider elements not found');
        return;
    }

    let currentSlide = 0;
    let autoSlideInterval;

    function showSlide(index) {
        slides.forEach(slide => slide.classList.remove('active'));
        dots.forEach(dot => dot.classList.remove('active'));

        if (index >= slides.length) {
            currentSlide = 0;
        } else if (index < 0) {
            currentSlide = slides.length - 1;
        } else {
            currentSlide = index;
        }

        slides[currentSlide].classList.add('active');
        if (dots[currentSlide]) {
            dots[currentSlide].classList.add('active');
        }
    }

    function nextSlide() {
        showSlide(currentSlide + 1);
    }

    function prevSlide() {
        showSlide(currentSlide - 1);
    }

    function startAutoSlide() {
        autoSlideInterval = setInterval(nextSlide, 4000);
    }

    function stopAutoSlide() {
        clearInterval(autoSlideInterval);
    }

    // Event listeners với kiểm tra null
    if (nextBtn) {
        nextBtn.addEventListener('click', () => {
            nextSlide();
            stopAutoSlide();
            startAutoSlide();
        });
    }

    if (prevBtn) {
        prevBtn.addEventListener('click', () => {
            prevSlide();
            stopAutoSlide();
            startAutoSlide();
        });
    }

    dots.forEach((dot, index) => {
        dot.addEventListener('click', () => {
            showSlide(index);
            stopAutoSlide();
            startAutoSlide();
        });
    });

    // Pause on hover
    mainSlider.addEventListener('mouseenter', stopAutoSlide);
    mainSlider.addEventListener('mouseleave', startAutoSlide);

    // Start auto slide
    startAutoSlide();

    // Collections Carousel
    const collectionItems = document.querySelectorAll('.collection-item');
    const prevCollectionBtn = document.querySelector('.prev-collection');
    const nextCollectionBtn = document.querySelector('.next-collection');
    const collectionsTrack = document.querySelector('.collections-track');

    if (collectionItems.length > 0 && collectionsTrack) {
        let currentCollection = 0;
        const itemsPerView = 3; // Hiển thị 3 items mỗi lần
        const totalCollections = collectionItems.length;
        const scrollStep = 1; // Scroll 1 item mỗi lần (có thể đổi thành itemsPerView để scroll 3 items)

        function getItemWidth() {
            if (collectionItems[0]) {
                const width = collectionItems[0].offsetWidth;
                const gap = 20; // gap giữa các items
                return width + gap;
            }
            return 0;
        }

        function updateCarousel() {
            const itemWidth = getItemWidth();
            const maxScroll = Math.max(0, (totalCollections - itemsPerView) * itemWidth);
            const translateX = -currentCollection * itemWidth;
            collectionsTrack.style.transform = `translateX(${Math.min(translateX, -maxScroll)}px)`;
            
            // Cập nhật trạng thái nút
            if (prevCollectionBtn) {
                prevCollectionBtn.disabled = currentCollection === 0;
            }
            if (nextCollectionBtn) {
                const maxIndex = Math.max(0, totalCollections - itemsPerView);
                nextCollectionBtn.disabled = currentCollection >= maxIndex;
            }
        }

        function nextCollection() {
            const maxIndex = Math.max(0, totalCollections - itemsPerView);
            if (currentCollection < maxIndex) {
                currentCollection = Math.min(currentCollection + scrollStep, maxIndex);
            } else {
                currentCollection = 0; // Quay lại đầu
            }
            updateCarousel();
        }

        function prevCollection() {
            const maxIndex = Math.max(0, totalCollections - itemsPerView);
            if (currentCollection > 0) {
                currentCollection = Math.max(currentCollection - scrollStep, 0);
            } else {
                currentCollection = maxIndex; // Quay lại cuối
            }
            updateCarousel();
        }

        if (nextCollectionBtn) {
            nextCollectionBtn.addEventListener('click', nextCollection);
        }

        if (prevCollectionBtn) {
            prevCollectionBtn.addEventListener('click', prevCollection);
        }

        // Auto slide collections (optional - every 5 seconds)
        let autoCollectionInterval = setInterval(nextCollection, 5000);

        // Pause on hover
        const collectionsCarousel = document.querySelector('.collections-carousel');
        if (collectionsCarousel) {
            collectionsCarousel.addEventListener('mouseenter', () => {
                clearInterval(autoCollectionInterval);
            });

            collectionsCarousel.addEventListener('mouseleave', () => {
                autoCollectionInterval = setInterval(nextCollection, 5000);
            });
        }

        // Khởi tạo vị trí ban đầu
        updateCarousel();

        // Xử lý resize window để tính lại width
        let resizeTimeout;
        window.addEventListener('resize', () => {
            clearTimeout(resizeTimeout);
            resizeTimeout = setTimeout(() => {
                updateCarousel();
            }, 250);
        });
    }
});