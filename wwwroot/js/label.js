(function () {
    'use strict';

    // Language: the form works without JavaScript through its button. With JavaScript the button is hidden
    // and the page changes on a pick with the pointer, on Enter, or on leaving the list, but never on the
    // arrow keys, which browsers let change a closed list one option at a time (WCAG 3.2.2).
    function enhanceLanguageForm(form) {
        var select = form.querySelector('select');
        var button = form.querySelector('button');
        var initial = select.value;
        var byKeyboard = false;

        function submitIfChanged() {
            if (select.value !== initial) {
                form.submit();
            }
        }

        button.classList.add('d-none');

        select.addEventListener('pointerdown', function () {
            byKeyboard = false;
        });

        select.addEventListener('keydown', function (event) {
            if (event.key === 'Enter') {
                event.preventDefault();
                submitIfChanged();
                return;
            }
            byKeyboard = true;
        });

        select.addEventListener('change', function () {
            if (!byKeyboard) {
                submitIfChanged();
            }
        });

        select.addEventListener('blur', submitIfChanged);
    }

    document.addEventListener('DOMContentLoaded', function () {
        var form = document.getElementById('formLanguage');
        if (form) {
            enhanceLanguageForm(form);
        }
    });
})();
