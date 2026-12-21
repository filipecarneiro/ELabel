// Confirmation lives here rather than in onsubmit, so a script-src 'self' policy cannot block it.
document.addEventListener('submit', function (event) {
    var message = event.target.getAttribute('data-confirm');

    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});

// Shows a block only while a select holds one value; without JavaScript the block stays visible.
document.querySelectorAll('[data-shown-by]').forEach(function (block) {
    var select = document.getElementById(block.getAttribute('data-shown-by'));

    if (!select) {
        console.error('No select for the block shown by', block.getAttribute('data-shown-by'));
        return;
    }

    function update() {
        block.classList.toggle('d-none', select.value !== block.getAttribute('data-shown-for'));
    }

    select.addEventListener('change', update);
    update();
});
