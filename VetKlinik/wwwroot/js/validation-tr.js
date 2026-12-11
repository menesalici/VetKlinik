// jQuery Validation ondalık sayılarda sadece nokta kabul ediyor.
// Sunucu tr-TR kültüründe çalıştığı için ondalık ayırıcı virgül (ör. 4,5 kg), nokta ise binlik ayırıcı (ör. 1.000).
// İstemci tarafındaki sayı ve aralık kontrollerini de buna göre değiştirdim.
(function ($) {
    if (!$ || !$.validator) return;

    function toNumber(value) {
        return parseFloat(String(value).replace(/\./g, "").replace(",", "."));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$/.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) return true;
        var number = toNumber(value);
        return number >= param[0] && number <= param[1];
    };

    $.validator.messages.number = "Lütfen geçerli bir sayı giriniz.";
    $.validator.messages.required = "Bu alan zorunludur.";
})(window.jQuery);
