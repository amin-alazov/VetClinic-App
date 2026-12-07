function pickAppointmentSlot(vetId, timeText, btn) {
    const vetSelect = document.getElementById('bookingVetSelect');
    const timeInput = document.getElementById('bookingStartTimeInput');
    if (vetSelect) vetSelect.value = String(vetId);
    if (timeInput) timeInput.value = timeText;

    document.querySelectorAll('.slot-pick-btn').forEach(b => {
        b.classList.remove('btn-success', 'text-white');
        b.classList.add('btn-outline-success');
    });
    if (btn) {
        btn.classList.remove('btn-outline-success');
        btn.classList.add('btn-success', 'text-white');
    }
}

async function fetchAvailableSlotsLive(excludeAppointmentId) {
    const svcSelect = document.getElementById('bookingServiceSelect');
    const dateInput = document.getElementById('bookingDateInput');
    const vetSelect = document.getElementById('bookingVetSelect');
    const bodyEl = document.getElementById('slotPreviewBody');
    const metaEl = document.getElementById('slotPreviewMeta');

    if (!svcSelect || !dateInput || !bodyEl) return;

    const serviceId = svcSelect.value;
    const dateVal = dateInput.value;
    if (!serviceId || !dateVal) return;

    bodyEl.innerHTML = '<div class="text-muted small py-2"><span class="spinner-border spinner-border-sm me-2"></span>REST API üzerinden müsait hekim ve saatler yükleniyor...</div>';

    try {
        let url = `/api/availability?serviceId=${encodeURIComponent(serviceId)}&date=${encodeURIComponent(dateVal)}`;
        if (excludeAppointmentId && Number(excludeAppointmentId) > 0) {
            url += `&excludeAppointmentId=${encodeURIComponent(excludeAppointmentId)}`;
        }

        const resp = await fetch(url, { headers: { 'Accept': 'application/json' } });
        const payload = await resp.json();

        if (!resp.ok) {
            const msg = payload?.detail || 'Seçilen tarih için müsaitlik bilgisi alınamadı.';
            bodyEl.innerHTML = '';
            const alertDiv = document.createElement('div');
            alertDiv.className = 'alert alert-warning py-2 small mb-0';
            alertDiv.textContent = msg;
            bodyEl.appendChild(alertDiv);
            return;
        }

        // 1. Uygun veteriner hekim seçim listesini canlı güncelle
        if (vetSelect && Array.isArray(payload.veterinarians)) {
            const previousVal = vetSelect.value;
            vetSelect.innerHTML = '';

            const placeholderOpt = document.createElement('option');
            placeholderOpt.value = '';
            placeholderOpt.textContent = '-- Veteriner Hekim Seçiniz --';
            vetSelect.appendChild(placeholderOpt);

            let stillValid = false;
            payload.veterinarians.forEach(v => {
                const opt = document.createElement('option');
                opt.value = String(v.veterinarianId);
                opt.textContent = v.title ? `${v.fullName} (${v.title})` : v.fullName;
                if (String(v.veterinarianId) === previousVal) {
                    opt.selected = true;
                    stillValid = true;
                }
                vetSelect.appendChild(opt);
            });

            if (!stillValid && payload.veterinarians.length === 1) {
                vetSelect.value = String(payload.veterinarians[0].veterinarianId);
            }
        }

        // 2. Başlık meta bilgisini güncelle
        if (metaEl) {
            const formattedPrice = Number(payload.price).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            metaEl.textContent = `${payload.date} (${payload.dayNameTr}) • ${payload.serviceName} (${payload.durationMinutes} dk — ${formattedPrice} ₺)`;
        }

        // 3. Hekim kartlarını ve tıklanabilir boş saat rozetlerini oluştur
        bodyEl.innerHTML = '';
        if (!payload.veterinarians || payload.veterinarians.length === 0) {
            const emptyP = document.createElement('p');
            emptyP.className = 'text-muted small mb-0';
            emptyP.textContent = 'Bu hizmeti veren aktif veteriner hekim bulunamadı.';
            bodyEl.appendChild(emptyP);
            return;
        }

        const listWrapper = document.createElement('div');
        listWrapper.className = 'd-flex flex-column gap-3';

        payload.veterinarians.forEach(vet => {
            const card = document.createElement('div');
            card.className = 'p-3 rounded bg-white border';

            const headerRow = document.createElement('div');
            headerRow.className = 'd-flex flex-wrap justify-content-between align-items-center mb-2';

            const leftTitle = document.createElement('div');
            const nameSpan = document.createElement('span');
            nameSpan.className = 'fw-bold';
            nameSpan.textContent = vet.fullName;
            leftTitle.appendChild(nameSpan);

            if (vet.title) {
                const titleSmall = document.createElement('small');
                titleSmall.className = 'text-muted ms-1';
                titleSmall.textContent = `(${vet.title})`;
                leftTitle.appendChild(titleSmall);
            }

            const shiftBadge = document.createElement('span');
            shiftBadge.className = vet.isWorkingOnDate ? 'badge badge-soft-teal' : 'badge bg-light text-muted border';
            shiftBadge.textContent = `Mesai: ${vet.workingHours}`;

            headerRow.appendChild(leftTitle);
            headerRow.appendChild(shiftBadge);
            card.appendChild(headerRow);

            if (!vet.isWorkingOnDate || !vet.availableSlots || vet.availableSlots.length === 0) {
                const noSlot = document.createElement('small');
                noSlot.className = 'text-muted';
                noSlot.textContent = 'Bu tarihte uygun boş zaman dilimi bulunmuyor.';
                card.appendChild(noSlot);
            } else {
                const slotsWrap = document.createElement('div');
                slotsWrap.className = 'd-flex flex-wrap gap-2';

                vet.availableSlots.forEach(slot => {
                    const btn = document.createElement('button');
                    btn.type = 'button';
                    btn.className = 'btn btn-outline-success btn-sm slot-pick-btn';
                    btn.title = slot.displayRange;
                    btn.textContent = slot.startTime;
                    btn.addEventListener('click', () => pickAppointmentSlot(vet.veterinarianId, slot.startTime, btn));
                    slotsWrap.appendChild(btn);
                });

                card.appendChild(slotsWrap);
            }

            listWrapper.appendChild(card);
        });

        bodyEl.appendChild(listWrapper);
    } catch {
        bodyEl.innerHTML = '<div class="alert alert-danger py-2 small mb-0">Müsait saatler yüklenirken ağ hatası oluştu.</div>';
    }
}

function initLiveAppointmentSlots(excludeAppointmentId) {
    const svcSelect = document.getElementById('bookingServiceSelect');
    const dateInput = document.getElementById('bookingDateInput');
    const refreshBtn = document.getElementById('liveRefreshSlotsBtn');

    if (svcSelect) {
        svcSelect.addEventListener('change', () => fetchAvailableSlotsLive(excludeAppointmentId));
    }
    if (dateInput) {
        dateInput.addEventListener('change', () => fetchAvailableSlotsLive(excludeAppointmentId));
    }
    if (refreshBtn) {
        refreshBtn.addEventListener('click', () => fetchAvailableSlotsLive(excludeAppointmentId));
    }
}
