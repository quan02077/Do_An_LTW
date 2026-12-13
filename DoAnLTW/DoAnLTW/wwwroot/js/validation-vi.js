/* Việt hóa thông báo mặc định của jQuery Validate cho toàn site.
   Nạp SAU jquery.validate (xem Views/Shared/_ValidationScriptsPartial.cshtml).
   Thông báo riêng do server gắn qua data-val-* (unobtrusive) vẫn được ưu tiên. */
(function ($) {
    'use strict';
    if (!$ || !$.validator) { return; }

    $.extend($.validator.messages, {
        required: 'Vui lòng nhập thông tin này.',
        remote: 'Giá trị này không hợp lệ, vui lòng kiểm tra lại.',
        email: 'Vui lòng nhập địa chỉ email hợp lệ.',
        url: 'Vui lòng nhập đường dẫn (URL) hợp lệ.',
        date: 'Vui lòng nhập ngày hợp lệ.',
        dateISO: 'Vui lòng nhập ngày hợp lệ (định dạng năm-tháng-ngày).',
        number: 'Vui lòng nhập một số hợp lệ.',
        digits: 'Vui lòng chỉ nhập chữ số.',
        creditcard: 'Vui lòng nhập số thẻ hợp lệ.',
        equalTo: 'Hai giá trị nhập vào chưa khớp nhau.',
        extension: 'Vui lòng chọn tệp có phần mở rộng hợp lệ.',
        pattern: 'Định dạng chưa đúng, vui lòng kiểm tra lại.',
        maxlength: $.validator.format('Vui lòng nhập tối đa {0} ký tự.'),
        minlength: $.validator.format('Vui lòng nhập tối thiểu {0} ký tự.'),
        rangelength: $.validator.format('Vui lòng nhập độ dài từ {0} đến {1} ký tự.'),
        range: $.validator.format('Vui lòng nhập giá trị từ {0} đến {1}.'),
        max: $.validator.format('Vui lòng nhập giá trị nhỏ hơn hoặc bằng {0}.'),
        min: $.validator.format('Vui lòng nhập giá trị lớn hơn hoặc bằng {0}.'),
        step: $.validator.format('Vui lòng nhập bội số của {0}.'),
        maxWords: $.validator.format('Vui lòng nhập tối đa {0} từ.'),
        minWords: $.validator.format('Vui lòng nhập tối thiểu {0} từ.'),
        rangeWords: $.validator.format('Vui lòng nhập từ {0} đến {1} từ.')
    });
})(window.jQuery);
