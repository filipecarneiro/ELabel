// Confirmation lives here rather than in onsubmit, so a script-src 'self' policy cannot block it.
document.addEventListener('submit', function (event) {
    var message = event.target.getAttribute('data-confirm');

    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});

// Shows a block only while a select holds one value, or a switch is on ("true") or off ("false"); without JavaScript the block stays visible.
document.querySelectorAll('[data-shown-by]').forEach(function (block) {
    var field = document.getElementById(block.getAttribute('data-shown-by'));

    if (!field) {
        console.error('No field for the block shown by', block.getAttribute('data-shown-by'));
        return;
    }

    function update() {
        var value = field.type === 'checkbox' ? String(field.checked) : field.value;
        block.classList.toggle('d-none', value !== block.getAttribute('data-shown-for'));
    }

    field.addEventListener('change', update);
    update();
});

// Help that is too long to show under its field opens in a popover, which a click outside it or Escape closes.
(function () {
    var triggers = document.querySelectorAll('[data-bs-toggle="popover"]');
    triggers.forEach(function (element) {
        bootstrap.Popover.getOrCreateInstance(element);
    });

    function closeAll(except) {
        triggers.forEach(function (element) {
            var popover = bootstrap.Popover.getInstance(element);
            var tip = popover && popover.tip;
            if (element !== except && tip && !tip.contains(except)) {
                popover.hide();
            }
        });
    }

    document.addEventListener('click', function (event) {
        closeAll(event.target.closest('[data-bs-toggle="popover"]') || event.target);
    });
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
            closeAll(null);
        }
    });
})();

// The section navigation, written by the server, follows the section in view.
(function () {
    var nav = document.getElementById('section-nav');
    if (!nav) {
        return;
    }

    bootstrap.ScrollSpy.getOrCreateInstance(document.body, { target: '#section-nav', rootMargin: '0px 0px -60%' });

    // The pill bar of a narrow screen keeps the current section in view.
    document.body.addEventListener('activate.bs.scrollspy', function (event) {
        if (event.relatedTarget) {
            event.relatedTarget.scrollIntoView({ block: 'nearest', inline: 'center' });
        }
    });
})();

// Decimals typed in the admin use the request culture's separator.
// Number, not parseFloat: parseFloat reads "3,2" as 3 where the separator is a point.
function readDecimal(input) {
    var separator = document.documentElement.dataset.decimalSeparator || '.';
    var text = (input.value || '').trim().replace(separator, '.');
    return text === '' ? NaN : Number(text);
}

// Up to the next tenth, after dropping float noise: 0.1 * 3 is 0.30000000000000004 and must stay 0.3.
function ceilTenth(value) {
    return Math.ceil(Number((value * 10).toFixed(6))) / 10;
}

function formatDecimal(value) {
    var separator = document.documentElement.dataset.decimalSeparator || '.';
    return String(value).replace('.', separator);
}

function writeDecimal(input, value) {
    input.value = formatDecimal(value);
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

// Energy from a lab analysis, for the portion; the factors come from EnergyConversion through the modal's data attributes.
(function () {
    var modal = document.getElementById('calculateEnergyModal');
    var button = document.getElementById('button-update-energy');
    if (!modal || !button) {
        return;
    }

    var factors = {
        kcalAlcohol: Number(modal.dataset.kcalAlcohol),
        kcalCarbohydrate: Number(modal.dataset.kcalCarbohydrate),
        kcalOrganicAcid: Number(modal.dataset.kcalOrganicAcid),
        kjAlcohol: Number(modal.dataset.kjAlcohol),
        kjCarbohydrate: Number(modal.dataset.kjCarbohydrate),
        kjOrganicAcid: Number(modal.dataset.kjOrganicAcid),
        alcoholGramsPerPercent: Number(modal.dataset.alcoholGramsPerPercent)
    };
    if (Object.keys(factors).some(function (name) { return !(factors[name] > 0); })) {
        console.error('The energy calculator is missing a conversion factor', factors);
        return;
    }

    var field = function (id) { return document.getElementById(id); };
    var portionInput = field('NutritionInformation_PortionVolume');
    var alcoholInput = field('NutritionInformation_labAnalysis_Alcohol');
    var sugarInput = field('NutritionInformation_labAnalysis_ResidualSugar');
    var acidityInput = field('NutritionInformation_labAnalysis_TotalAcidity');
    var result = null;

    // An empty analysis field counts as zero; a negative or unreadable one stops the calculation.
    // These fields are never posted, so they take a comma or a point whatever the culture.
    function read(input) {
        var text = input.value.trim();
        var value = text === '' ? 0 : Number(text.replace(',', '.'));
        var valid = !isNaN(value) && value >= 0;
        input.classList.toggle('is-invalid', !valid);
        return valid ? value : NaN;
    }

    function calculate() {
        var portion = readDecimal(portionInput);
        var alcohol = read(alcoholInput);
        var sugar = read(sugarInput);
        var acidity = read(acidityInput);
        if (!(portion > 0) || isNaN(alcohol + sugar + acidity) || alcohol + sugar + acidity === 0) {
            return null;
        }

        var litres = portion / 1000;
        var alcoholGrams = factors.alcoholGramsPerPercent * alcohol;
        // Annex XIV gives each nutrient its own kJ factor, so kJ are not kcal times 4.184.
        var energy = function (alcoholFactor, carbohydrateFactor, organicAcidFactor) {
            return ceilTenth(litres * ((alcoholGrams * alcoholFactor) + (sugar * carbohydrateFactor) + (acidity * organicAcidFactor)));
        };
        return {
            portion: portion,
            kilocalories: energy(factors.kcalAlcohol, factors.kcalCarbohydrate, factors.kcalOrganicAcid),
            kilojoules: energy(factors.kjAlcohol, factors.kjCarbohydrate, factors.kjOrganicAcid),
            sugar: ceilTenth(litres * sugar)
        };
    }

    function show() {
        result = calculate();
        var invalid = modal.querySelector('.is-invalid') !== null;
        field('energy-result-invalid').hidden = !invalid;
        field('energy-result-empty').hidden = result !== null || invalid;
        field('energy-result').hidden = result === null;
        button.disabled = result === null;
        if (result) {
            modal.querySelectorAll('[data-energy]').forEach(function (span) {
                span.textContent = formatDecimal(result[span.getAttribute('data-energy')]);
            });
        }
    }

    modal.addEventListener('show.bs.modal', function () {
        var wineAlcohol = field('WineInformation_Alcohol');
        if (alcoholInput.value.trim() === '' && wineAlcohol && wineAlcohol.value.trim() !== '') {
            alcoholInput.value = wineAlcohol.value;
        }
        show();
    });
    [alcoholInput, sugarInput, acidityInput].forEach(function (input) {
        input.addEventListener('input', show);
    });

    button.addEventListener('click', function () {
        if (!result) {
            return;
        }
        writeDecimal(field('NutritionInformation_Energy_Kilocalorie'), result.kilocalories);
        writeDecimal(field('NutritionInformation_Energy_Kilojoule'), result.kilojoules);
        writeDecimal(field('NutritionInformation_CarbohydrateSugar'), result.sugar);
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

// Says what the last action did; the server writes the toast only on the page after it.
document.querySelectorAll('.toast').forEach(function (toast) {
    bootstrap.Toast.getOrCreateInstance(toast).show();
});

// The server knows only its own time zone, so a moment stored in UTC is written in the visitor's here.
(function () {
    var format = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' });
    var relative = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' });
    var units = [['year', 31536000], ['month', 2592000], ['week', 604800], ['day', 86400], ['hour', 3600], ['minute', 60]];

    function since(moment) {
        var seconds = (moment - Date.now()) / 1000;

        for (var i = 0; i < units.length; i++) {
            if (Math.abs(seconds) >= units[i][1]) {
                return relative.format(Math.round(seconds / units[i][1]), units[i][0]);
            }
        }

        return relative.format(0, 'minute');
    }

    document.querySelectorAll('time[data-local-time]').forEach(function (time) {
        var moment = new Date(time.getAttribute('datetime'));

        if (isNaN(moment)) {
            console.error('Not a moment:', time.getAttribute('datetime'));
            return;
        }

        if (time.hasAttribute('data-relative')) {
            time.title = format.format(moment);
            time.textContent = since(moment);
        } else {
            time.title = time.textContent;
            time.textContent = format.format(moment);
        }
    });
})();
