document.addEventListener("DOMContentLoaded", function () {
    // Tự động hiển thị Toast thông báo
    document.querySelectorAll(".toast").forEach(function (toastEl) {
        const toast = new bootstrap.Toast(toastEl, { delay: 4500 });
        toast.show();
    });
});
