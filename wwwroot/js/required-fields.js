// Required fields before Save: RequiredIfAttribute's rule in jQuery Validation, the * that follows its condition, and the count beside Save.
(function ($) {
    function sibling(element, property) {
        var prefix = element.name.slice(0, element.name.lastIndexOf('.') + 1);
        return element.form.querySelector('[name="' + prefix + property + '"]:not([type=hidden])');
    }

    function valueOf(field) {
        return field.type === 'checkbox' ? String(field.checked) : field.value.trim();
    }

    function holds(element, conditions) {
        return conditions.every(function (condition) {
            var field = sibling(element, condition.property);
            if (!field) {
                console.error('No field for the required-if condition', condition.property, 'of', element.name);
                return false;
            }

            var value = valueOf(field);
            return condition.operator === 'filled' ? value !== ''
                : condition.operator === 'equals' ? value === condition.value
                : value !== condition.value;
        });
    }

    function conditionsOf(element) {
        return JSON.parse(element.getAttribute('data-val-requiredif-conditions'));
    }

    $.validator.addMethod('requiredif', function (value, element, conditions) {
        return !holds(element, conditions) || value.trim() !== '';
    });
    $.validator.unobtrusive.adapters.add('requiredif', ['conditions'], function (options) {
        options.rules.requiredif = JSON.parse(options.params.conditions);
        options.messages.requiredif = options.message;
    });

    document.querySelectorAll('form').forEach(function (form) {
        var conditional = Array.prototype.slice.call(form.querySelectorAll('[data-val-requiredif-conditions]'));
        var counter = form.querySelector('[data-required-counter]');
        var legend = form.querySelector('[data-required-legend]');

        if (legend && form.querySelector('.required-mark')) {
            legend.classList.remove('d-none');
        }

        function missing() {
            return Array.prototype.filter.call(form.querySelectorAll('[aria-required="true"]'), function (field) {
                return field.offsetParent !== null && field.value.trim() === '';
            });
        }

        function update() {
            conditional.forEach(function (field) {
                var required = holds(field, conditionsOf(field));
                var mark = form.querySelector('label[for="' + field.id + '"] .required-mark');
                if (mark) {
                    mark.classList.toggle('d-none', !required);
                }
                field.setAttribute('aria-required', String(required));
            });

            if (counter) {
                var count = missing().length;
                counter.classList.toggle('d-none', count === 0);
                counter.querySelector('[data-required-count]').textContent =
                    count === 1 ? '1 required field to fill' : count + ' required fields to fill';
            }
        }

        if (counter) {
            counter.addEventListener('click', function (event) {
                event.preventDefault();
                var first = missing()[0];
                if (first) {
                    first.focus();
                    $(form).validate().element(first);
                }
            });
        }

        form.addEventListener('input', update);
        form.addEventListener('change', update);
        update();
    });
})(jQuery);
