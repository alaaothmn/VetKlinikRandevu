// jQuery doğrulamasını Türkçe sayı biçimine uyarlar:
// ondalık ayracı virgül (4,2), binlik ayracı nokta (1.200,50)
(function ($) {
    if (!$ || !$.validator) {
        return;
    }

    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(/\./g, '').replace(',', '.'));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) ||
            /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) {
            return true;
        }

        var sayi = sayiyaCevir(value);
        return !isNaN(sayi) && sayi >= param[0] && sayi <= param[1];
    };
})(window.jQuery);