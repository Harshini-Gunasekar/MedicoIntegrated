// ── AUTO PAGE RELOAD NEUTRALIZED ─────────────────────────────────────
// Disabled hard browser reloads to preserve session state and prevent circuit drops.
window.hospitalDisplay = {
    startAutoReload: function (intervalMs) {
        if (window._autoReloadTimer) {
            clearInterval(window._autoReloadTimer);
            window._autoReloadTimer = null;
        }
        console.log('[HospitalDisplay] Auto-reload disabled to preserve session state and prevent circuit drops.');
    },
    stopAutoReload: function () {
        if (window._autoReloadTimer) {
            clearInterval(window._autoReloadTimer);
            window._autoReloadTimer = null;
        }
    }
};

window.hospitalAudio = {
    playChimeAndSpeak: function (text, language, rate, pitch) {
        try {
            const AudioContext = window.AudioContext || window.webkitAudioContext;
            if (!AudioContext) {
                this.speak(text, language, rate, pitch);
                return;
            }

            const ctx = new AudioContext();

            const playTone = (freq, startTime, duration) => {
                const osc = ctx.createOscillator();
                const gain = ctx.createGain();

                osc.type = 'sine';
                osc.frequency.setValueAtTime(freq, startTime);

                gain.gain.setValueAtTime(0, startTime);
                gain.gain.linearRampToValueAtTime(0.2, startTime + 0.05); // Attack
                gain.gain.exponentialRampToValueAtTime(0.001, startTime + duration); // Release

                osc.connect(gain);
                gain.connect(ctx.destination);

                osc.start(startTime);
                osc.stop(startTime + duration);
            };

            // Double pleasant chime
            playTone(523.25, ctx.currentTime, 0.4); // C5
            playTone(659.25, ctx.currentTime + 0.18, 0.5); // E5
            playTone(783.99, ctx.currentTime + 0.36, 0.6); // G5

            setTimeout(() => {
                this.speak(text, language, rate, pitch);
            }, 850);

        } catch (e) {
            console.error("Audio chime error:", e);
            this.speak(text, language, rate, pitch);
        }
    },

    getFemaleVoice: function (voices, targetLang) {
        if (!voices || voices.length === 0) return null;

        const femaleKeywords = ['female', 'heera', 'kalpana', 'google', 'zira', 'hazel', 'susan', 'haruka', 'luna', 'yuki', 'en-in-x-dfy', 'ta-in-x-taf'];
        const maleKeywords = ['male', 'david', 'ravi', 'valluvar', 'george', 'mark', 'hemant', 'prakash', 'stefan', 'linus', 'pavel', 'hari'];

        let matches = [];

        if (targetLang) {
            const langLower = targetLang.toLowerCase();
            matches = voices.filter(v => v.lang.toLowerCase().includes(langLower));

            // Prefer female voice in target language
            let voice = matches.find(v => femaleKeywords.some(kw => v.name.toLowerCase().includes(kw)));
            if (voice) return voice;

            // Prefer any voice in target language that is not explicitly male
            voice = matches.find(v => !maleKeywords.some(kw => v.name.toLowerCase().includes(kw)));
            if (voice) return voice;

            // If target language match exists but is male, use it rather than falling back to English (which cannot speak target language)
            if (matches.length > 0) return matches[0];
        }

        // Fallback to standard English (India) or general English female voice
        let enInFemale = voices.find(v => v.lang.toLowerCase().includes('en-in') && femaleKeywords.some(kw => v.name.toLowerCase().includes(kw)));
        if (enInFemale) return enInFemale;

        let enFemale = voices.find(v => v.lang.toLowerCase().includes('en') && femaleKeywords.some(kw => v.name.toLowerCase().includes(kw)));
        if (enFemale) return enFemale;

        // Try to find any female voice on system
        let absoluteFemale = voices.find(v => femaleKeywords.some(kw => v.name.toLowerCase().includes(kw)));
        if (absoluteFemale) return absoluteFemale;

        return voices[0];
    },

    speak: function (text, language, rate, pitch) {
        if (!('speechSynthesis' in window)) return;

        window.speechSynthesis.cancel();

        const utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = language || 'en-IN';
        utterance.rate = rate || 0.9;
        utterance.pitch = pitch || 1.0;

        const voices = window.speechSynthesis.getVoices();

        if (voices.length > 0) {
            let selectedVoice = this.getFemaleVoice(voices, language || 'en-IN');
            if (selectedVoice) {
                utterance.voice = selectedVoice;
            }
        }

        window.speechSynthesis.speak(utterance);
    },

    getVoicesAsync: function () {
        return new Promise(resolve => {
            let voices = window.speechSynthesis.getVoices();
            if (voices.length > 0) {
                resolve(voices);
                return;
            }
            window.speechSynthesis.onvoiceschanged = () => {
                resolve(window.speechSynthesis.getVoices());
            };
            setTimeout(() => {
                resolve(window.speechSynthesis.getVoices());
            }, 500);
        });
    },

    playBilingualNextPatientAnnouncement: async function (tokenNumber, roomNumber) {
        if (!('speechSynthesis' in window)) return;
        window.speechSynthesis.cancel();

        let engText = `Next token number ${tokenNumber}.`;
        let tamText = `டோக்கன் ${tokenNumber}, தயவுசெய்து ஆலோசனை அறைக்கு வரவும்.`;

        if (roomNumber && String(roomNumber).trim() !== '' && String(roomNumber).trim().toLowerCase() !== 'null') {
            engText = `Next token number ${tokenNumber}, Room number ${roomNumber}.`;
            tamText = `டோக்கன் எண் ${tokenNumber}, தயவுசெய்து அறை எண் ${roomNumber} க்கு வரவும்.`;
        }

        const voices = await this.getVoicesAsync();

        // 1. English
        window._engUtterance = new SpeechSynthesisUtterance(engText);
        window._engUtterance.lang = 'en-IN';
        window._engUtterance.rate = 0.9;
        let engVoice = this.getFemaleVoice(voices, 'en-IN');
        if (engVoice) { window._engUtterance.voice = engVoice; }

        // 2. Tamil
        window._tamUtterance = new SpeechSynthesisUtterance(tamText);
        window._tamUtterance.lang = 'ta-IN';
        window._tamUtterance.rate = 0.85;
        let tamVoice = this.getFemaleVoice(voices, 'ta-IN');
        if (tamVoice) { window._tamUtterance.voice = tamVoice; }

        // Chain the Tamil announcement after English finishes
        window._engUtterance.onend = function () {
            window.speechSynthesis.speak(window._tamUtterance);
        };

        window._engUtterance.onerror = function () {
            window.speechSynthesis.speak(window._tamUtterance);
        };

        window.speechSynthesis.speak(window._engUtterance);
    }
};

// ── GLOBAL FORM ENTER KEY NAVIGATION ─────────────────────────────────────
// Automatically moves focus to the next input field on Enter key press in forms & modals
document.addEventListener('keydown', function (e) {
    const target = e.target;
    if (!target) return;

    if (target.matches && target.matches('.drug-allergy-name-input')) {
        const dropdown = target.closest('.drug-allergy-name-wrap')
            ?.querySelector('.drug-allergy-item-dropdown');
        const options = dropdown
            ? Array.from(dropdown.querySelectorAll('.drug-allergy-item-option'))
            : [];

        if (options.length > 0 && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
            e.preventDefault();
            e.stopPropagation();

            let activeIndex = Number.parseInt(target.dataset.activeOptionIndex, 10);
            if (!Number.isInteger(activeIndex) || activeIndex < 0 || activeIndex >= options.length) {
                activeIndex = e.key === 'ArrowDown' ? -1 : 0;
            }
            activeIndex = e.key === 'ArrowDown'
                ? (activeIndex + 1) % options.length
                : (activeIndex - 1 + options.length) % options.length;

            target.dataset.activeOptionIndex = String(activeIndex);
            options.forEach((option, index) => {
                const isActive = index === activeIndex;
                option.classList.toggle('active', isActive);
                option.setAttribute('aria-selected', String(isActive));
            });
            options[activeIndex].scrollIntoView({ block: 'nearest' });
            return;
        }

        if (options.length > 0 && e.key === 'Enter') {
            e.preventDefault();
            e.stopPropagation();

            let activeIndex = Number.parseInt(target.dataset.activeOptionIndex, 10);
            if (!Number.isInteger(activeIndex) || activeIndex < 0 || activeIndex >= options.length) {
                activeIndex = 0;
            }
            options[activeIndex].click();
            return;
        }

        if (options.length > 0 && e.key === 'Escape') {
            e.preventDefault();
            e.stopPropagation();
            target.blur();
            return;
        }
    }

    if (target.matches && target.matches('.diagnosis-first-field') &&
        (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
        e.preventDefault();
    }

    if (target.matches && target.matches('.investigation-test-input') &&
        target.closest('.casesheet-modal.investigations-only') &&
        e.key === 'Tab' && !e.shiftKey) {
        const row = target.closest('tr[data-investigation-sno]');
        const rows = row?.parentElement
            ? Array.from(row.parentElement.querySelectorAll('tr[data-investigation-sno]'))
            : [];
        const rowIndex = rows.indexOf(row);
        const nextRow = rowIndex >= 0
            ? rows.slice(rowIndex + 1).find(candidate => candidate.querySelector('.investigation-test-input'))
            : null;
        const nextInput = nextRow?.querySelector('.investigation-test-input');

        if (nextInput) {
            e.preventDefault();
            e.stopPropagation();
            nextInput.focus();
            nextInput.select();
            return;
        }

        const addRowButton = target.closest('.investigation-table')
            ?.querySelector('tbody .btn-add-medicine-dashed');
        if (addRowButton) {
            e.preventDefault();
            e.stopPropagation();
            addRowButton.click();
            return;
        }
    }

    if (target.closest && target.closest('.investigation-test-input')) {
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp' || e.key === 'Enter') {
            e.preventDefault();
            e.stopPropagation();
        }
        return;
    }

    if (e.key !== 'Enter') return;

    const tagName = target.tagName ? target.tagName.toUpperCase() : '';
    if (tagName !== 'INPUT' && tagName !== 'SELECT' && tagName !== 'TEXTAREA') {
        return;
    }

    if (e.key === 'Enter' &&
        ((target.closest('.col-prescription-dose')?.querySelector('[role="listbox"]')) ||
         (target.closest('.prescription-mane-control')?.querySelector('[role="listbox"]')))) {
        e.preventDefault();
        return;
    }

    // Ignore Enter on buttons or submit elements so click events trigger normally
    if (target.type === 'button' || target.type === 'submit') {
        return;
    }

    // Allow Enter key multiline in textareas if Shift key is pressed
    if (tagName === 'TEXTAREA' && e.shiftKey) {
        return;
    }

    if (target.matches && target.matches('.drug-allergy-current-treatment')) {
        const nextField = target.closest('.drug-allergy-table-wrap')
            ?.querySelector('.drug-allergy-entry-type:not([disabled])');
        if (nextField) {
            e.preventDefault();
            e.stopPropagation();
            nextField.focus();
        }
        return;
    }

    if (target.matches && target.matches('.drug-allergy-remarks')) {
        e.preventDefault();
        e.stopPropagation();
        const saveButton = target.closest('.drug-allergy-table-wrap')
            ?.querySelector('.drug-allergy-save-button');
        if (saveButton && !saveButton.disabled) {
            target.dispatchEvent(new Event('input', { bubbles: true }));
            target.dispatchEvent(new Event('change', { bubbles: true }));
            target.blur();
            window.setTimeout(function () {
                if (!saveButton.disabled) {
                    saveButton.click();
                }
            }, 60);
        }
        return;
    }

    if (target.matches && target.matches('.symptoms-last-field')) {
        e.preventDefault();
        e.stopPropagation();
        const addSymptomButton = target.closest('.symptoms-row-layout')
            ?.querySelector('.symptoms-add-button');
        if (addSymptomButton) {
            addSymptomButton.click();
            window.focusCaseSheetTabFirstField('symptoms');
        }
        return;
    }

    // Ignore if target is part of an autocomplete dropdown list item or search option
    if (target.classList.contains('master-search-item') || 
        target.classList.contains('search-dropdown-item') || 
        target.classList.contains('autocomplete-item') ||
        target.classList.contains('inline-dropdown')) {
        return;
    }

    // Prescription instructions advance to the next row's category, adding a row only at the end.
    if (target.closest('.prescription-table td.col-instructions')) {
        const row = target.closest('tr');
        const rows = row?.parentElement
            ? Array.from(row.parentElement.querySelectorAll('tr[data-prescription-sno]'))
            : [];
        const currentRowIndex = rows.indexOf(row);
        const nextRow = currentRowIndex >= 0 ? rows[currentRowIndex + 1] : null;
        const nextCategory = nextRow?.querySelector('td.col-category input:not([disabled])');
        if (nextCategory && nextCategory.offsetWidth > 0 && nextCategory.offsetHeight > 0) {
            e.preventDefault();
            e.stopPropagation();
            nextCategory.focus();
            return;
        }

        const addMedBtn = target.closest('.prescription-table-card')
            ?.querySelector('.prescription-table tbody .btn-add-medicine-dashed');
        if (addMedBtn && typeof addMedBtn.click === 'function') {
            e.preventDefault();
            e.stopPropagation();
            addMedBtn.click();
            return;
        }
    }

    // Selector for focusable input controls
    const selector = 'input:not([type="hidden"]):not([readonly]):not([disabled]):not([type="file"]):not([type="checkbox"]):not([type="radio"]), select:not([disabled]), textarea:not([disabled]), button.btn-save, button.btn-save-customer, button.btn-primary-custom, button.btn-submit, button.btn-add-item, button.btn-add-medicine-dashed';

    // 1. Table Row Scoped Enter Navigation (for Nurse Notes spreadsheet & inline edit/new rows)
    const row = target.closest('tr.table-inline-entry-row, tr.active-new-row, tr.is-inline-editing, tr.lc-table-row, tr');
    if (row) {
        const rowInputs = Array.from(row.querySelectorAll(selector)).filter(el => {
            return el.offsetWidth > 0 && el.offsetHeight > 0 && window.getComputedStyle(el).visibility !== 'hidden';
        });

        const rIndex = rowInputs.indexOf(target);
        if (rIndex > -1) {
            if (rIndex < rowInputs.length - 1) {
                // Move to next field in the row
                e.preventDefault();
                e.stopPropagation();

                const nextEl = rowInputs[rIndex + 1];
                nextEl.focus();

                if (typeof nextEl.select === 'function' && nextEl.tagName === 'INPUT' && nextEl.type !== 'date' && nextEl.type !== 'time' && nextEl.type !== 'datetime-local') {
                    try {
                        nextEl.select();
                    } catch (ex) { }
                }
                return;
            } else {
                const rowConfig = row.hasAttribute('data-diagnosis-sno')
                    ? {
                        rowSelector: 'tr[data-diagnosis-sno]',
                        firstFieldSelector: '.diagnosis-first-field',
                        tableSelector: '.diagnosis-table'
                    }
                    : row.hasAttribute('data-investigation-sno')
                        ? {
                            rowSelector: 'tr[data-investigation-sno]',
                            firstFieldSelector: '.investigation-test-input',
                            tableSelector: '.investigation-table'
                        }
                        : null;

                if (rowConfig) {
                    const rows = Array.from(row.parentElement.querySelectorAll(rowConfig.rowSelector));
                    const rowIndex = rows.indexOf(row);
                    const nextRow = rowIndex >= 0
                        ? rows.slice(rowIndex + 1).find(candidate => candidate.querySelector(rowConfig.firstFieldSelector))
                        : null;
                    const nextField = nextRow?.querySelector(rowConfig.firstFieldSelector);
                    if (nextField && nextField.offsetWidth > 0 && nextField.offsetHeight > 0) {
                        e.preventDefault();
                        e.stopPropagation();
                        nextField.focus();
                        if (nextField.tagName === 'INPUT' && typeof nextField.select === 'function') {
                            nextField.select();
                        }
                        return;
                    }

                    const addRowButton = row.closest(rowConfig.tableSelector)
                        ?.querySelector('tbody .btn-add-medicine-dashed');
                    if (addRowButton) {
                        e.preventDefault();
                        e.stopPropagation();
                        addRowButton.click();
                        return;
                    }
                }

                // Leave unrelated rows' existing Enter handling unchanged.
                return;
            }
        }
    }

    // 2. Fallback to Form/Modal Scoped Container Navigation
    const container = target.closest(
        '.casesheet-modal, .casesheet-backdrop, .casesheet-body, .notes-tab-form, .vitals-tab-form, .symptoms-tab-form, .diagnosis-tab-form, .prescription-tab-form, .investigation-tab-form, .tab-content, .modal-overlay, .modal-form-card, .modal-dialog-custom, .modal-content, .modal-body, .glass-modal, .large-modal-custom, .form-grid-layout, .filter-card, .dashboard-container, .referral-page, form'
    ) || document.body;

    const focusables = Array.from(container.querySelectorAll(selector)).filter(el => {
        return el.offsetWidth > 0 && el.offsetHeight > 0 && window.getComputedStyle(el).visibility !== 'hidden';
    });

    const currentIndex = focusables.indexOf(target);
    if (currentIndex > -1) {
        if (currentIndex < focusables.length - 1) {
            e.preventDefault();
            e.stopPropagation();

            const nextEl = focusables[currentIndex + 1];
            nextEl.focus();

            if (typeof nextEl.select === 'function' && nextEl.tagName === 'INPUT' && nextEl.type !== 'date' && nextEl.type !== 'datetime-local') {
                try {
                    nextEl.select();
                } catch (ex) { }
            }
        } else {
            // Reached last element -> click the Add Medicine / Save / Submit button if available
            const saveBtn = container.querySelector('.btn-add-medicine-dashed, .btn-save, .btn-save-customer, .btn-primary-custom, .btn-submit, .btn-add-item');
            if (saveBtn && typeof saveBtn.click === 'function' && saveBtn !== target) {
                e.preventDefault();
                e.stopPropagation();
                saveBtn.click();
            }
        }
    }
});

window.focusFirstModalInput = function (containerSelector) {
    setTimeout(function () {
        const container = document.querySelector(containerSelector || '.casesheet-modal, .modal-form-card, .modal-dialog-custom, .glass-modal');
        if (!container) return;
        const first = container.querySelector('select:not([disabled]), input:not([type="hidden"]):not([readonly]):not([disabled]):not([type="file"]):not([type="checkbox"]), textarea:not([disabled])');
        if (first) {
            first.focus();
            if (typeof first.select === 'function' && first.tagName === 'INPUT') {
                try { first.select(); } catch (ex) { }
            }
        }
    }, 150);
};

window.focusCaseSheetTabFirstField = function (tabName) {
    const normalizedTabName = String(tabName || '').toLowerCase();
    const selectors = {
        symptoms: '.symptoms-tab-form .symptoms-first-field',
        diagnosis: '.diagnosis-table tbody tr[data-diagnosis-sno] .diagnosis-first-field',
        investigation: '.investigation-table tbody tr[data-investigation-sno] .investigation-test-input',
        prescription: '.prescription-table tbody tr[data-prescription-sno] td.col-drug input:not([disabled])'
    };
    const selector = selectors[normalizedTabName];
    if (!selector) return;

    let attempts = 0;
    const focusField = function () {
        const fields = normalizedTabName === 'prescription'
            ? Array.from(document.querySelectorAll(selector))
            : [];
        const field = normalizedTabName === 'prescription'
            ? fields.find(input => !input.value.trim()) || fields[fields.length - 1]
            : document.querySelector(selector);
        if (field && field.offsetWidth > 0 && field.offsetHeight > 0) {
            field.focus();
            if (normalizedTabName !== 'prescription' &&
                field.tagName === 'INPUT' &&
                typeof field.select === 'function') {
                field.select();
            }
            return;
        }
        if (attempts++ < 20) {
            window.requestAnimationFrame(focusField);
        }
    };

    window.requestAnimationFrame(focusField);
};

window.focusLastPrescriptionDrugInput = function (containerSelector) {
    setTimeout(function () {
        const container = document.querySelector(containerSelector || '.prescription-tab-form, .casesheet-modal');
        if (!container) return;
        const drugFields = Array.from(container.querySelectorAll('.prescription-table tbody td.col-drug input:not([disabled])'));
        if (drugFields.length > 0) {
            drugFields[drugFields.length - 1].focus();
        }
    }, 150);
};

window.focusFirstPrescriptionCategoryInput = function () {
    let attempts = 0;
    const focusCategory = function () {
        const category = document.querySelector(
            '.prescription-table tbody tr[data-prescription-sno] td.col-category input:not([disabled])');
        if (category) {
            category.focus();
            return;
        }

        if (attempts++ < 20) {
            window.requestAnimationFrame(focusCategory);
        }
    };

    window.requestAnimationFrame(focusCategory);
};

window.focusLastDiagnosisInput = function (containerSelector) {
    setTimeout(function () {
        const container = document.querySelector(containerSelector || '.diagnosis-tab-form, .casesheet-modal');
        if (!container) return;
        const diagInputs = Array.from(container.querySelectorAll('.col-diag-code input, td.col-diag-code input, input[placeholder*="Search ICD"]'));
        if (diagInputs.length > 0) {
            const lastInput = diagInputs[diagInputs.length - 1];
            lastInput.focus();
            if (typeof lastInput.select === 'function') {
                try { lastInput.select(); } catch (ex) { }
            }
        }
    }, 150);
};

window.focusLastInvestigationTestInput = function (containerSelector) {
    setTimeout(function () {
        const container = document.querySelector(containerSelector || '.investigations-tab-form, .casesheet-modal');
        if (!container) return;
        const testInputs = Array.from(container.querySelectorAll('.col-inv-name input, td.col-inv-name input, input[placeholder*="Test Name"]'));
        if (testInputs.length > 0) {
            const lastInput = testInputs[testInputs.length - 1];
            lastInput.focus();
            if (typeof lastInput.select === 'function') {
                try { lastInput.select(); } catch (ex) { }
            }
        }
    }, 150);
};

window.focusInvestigationTestInput = function (sno) {
    setTimeout(function () {
        const row = Array.from(document.querySelectorAll('.investigation-table tbody tr[data-investigation-sno]'))
            .find(element => element.dataset.investigationSno === String(sno));
        const testInput = row?.querySelector('td.col-inv-name input.investigation-test-input');
        if (testInput) {
            testInput.focus();
            if (typeof testInput.select === 'function') {
                testInput.select();
            }
        }
    }, 150);
};

window.focusInvestigationField = function (sno, fieldSelector) {
    setTimeout(function () {
        const row = Array.from(document.querySelectorAll('.investigation-table tbody tr[data-investigation-sno]'))
            .find(element => element.dataset.investigationSno === String(sno));
        const field = row?.querySelector(fieldSelector);
        if (field) {
            field.focus();
            if (typeof field.select === 'function') {
                field.select();
            }
        }
    }, 0);
};



