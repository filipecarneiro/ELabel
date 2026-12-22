// Required fields before Save: RequiredIfAttribute's rule in jQuery Validation, the * that follows its condition, and the count beside Save.
(function ($) {
    function sibling(element, property) {
        var prefix = element.name.slice(0, element.name.lastIndexOf('.') + 1);
        return element.form.querySelector('[name="' + prefix + property + '"]:not([type=hidden])');
    }

    function valueOf(field) {
        return field.type === 'checkbox' ? String(field.checked) : field.value.trim();
    }

    function meets(element, condition) {
        var field = sibling(element, condition.property);
        if (!field) {
            console.error('No field for the required-if condition', condition.property, 'of', element.name);
            return false;
        }

        var value = valueOf(field);
        return condition.operator === 'filled' ? value !== ''
            : condition.operator === 'equals' ? condition.values.indexOf(value) >= 0
            : condition.values.indexOf(value) < 0;
    }

    function holds(element, groups) {
        return groups.some(function (group) {
            return group.every(function (condition) {
                return meets(element, condition);
            });
        });
    }

    function groupsOf(element) {
        return JSON.parse(element.getAttribute('data-val-requiredif-groups'));
    }

    // An enum select whose zero member, such as None, counts as no choice.
    function isEmpty(field) {
        var value = field.value.trim();
        return value === '' || value === field.getAttribute('data-val-compulsory-none');
    }

    $.validator.addMethod('compulsory', function (value, element) {
        return !isEmpty(element);
    });
    $.validator.unobtrusive.adapters.addBool('compulsory');

    $.validator.addMethod('requiredif', function (value, element, groups) {
        return !holds(element, groups) || value.trim() !== '';
    });
    $.validator.unobtrusive.adapters.add('requiredif', ['groups'], function (options) {
        options.rules.requiredif = JSON.parse(options.params.groups);
        options.messages.requiredif = options.message;
    });

    document.querySelectorAll('form').forEach(function (form) {
        var conditional = Array.prototype.slice.call(form.querySelectorAll('[data-val-requiredif-groups]'));
        var counter = form.querySelector('[data-required-counter]');
        var legend = form.querySelector('[data-required-legend]');

        if (legend && form.querySelector('.required-mark')) {
            legend.classList.remove('d-none');
        }

        function missing() {
            return Array.prototype.filter.call(form.querySelectorAll('[aria-required="true"]'), function (field) {
                return field.offsetParent !== null && isEmpty(field);
            });
        }

        function update() {
            conditional.forEach(function (field) {
                var required = holds(field, groupsOf(field));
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

        // jQuery Validation checks a select only on click or blur, and a field whose condition just changed not at all.
        function revalidate(event) {
            var stale = conditional.concat(event.target).filter(function (field) {
                return field.classList && field.classList.contains('input-validation-error');
            });
            if (stale.length) {
                var validator = $(form).validate();
                stale.forEach(function (field) {
                    validator.element(field);
                });
            }
        }

        form.addEventListener('input', update);
        form.addEventListener('change', function (event) {
            update();
            revalidate(event);
        });
        update();
    });
})(jQuery);
