// Colour theme, loaded in <head> so the page is drawn in the right theme from the start.
// As Bootstrap 6 does, the page follows the system by default; data-bs-theme is how Bootstrap 5.3
// applies it. A choice of light or dark lasts for this page only: nothing is stored.
(function () {
    'use strict';

    var system = window.matchMedia('(prefers-color-scheme: dark)');
    var choice = 'auto';

    function apply() {
        var theme = choice === 'auto' ? (system.matches ? 'dark' : 'light') : choice;
        document.documentElement.setAttribute('data-bs-theme', theme);
    }

    apply();

    system.addEventListener('change', function () {
        if (choice === 'auto') {
            apply();
        }
    });

    // The button shows only the current choice; its popover menu lists the three.
    function enhanceThemeMenu(button, menu) {
        var icon = document.getElementById('themeIcon');
        var name = document.getElementById('themeName');
        var sprite = icon.getAttribute('href').split('#')[0];

        function choose(input) {
            var label = menu.querySelector('label[for="' + input.id + '"]');
            choice = input.value;
            apply();
            icon.setAttribute('href', sprite + '#' + label.getAttribute('data-icon'));
            name.textContent = label.textContent.trim();
        }

        button.classList.remove('d-none');

        menu.addEventListener('change', function (event) {
            choose(event.target);
        });

        // A pick with the pointer closes the menu. Arrow keys also fire click, with detail 0, and keep it open.
        menu.addEventListener('click', function (event) {
            if (event.target.matches('input') && event.detail > 0) {
                menu.hidePopover();
                button.focus();
            }
        });

        menu.addEventListener('toggle', function (event) {
            if (event.newState === 'open') {
                menu.querySelector('input:checked').focus();
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        var button = document.getElementById('themeButton');
        var menu = document.getElementById('themeMenu');
        if (button && menu) {
            enhanceThemeMenu(button, menu);
        }
    });
})();
