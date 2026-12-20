// Decimals are bound with the request culture; the layout publishes its separator.
// Inputs of type number always hold a dot, whatever the culture.
(function ($) {
    const cultureSeparator = document.documentElement.dataset.decimalSeparator || '.';
    const separatorOf = element => element.type === 'number' ? '.' : cultureSeparator;
    const escape = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

    const isNumber = (value, element) =>
        new RegExp('^-?\\d+(?:' + escape(separatorOf(element)) + '\\d+)?$').test(value.trim());
    const toNumber = (value, element) => Number(value.trim().replace(separatorOf(element), '.'));

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || isNumber(value, element);
    };
    $.validator.methods.min = function (value, element, min) {
        return this.optional(element) || toNumber(value, element) >= min;
    };
    $.validator.methods.max = function (value, element, max) {
        return this.optional(element) || toNumber(value, element) <= max;
    };
    $.validator.methods.range = function (value, element, range) {
        const number = toNumber(value, element);
        return this.optional(element) || (number >= range[0] && number <= range[1]);
    };
})(jQuery);
