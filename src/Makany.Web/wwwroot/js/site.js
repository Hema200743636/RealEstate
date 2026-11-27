// Makany - small progressive enhancements. No framework, no build step.
(function () {
    'use strict';

    var money = function (value) {
        var n = Number(value || 0);
        return n.toLocaleString('en-US', { maximumFractionDigits: 0 }) + ' EGP';
    };

    // 1. Payment calculator (FR-20) - posts the form and fills the result block.
    var calcForm = document.getElementById('calc-form');
    if (calcForm) {
        calcForm.addEventListener('submit', function (event) {
            event.preventDefault();
            var url = calcForm.getAttribute('data-calc-url');
            var token = calcForm.querySelector('input[name="__RequestVerificationToken"]');
            var body = new URLSearchParams(new FormData(calcForm));

            fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                    'RequestVerificationToken': token ? token.value : ''
                },
                body: body.toString()
            })
                .then(function (response) {
                    if (!response.ok) { throw new Error('bad response'); }
                    return response.json();
                })
                .then(function (result) {
                    var box = document.getElementById('calc-result');
                    var installment = document.getElementById('calc-installment');
                    var down = document.getElementById('calc-down');
                    var remaining = document.getElementById('calc-remaining');
                    var suffix = result.numberOfInstallments > 1 ? ' x ' + result.numberOfInstallments + ' payments' : '';
                    if (installment) { installment.textContent = money(result.installmentAmount) + suffix; }
                    if (down) { down.textContent = money(result.downPayment); }
                    if (remaining) { remaining.textContent = money(result.remainingBalance); }
                    if (box) { box.hidden = false; }
                })
                .catch(function () {
                    var box = document.getElementById('calc-result');
                    var installment = document.getElementById('calc-installment');
                    if (installment) { installment.textContent = 'Could not calculate. Check the values and try again.'; }
                    if (box) { box.hidden = false; }
                });
        });
    }

    // 2. Project -> units dropdown on the site visit form (FR-36).
    var projectSelect = document.getElementById('project-select');
    var unitSelect = document.getElementById('unit-select');
    var visitForm = document.getElementById('visit-form');
    if (projectSelect && unitSelect && visitForm) {
        var unitsUrl = visitForm.getAttribute('data-units-url');
        projectSelect.addEventListener('change', function () {
            var projectId = projectSelect.value;
            unitSelect.innerHTML = '<option value="">General visit (no specific unit)</option>';
            if (!projectId) { return; }

            fetch(unitsUrl + '?projectId=' + encodeURIComponent(projectId))
                .then(function (response) { return response.json(); })
                .then(function (units) {
                    units.forEach(function (unit) {
                        var option = document.createElement('option');
                        option.value = unit.id;
                        option.textContent = unit.text;
                        unitSelect.appendChild(option);
                    });
                    if (!units.length) {
                        var option = document.createElement('option');
                        option.value = '';
                        option.textContent = 'No available units in this project';
                        option.disabled = true;
                        unitSelect.appendChild(option);
                    }
                })
                .catch(function () { /* keep the general-visit option */ });
        });
    }

    // 3. 360 tour room switcher (FR-19).
    var tourFrame = document.getElementById('tourFrame');
    var sceneButtons = document.querySelectorAll('[data-scene-url]');
    if (tourFrame && sceneButtons.length) {
        sceneButtons.forEach(function (button) {
            button.addEventListener('click', function () {
                sceneButtons.forEach(function (other) { other.classList.remove('active'); });
                button.classList.add('active');
                tourFrame.src = button.getAttribute('data-scene-url');
            });
        });
    }

    // 4. Confirm before destructive posts.
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            var message = form.getAttribute('data-confirm') || 'Are you sure?';
            if (!window.confirm(message)) { event.preventDefault(); }
        });
    });

    // 5. Auto-submit filter selects that opt in with data-autosubmit.
    document.querySelectorAll('select[data-autosubmit]').forEach(function (select) {
        select.addEventListener('change', function () {
            if (select.form) { select.form.submit(); }
        });
    });
})();
