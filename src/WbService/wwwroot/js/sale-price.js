for (const button of document.querySelectorAll("[data-price-details]")) {
    const popover = new bootstrap.Popover(button, {
        container: document.body,
        customClass: "sale-price-popover",
        trigger: "manual",
        animation: false,
        placement: "auto",
        title: button.dataset.priceDetails || "Сумма от WB",
        html: true,
        content: () => button.nextElementSibling.content.firstElementChild.cloneNode(true)
    });

    let open = false;
    let pinned = false;
    let closeTimer;
    const isHovered = () => button.matches(":hover") ||
        document.getElementById(button.getAttribute("aria-describedby"))?.matches(":hover");
    const show = () => {
        clearTimeout(closeTimer);
        if (!open) {
            popover.show();
            open = true;
        }
    };
    const hide = () => {
        clearTimeout(closeTimer);
        popover.hide();
        open = pinned = false;
    };
    const scheduleHide = () => {
        clearTimeout(closeTimer);
        closeTimer = setTimeout(() => {
            if (!pinned && !isHovered() && !button.matches(":focus-visible")) hide();
        }, 160);
    };

    button.addEventListener("pointerenter", event => {
        if (event.pointerType !== "touch") show();
    });
    button.addEventListener("pointerleave", scheduleHide);
    button.addEventListener("focus", () => {
        if (button.matches(":focus-visible")) show();
    });
    button.addEventListener("blur", scheduleHide);
    button.addEventListener("click", () => {
        if (pinned) hide();
        else {
            show();
            pinned = true;
        }
    });
    button.addEventListener("inserted.bs.popover", () => {
        const tip = document.getElementById(button.getAttribute("aria-describedby"));
        tip.addEventListener("pointerenter", () => clearTimeout(closeTimer));
        tip.addEventListener("pointerleave", scheduleHide);
    });
    document.addEventListener("pointerdown", event => {
        if (open && !button.contains(event.target) &&
            !document.getElementById(button.getAttribute("aria-describedby"))?.contains(event.target)) hide();
    });
    document.addEventListener("keydown", event => {
        if (open && event.key === "Escape") hide();
    });
}
