// ЛР2: клієнтські адаптери для власних атрибутів валідації
// (NotInFutureAttribute, DateNotEarlierThanAttribute) — jQuery Validation Unobtrusive.
(function ($) {
    'use strict';
    if (!$ || !$.validator || !$.validator.unobtrusive) return;

    // Українські повідомлення для вбудованих правил jQuery Validate (min/max/step з HTML-атрибутів тощо).
    $.extend($.validator.messages, {
        required: "Це поле є обов'язковим.",
        remote: 'Будь ласка, виправте значення цього поля.',
        email: 'Введіть коректну адресу електронної пошти.',
        url: 'Введіть коректну URL-адресу.',
        date: 'Введіть коректну дату.',
        number: 'Введіть число.',
        digits: 'Вводьте лише цифри.',
        equalTo: 'Значення не збігається.',
        maxlength: $.validator.format('Введіть не більше {0} символів.'),
        minlength: $.validator.format('Введіть не менше {0} символів.'),
        rangelength: $.validator.format('Введіть від {0} до {1} символів.'),
        range: $.validator.format('Введіть значення від {0} до {1}.'),
        max: $.validator.format('Значення не може бути більшим за {0}.'),
        min: $.validator.format('Значення не може бути меншим за {0}.'),
        step: $.validator.format('Значення має бути кратним {0}.')
    });

    function parseDate(value) {
        // input type="date" повертає рядок у форматі yyyy-MM-dd
        var parts = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
        return parts ? new Date(+parts[1], +parts[2] - 1, +parts[3]) : new Date(value);
    }

    // [NotInFuture] → data-val-notinfuture
    $.validator.addMethod('notinfuture', function (value, element) {
        if (this.optional(element)) return true;
        var today = new Date();
        today.setHours(0, 0, 0, 0);
        return parseDate(value) <= today;
    });
    $.validator.unobtrusive.adapters.addBool('notinfuture');

    // [DateNotEarlierThan("Other")] → data-val-datenotearlier, data-val-datenotearlier-other
    $.validator.addMethod('datenotearlier', function (value, element, params) {
        if (this.optional(element)) return true;
        var otherValue = $(params.element).val();
        if (!otherValue) return true;
        return parseDate(value) >= parseDate(otherValue);
    });
    $.validator.unobtrusive.adapters.add('datenotearlier', ['other'], function (options) {
        var prefix = options.element.name.substr(0, options.element.name.lastIndexOf('.') + 1);
        var other = options.params.other.replace('*.', prefix);
        var element = $(options.form).find(':input').filter(function () { return this.name === other; })[0];
        options.rules.datenotearlier = { element: element };
        options.messages.datenotearlier = options.message;
    });

    // Повторна перевірка дати завершення, коли змінюється дата початку.
    $(document).on('change', 'input[name="StartDate"]', function () {
        var end = $(this.form).find('input[name="EndDate"]');
        if (end.length && end.val()) end.valid();
    });

    // Bootstrap-стилі для невалідних полів.
    $.validator.setDefaults({
        highlight: function (element) { $(element).addClass('is-invalid'); },
        unhighlight: function (element) { $(element).removeClass('is-invalid'); }
    });
})(window.jQuery);
