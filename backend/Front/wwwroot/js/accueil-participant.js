window.setupAccueilParticipant = function () {

    // --- Logique du SLIDER HERO ---
    (function () {
        const sliderContainer = document.getElementById('heroSlider');
        if (!sliderContainer) return;

        let currentSlide = 0;
        const slides = sliderContainer.querySelectorAll('.slide');

        const showSlide = (n) => {
            slides[currentSlide].classList.remove('active');
            currentSlide = (n + slides.length) % slides.length;
            slides[currentSlide].classList.add('active');
        };

        // Auto-rotation
        let slideInterval = setInterval(() => {
            showSlide(currentSlide + 1);
        }, 5000);

        // Navigation (précédent/suivant)
        document.querySelector('.slider-nav.next').addEventListener('click', () => {
            clearInterval(slideInterval);
            showSlide(currentSlide + 1);
        });
        document.querySelector('.slider-nav.prev').addEventListener('click', () => {
            clearInterval(slideInterval);
            showSlide(currentSlide - 1);
        });
    })();

    // --- Logique du COMPTEUR (Animation des stats) ---
    (function () {
        const counterGrid = document.getElementById('counterGrid');
        if (!counterGrid) return;

        // Utilise l'Intersection Observer pour déclencher l'animation quand l'élément est visible
        const observer = new IntersectionObserver((entries, observer) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const counterElements = entry.target.querySelectorAll('.stat-counter');
                    counterElements.forEach(counter => {
                        const target = +counter.getAttribute('data-target');
                        const suffix = counter.getAttribute('data-suffix') || '';

                        const updateCount = () => {
                            let count = +counter.textContent;
                            const increment = target / 150;

                            if (count < target) {
                                counter.textContent = Math.ceil(count + increment);
                                setTimeout(updateCount, 1);
                            } else {
                                counter.textContent = target + suffix;
                            }
                        };
                        updateCount();
                    });
                    // Une fois l'animation lancée, on arrête d'observer
                    observer.unobserve(counterGrid);
                }
            });
        }, { threshold: 0.5 });

        if (counterGrid) {
            observer.observe(counterGrid);
        }
    })();
};