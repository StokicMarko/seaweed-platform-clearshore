window.addEventListener("scroll", () => {
    document.body.classList.toggle("is-scrolled", window.scrollY > 0);
});
