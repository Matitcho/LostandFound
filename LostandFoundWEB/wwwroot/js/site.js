// Confirm dialogs: <form data-confirm="Are you sure?">
document.addEventListener('submit', function (e) {
    var msg = e.target.getAttribute && e.target.getAttribute('data-confirm');
    if (msg && !confirm(msg)) e.preventDefault();
});

// Live image preview: <input type="file" data-preview="#imgId">
document.addEventListener('change', function (e) {
    var input = e.target;
    if (!input.matches || !input.matches('input[type=file][data-preview]')) return;
    var img = document.querySelector(input.getAttribute('data-preview'));
    var file = input.files && input.files[0];
    if (img && file) {
        img.src = URL.createObjectURL(file);
        img.classList.remove('d-none');
    }
});
