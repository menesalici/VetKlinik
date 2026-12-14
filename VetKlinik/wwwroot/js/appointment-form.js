// Randevu formu: hizmet seçilince hekimler, hekim + tarih seçilince boş saatler sunucudan çekiliyor.
$(function () {
    var $form = $("#appointmentForm");
    var appointmentId = $form.data("appointment-id") || "";
    var $service = $("#ServiceId");
    var $vet = $("#VeterinarianId");
    var $date = $("#Date");
    var $time = $("#Time");
    var $slots = $("#slotArea");
    var $timeError = $("#timeError");

    function info(text, cls) {
        $slots.html($("<span>").addClass("small " + (cls || "text-muted")).text(text));
    }

    function loadVets() {
        var serviceId = $service.val();
        $vet.empty().append($("<option>").val(0).text(serviceId > 0 ? "Hekim seçiniz" : "Önce hizmet seçiniz"));
        $time.val("");
        info("Hizmet, hekim ve tarih seçince boş saatler burada listelenir.");
        if (!(serviceId > 0)) return;

        $.getJSON("/Appointments/VetsForService", { serviceId: serviceId }, function (vets) {
            if (vets.length === 0) {
                info("Bu hizmeti veren aktif hekim yok.", "text-danger");
                return;
            }
            $.each(vets, function (_, v) {
                $vet.append($("<option>").val(v.id).text(v.name));
            });
            // Tek hekim varsa direkt seçili gelsin
            if (vets.length === 1) {
                $vet.val(vets[0].id);
                loadSlots();
            }
        });
    }

    function loadSlots() {
        var vetId = $vet.val(), serviceId = $service.val(), date = $date.val();
        if (!(vetId > 0) || !(serviceId > 0) || !date) {
            $time.val("");
            info("Hizmet, hekim ve tarih seçince boş saatler burada listelenir.");
            return;
        }

        info("Saatler yükleniyor...");
        $.getJSON("/Appointments/Slots", { vetId: vetId, serviceId: serviceId, date: date, appointmentId: appointmentId })
            .done(function (slots) {
                var selected = $time.val();
                $slots.empty();
                if (slots.length === 0) {
                    $time.val("");
                    info("Bu tarihte boş saat yok. Hekim o gün çalışmıyor olabilir ya da tüm saatler dolu, başka bir gün deneyin.", "text-danger");
                    return;
                }

                var stillThere = false;
                $.each(slots, function (_, s) {
                    var $btn = $("<button type='button' class='btn btn-sm btn-outline-success slot-btn'>")
                        .text(s.label).attr("data-time", s.time);
                    if (s.time === selected) {
                        $btn.addClass("active");
                        stillThere = true;
                    }
                    $slots.append($btn);
                });
                if (!stillThere) $time.val("");
            })
            .fail(function () {
                info("Saatler alınamadı, lütfen tekrar deneyin.", "text-danger");
            });
    }

    $slots.on("click", ".slot-btn", function () {
        $slots.find(".slot-btn").removeClass("active");
        $(this).addClass("active");
        $time.val($(this).data("time"));
        $timeError.text("");
    });

    $service.on("change", loadVets);
    $vet.on("change", loadSlots);
    $date.on("change", loadSlots);

    // Saat gizli alanda tutulduğu için jQuery Validate kontrol etmiyor, burada ben kontrol ediyorum
    $form.on("submit", function (e) {
        if (!$time.val()) {
            $timeError.text("Lütfen bir saat seçin.");
            e.preventDefault();
        }
    });

    // Sayfa hata ile geri döndüyse ya da düzenleme sayfasıysa saatleri hemen getir
    loadSlots();
});
