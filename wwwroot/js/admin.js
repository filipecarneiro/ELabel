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

// Help that is too long to show under its field opens in a popover.
document.querySelectorAll('[data-bs-toggle="popover"]').forEach(function (element) {
    bootstrap.Popover.getOrCreateInstance(element);
});

// The section navigation lists the cards of the form, so the page names each section once.
(function () {
    var nav = document.querySelector('[data-section-nav]');
    if (!nav) {
        return;
    }

    var sections = document.querySelectorAll(nav.getAttribute('data-section-nav') + ' .admin-section[id]');
    sections.forEach(function (section) {
        var heading = section.querySelector('h2');
        var link = document.createElement('a');
        link.className = 'nav-link text-nowrap';
        link.href = '#' + section.id;
        link.textContent = heading ? heading.textContent : section.id;
        nav.appendChild(link);
    });

    bootstrap.ScrollSpy.getOrCreateInstance(document.body, { target: '#' + nav.id, rootMargin: '0px 0px -60%' });

    // The pill bar of a narrow screen keeps the current section in view.
    document.body.addEventListener('activate.bs.scrollspy', function (event) {
        if (event.relatedTarget) {
            event.relatedTarget.scrollIntoView({ block: 'nearest', inline: 'center' });
        }
    });
})();

// Decimals typed in the admin use the request culture's separator.
function readDecimal(input) {
    var separator = document.documentElement.dataset.decimalSeparator || '.';
    return parseFloat((input.value || '').replace(separator, '.'));
}

function writeDecimal(input, value) {
    var separator = document.documentElement.dataset.decimalSeparator || '.';
    input.value = String(value).replace('.', separator);
}

// Adding an ingredient posts the whole form, so a second click before the answer would lose the first change.
document.querySelectorAll('[data-ingredients-url]').forEach(function (button) {
    button.addEventListener('click', function () {
        var form = button.closest('form');
        var container = document.getElementById(button.getAttribute('data-ingredients-target'));
        button.disabled = true;

        fetch(button.getAttribute('data-ingredients-url'), { method: 'POST', body: new FormData(form) })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('HTTP ' + response.status);
                }
                return response.text();
            })
            .then(function (html) {
                container.innerHTML = html;
            })
            .catch(function (error) {
                console.error('Updating the ingredients failed', button.getAttribute('data-ingredients-url'), error);
            })
            .finally(function () {
                button.disabled = false;
            });
    });
});

// Energy from a lab analysis: alcohol (7 kcal/g, 7.9 g/l per % vol.), sugar and acidity (4 kcal/g), for the portion.
(function () {
    var button = document.getElementById('button-update-energy');
    if (!button) {
        return;
    }

    button.addEventListener('click', function () {
        var portion = readDecimal(document.getElementById('NutritionInformation_PortionVolume')) / 1000;
        var alcohol = readDecimal(document.getElementById('NutritionInformation_labAnalysis_Alcohol'));
        var residualSugar = readDecimal(document.getElementById('NutritionInformation_labAnalysis_ResidualSugar'));
        var totalAcidity = readDecimal(document.getElementById('NutritionInformation_labAnalysis_TotalAcidity'));

        var kilocalories = (7.9 * alcohol * 7) + (residualSugar * 4) + (totalAcidity * 4);

        writeDecimal(document.getElementById('NutritionInformation_Energy_Kilocalorie'), Math.ceil(portion * kilocalories * 10) / 10);
        writeDecimal(document.getElementById('NutritionInformation_CarbohydrateSugar'), Math.ceil(portion * residualSugar * 10) / 10);
    });
})();

// The product image is previewed on a dark or a light background.
(function () {
    var image = document.getElementById('image-preview');
    var toggle = document.getElementById('checkSwitchImageBackground');
    if (!image || !toggle) {
        return;
    }

    toggle.addEventListener('change', function () {
        image.classList.toggle('bg-dark', !toggle.checked);
        image.classList.toggle('bg-light', toggle.checked);
    });
})();

// Copies a link and says so on the button.
document.querySelectorAll('[data-copy]').forEach(function (button) {
    button.addEventListener('click', function () {
        var icon = button.querySelector('i');
        navigator.clipboard.writeText(button.getAttribute('data-copy'))
            .then(function () {
                icon.className = 'bi bi-check-lg';
                button.setAttribute('aria-label', 'Link copied');
            })
            .catch(function (error) {
                console.error('Copying the link failed', error);
            });
    });
});
