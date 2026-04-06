document.addEventListener("DOMContentLoaded", function () {
    const successInput = document.getElementById("successTrigger");
    const errorInput = document.getElementById("errorTrigger");

    const successMsg = successInput ? successInput.value : "";
    const errorMsg = errorInput ? errorInput.value : "";

    if (successMsg || errorMsg) {
        const toastEl = document.getElementById("notlToast");
        const header = document.getElementById("toastHeader");
        const icon = document.getElementById("toastIcon");
        const title = document.getElementById("toastTitle");
        const messageBody = document.getElementById("toastMessage");

        if (toastEl && header && icon && title && messageBody) {
            if (successMsg.trim() !== "") {
                header.className = "toast-header toast-header-success text-white";
                icon.className = "fa-solid fa-circle-check me-2";
                title.innerText = "Success";
                messageBody.innerText = successMsg;
            }
            else if (errorMsg.trim() !== "") {
                header.className = "toast-header toast-header-error text-white";
                icon.className = "fa-solid fa-circle-exclamation me-2";
                title.innerText = "Error";
                messageBody.innerText = errorMsg;
            }

            const toast = new bootstrap.Toast(toastEl, { autohide: true, delay: 5000 });
            toast.show();
        }
    }
});