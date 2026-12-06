
document.addEventListener("DOMContentLoaded", function () {

    const tracks = document.querySelectorAll(
        "[data-gaming-track]"
    );

    tracks.forEach(function (track) {

        let isDragging = false;
        let startX = 0;
        let startScrollLeft = 0;
        let hasMoved = false;

        // Mouse drag
        track.addEventListener("mousedown", function (e) {

            if (e.button !== 0) return;

            isDragging = true;
            hasMoved = false;

            startX = e.pageX;
            startScrollLeft = track.scrollLeft;

            track.classList.add("is-dragging");

        });

        // Move products left or right
        window.addEventListener("mousemove", function (e) {

            if (!isDragging) return;

            e.preventDefault();

            const distance = e.pageX - startX;

            if (Math.abs(distance) > 4) {
                hasMoved = true;
            }

            track.scrollLeft =
                startScrollLeft - distance;

        });

        // Release mouse
        window.addEventListener("mouseup", function () {

            if (!isDragging) return;

            isDragging = false;

            track.classList.remove("is-dragging");

        });

        // Prevent accidental image dragging
        track.querySelectorAll("img").forEach(function (img) {

            img.addEventListener("dragstart", function (e) {
                e.preventDefault();
            });

        });

        // Touch swipe for mobile
        let touchStartX = 0;
        let touchScrollLeft = 0;

        track.addEventListener("touchstart", function (e) {

            touchStartX = e.touches[0].pageX;
            touchScrollLeft = track.scrollLeft;

        }, { passive: true });

        track.addEventListener("touchmove", function (e) {

            const distance =
                e.touches[0].pageX - touchStartX;

            track.scrollLeft =
                touchScrollLeft - distance;

        }, { passive: true });

    });

});
