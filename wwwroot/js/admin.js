// Confirmation lives here rather than in onsubmit, so a script-src 'self' policy cannot block it.
document.addEventListener('submit', function (event) {
    var message = event.target.getAttribute('data-confirm');

    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});
