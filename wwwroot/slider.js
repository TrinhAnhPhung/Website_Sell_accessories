// Slider functionality
class ImageSlider {
    constructor(containerSelector) {
        this.container = document.querySelector(containerSelector);
        if (!this.container) {
            console.warn('Slider container not found:', containerSelector);
            return;
        }
        
        this.slides = this.container.querySelectorAll('.slide');
        this.currentSlide = 0;
        this.slideInterval = null;
        this.autoPlayDelay = 5000;
        
        this.init();
    }
    
    init() {
        if (this.slides.length === 0) {
            console.warn('No slides found in slider');
            return;
        }
        
        this.createControls();
        this.createIndicators();
        this.showSlide(0);
        this.startAutoPlay();
        
        // Pause auto-play on hover
        this.container.addEventListener('mouseenter', () => this.stopAutoPlay());
        this.container.addEventListener('mouseleave', () => this.startAutoPlay());
    }
    
    createControls() {
        const prevBtn = document.createElement('button');
        prevBtn.className = 'slider-btn slider-btn-prev';
        prevBtn.innerHTML = '&#8249;';
        prevBtn.addEventListener('click', () => this.prevSlide());
        
        const nextBtn = document.createElement('button');
        nextBtn.className = 'slider-btn slider-btn-next';
        nextBtn.innerHTML = '&#8250;';
        nextBtn.addEventListener('click', () => this.nextSlide());
        
        this.container.appendChild(prevBtn);
        this.container.appendChild(nextBtn);
    }
    
    createIndicators() {
        if (this.slides.length <= 1) return;
        
        const indicators = document.createElement('div');
        indicators.className = 'slider-indicators';
        
        for (let i = 0; i < this.slides.length; i++) {
            const indicator = document.createElement('button');
            indicator.className = 'slider-indicator';
            indicator.addEventListener('click', () => this.goToSlide(i));
            indicators.appendChild(indicator);
        }
        
        this.container.appendChild(indicators);
    }
    
    showSlide(index) {
        // Hide all slides
        this.slides.forEach(slide => {
            slide.classList.remove('active');
            slide.style.display = 'none';
        });
        
        // Show current slide
        if (this.slides[index]) {
            this.slides[index].classList.add('active');
            this.slides[index].style.display = 'block';
        }
        
        // Update indicators
        const indicators = this.container.querySelectorAll('.slider-indicator');
        indicators.forEach((indicator, i) => {
            indicator.classList.toggle('active', i === index);
        });
        
        this.currentSlide = index;
    }
    
    nextSlide() {
        const next = (this.currentSlide + 1) % this.slides.length;
        this.showSlide(next);
    }
    
    prevSlide() {
        const prev = (this.currentSlide - 1 + this.slides.length) % this.slides.length;
        this.showSlide(prev);
    }
    
    goToSlide(index) {
        this.showSlide(index);
    }
    
    startAutoPlay() {
        this.stopAutoPlay();
        if (this.slides.length > 1) {
            this.slideInterval = setInterval(() => {
                this.nextSlide();
            }, this.autoPlayDelay);
        }
    }
    
    stopAutoPlay() {
        if (this.slideInterval) {
            clearInterval(this.slideInterval);
            this.slideInterval = null;
        }
    }
}

// Product carousel
class ProductCarousel {
    constructor(containerSelector) {
        this.container = document.querySelector(containerSelector);
        if (!this.container) return;
        
        this.track = this.container.querySelector('.carousel-track');
        this.items = this.container.querySelectorAll('.carousel-item');
        this.itemWidth = 250; // Default width + margin
        this.currentPosition = 0;
        this.maxPosition = Math.max(0, (this.items.length - 4) * this.itemWidth);
        
        this.init();
    }
    
    init() {
        if (this.items.length === 0) return;
        
        this.createControls();
        this.updateControls();
        
        // Touch/swipe support
        let startX = 0;
        let startY = 0;
        
        this.container.addEventListener('touchstart', (e) => {
            startX = e.touches[0].clientX;
            startY = e.touches[0].clientY;
        });
        
        this.container.addEventListener('touchend', (e) => {
            const endX = e.changedTouches[0].clientX;
            const endY = e.changedTouches[0].clientY;
            const deltaX = endX - startX;
            const deltaY = endY - startY;
            
            // Check if horizontal swipe
            if (Math.abs(deltaX) > Math.abs(deltaY) && Math.abs(deltaX) > 50) {
                if (deltaX > 0) {
                    this.prev();
                } else {
                    this.next();
                }
            }
        });
    }
    
    createControls() {
        const prevBtn = document.createElement('button');
        prevBtn.className = 'carousel-btn carousel-btn-prev';
        prevBtn.innerHTML = '&#8249;';
        prevBtn.addEventListener('click', () => this.prev());
        
        const nextBtn = document.createElement('button');
        nextBtn.className = 'carousel-btn carousel-btn-next';
        nextBtn.innerHTML = '&#8250;';
        nextBtn.addEventListener('click', () => this.next());
        
        this.container.appendChild(prevBtn);
        this.container.appendChild(nextBtn);
        
        this.prevBtn = prevBtn;
        this.nextBtn = nextBtn;
    }
    
    next() {
        if (this.currentPosition < this.maxPosition) {
            this.currentPosition += this.itemWidth;
            this.updatePosition();
        }
    }
    
    prev() {
        if (this.currentPosition > 0) {
            this.currentPosition -= this.itemWidth;
            this.updatePosition();
        }
    }
    
    updatePosition() {
        if (this.track) {
            this.track.style.transform = `translateX(-${this.currentPosition}px)`;
        }
        this.updateControls();
    }
    
    updateControls() {
        if (this.prevBtn) {
            this.prevBtn.disabled = this.currentPosition <= 0;
        }
        if (this.nextBtn) {
            this.nextBtn.disabled = this.currentPosition >= this.maxPosition;
        }
    }
}

// Initialize sliders when DOM is ready
document.addEventListener('DOMContentLoaded', function() {
    console.log('Slider.js loaded successfully');
    
    // Initialize main slider
    const mainSlider = new ImageSlider('.hero-slider');
    
    // Initialize product carousels
    const productCarousels = document.querySelectorAll('.product-carousel');
    productCarousels.forEach(carousel => {
        new ProductCarousel(`#${carousel.id}`);
    });
    
    // Initialize any other sliders
    const sliders = document.querySelectorAll('.image-slider');
    sliders.forEach(slider => {
        if (!slider.classList.contains('hero-slider')) {
            new ImageSlider(`#${slider.id}`);
        }
    });
});

// Export for use in other scripts
if (typeof module !== 'undefined' && module.exports) {
    module.exports = { ImageSlider, ProductCarousel };
}