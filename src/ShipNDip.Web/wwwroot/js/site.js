// ShipNDip — small progressive enhancements. Every page also works without JavaScript.
(function () {
    "use strict";

    // Toasts: auto-hide after a few seconds, or on click of the close button.
    document.querySelectorAll(".toast").forEach(function (toast) {
        var hide = function () {
            toast.classList.add("hide");
            setTimeout(function () { toast.remove(); }, 300);
        };
        var btn = toast.querySelector("button");
        if (btn) btn.addEventListener("click", hide);
        setTimeout(hide, 5000);
    });

    // Confirm before destructive actions: <form data-confirm="Are you sure?">
    document.addEventListener("submit", function (e) {
        var form = e.target;
        var message = form.getAttribute("data-confirm");
        if (message && !window.confirm(message)) e.preventDefault();
    });

    // Quantity steppers: <div class="qty"><button data-step="-1">…<input>…<button data-step="1">
    document.querySelectorAll(".qty").forEach(function (box) {
        var input = box.querySelector("input");
        box.querySelectorAll("[data-step]").forEach(function (btn) {
            btn.addEventListener("click", function () {
                var min = parseInt(input.min || "1", 10);
                var max = parseInt(input.max || "99", 10);
                var next = (parseInt(input.value, 10) || min) + parseInt(btn.dataset.step, 10);
                input.value = Math.min(max, Math.max(min, next));
                if (box.hasAttribute("data-autosubmit")) box.closest("form").submit();
            });
        });
    });

    // Elements that submit their form as soon as they change (sort dropdown, shipping options).
    document.querySelectorAll("[data-autosubmit-change]").forEach(function (el) {
        el.addEventListener("change", function () {
            var form = el.form || el.closest("form");
            if (el.dataset.autosubmitChange) {
                var intent = document.createElement("input");
                intent.type = "hidden";
                intent.name = "intent";
                intent.value = el.dataset.autosubmitChange;
                form.appendChild(intent);
            }
            // Skip client-side validation: this is only a recalculation.
            form.noValidate = true;
            HTMLFormElement.prototype.submit.call(form);
        });
    });

    // Mobile search toggle.
    var searchToggle = document.querySelector(".search-toggle");
    if (searchToggle) {
        searchToggle.addEventListener("click", function () {
            var header = document.querySelector(".site-header");
            header.classList.toggle("search-open");
            var input = header.querySelector(".search input");
            if (header.classList.contains("search-open") && input) input.focus();
        });
    }

    // Admin sidebar toggle (mobile).
    document.querySelectorAll("[data-toggle-side]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            document.querySelector(".admin").classList.toggle("side-open");
        });
    });

    // Close any open dropdown when clicking elsewhere.
    document.addEventListener("click", function (e) {
        document.querySelectorAll("details.dropdown[open]").forEach(function (d) {
            if (!d.contains(e.target)) d.removeAttribute("open");
        });
    });

    // Live preview for image uploads in the admin product form.
    var fileInput = document.querySelector("[data-image-preview]");
    if (fileInput) {
        fileInput.addEventListener("change", function () {
            var file = fileInput.files && fileInput.files[0];
            var target = document.querySelector(fileInput.dataset.imagePreview);
            if (!file || !target) return;
            var img = document.createElement("img");
            img.alt = "Preview";
            img.src = URL.createObjectURL(file);
            target.innerHTML = "";
            target.appendChild(img);
        });
    }

    // On phones the shop filters start collapsed so products are visible first.
    var filters = document.querySelector("details.filters");
    if (filters && window.matchMedia("(max-width: 900px)").matches) filters.removeAttribute("open");

    // Animate dashboard bars into place.
    document.querySelectorAll(".bar-fill[data-height]").forEach(function (bar) {
        requestAnimationFrame(function () { bar.style.height = bar.dataset.height; });
    });
})();
