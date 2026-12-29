// Decimal coefficients stay integers. Match System.Decimal's 96-bit coefficient,
// scale <= 28 and ties-to-even arithmetic before rounding only for display.
const MAX = (1n << 96n) - 1n;
const power = scale => 10n ** BigInt(scale);
const abs = value => value < 0n ? -value : value;

function rounded(numerator, denominator, away = false) {
    const negative = (numerator < 0n) !== (denominator < 0n);
    const n = abs(numerator), d = abs(denominator);
    if (d === 0n) throw new RangeError('Zero divisor');
    let value = n / d;
    const remainder = n % d;
    if (2n * remainder > d || (2n * remainder === d && (away || value % 2n !== 0n))) value++;
    return negative ? -value : value;
}

function normalized(coefficient, scale) {
    while (scale > 0 && coefficient % 10n === 0n) { coefficient /= 10n; scale--; }
    return { coefficient, scale };
}

function fit(coefficient, scale) {
    for (let cut = Math.max(0, scale - 28); cut <= scale; cut++) {
        const value = rounded(coefficient, power(cut));
        if (abs(value) <= MAX) return normalized(value, scale - cut);
    }
    throw new RangeError('Decimal overflow');
}

export function parseDecimal(text, locale = 'en') {
    if (locale !== 'en' && locale !== 'fr-CA') throw new RangeError('Unsupported locale');
    const pattern = locale === 'fr-CA' ? /^[+-]?(?:\d+(?:,\d*)?|,\d+)$/ : /^[+-]?(?:\d+(?:\.\d*)?|\.\d+)$/;
    if (!pattern.test(text)) return null;
    const negative = text.startsWith('-');
    const [whole, fraction = ''] = text.replace(/^[+-]/, '').replace(',', '.').split('.');
    const digits = (whole + fraction).replace(/^0+/, '') || '0';
    // Trim as text first: even a long pasted fraction never creates a huge BigInt.
    for (let cut = Math.max(0, fraction.length - 28, digits.length - 29); cut <= fraction.length; cut++) {
        const kept = digits.slice(0, Math.max(0, digits.length - cut));
        let value = BigInt(kept || '0');
        if (cut > 0 && cut <= digits.length) {
            const tail = digits.slice(digits.length - cut);
            if (tail[0] > '5' || (tail[0] === '5' && (/[1-9]/.test(tail.slice(1)) || value % 2n !== 0n))) value++;
        }
        if (value <= MAX) return normalized(negative ? -value : value, fraction.length - cut);
    }
    return null;
}

export function decimalText(value, locale = 'en') {
    const digits = abs(value.coefficient).toString().padStart(value.scale + 1, '0');
    const split = digits.length - value.scale;
    return (value.coefficient < 0n ? '-' : '') + digits.slice(0, split) +
        (value.scale ? (locale === 'fr-CA' ? ',' : '.') + digits.slice(split) : '');
}

export function addDecimal(a, b) {
    const scale = Math.max(a.scale, b.scale);
    return fit(a.coefficient * power(scale - a.scale) + b.coefficient * power(scale - b.scale), scale);
}

function compare(a, b) {
    const scale = Math.max(a.scale, b.scale);
    const difference = a.coefficient * power(scale - a.scale) - b.coefficient * power(scale - b.scale);
    return difference < 0n ? -1 : difference > 0n ? 1 : 0;
}

export function validYield(value, minimum = null, maximum = null) {
    return value !== null && compare(value, parseDecimal('0.000001')) >= 0 && compare(value, parseDecimal('10000')) <= 0 &&
        (minimum === null || compare(value, minimum) >= 0) && (maximum === null || compare(value, maximum) <= 0);
}

export function scaleQuantity(amount, selected, base) {
    const product = fit(amount.coefficient * selected.coefficient, amount.scale + selected.scale);
    const numerator = product.coefficient * power(base.scale);
    const denominator = base.coefficient * power(product.scale);
    for (let scale = 28; scale >= 0; scale--) {
        const coefficient = rounded(numerator * power(scale), denominator);
        if (abs(coefficient) <= MAX) return normalized(coefficient, scale);
    }
    throw new RangeError('Decimal overflow');
}

export function displayNumber(value, locale) {
    const result = value.scale > 2 ? normalized(rounded(value.coefficient, power(value.scale - 2), true), 2) : value;
    return value.coefficient > 0n && result.coefficient === 0n ? (locale === 'fr-CA' ? '< 0,01' : '< 0.01') : decimalText(result, locale);
}

const listeners = new WeakMap();

export function initializePortions() {
    for (const root of document.querySelectorAll('[data-portion-widget]')) {
        if (root.dataset.portionReady === 'true') continue;
        listeners.get(root)?.abort();
        const controller = new AbortController();
        listeners.set(root, controller);
        const locale = root.lang;
        const french = locale === 'fr-CA';
        const base = parseDecimal(root.dataset.baseYield);
        const minimum = root.dataset.minimumYield ? parseDecimal(root.dataset.minimumYield) : null;
        const maximum = root.dataset.maximumYield ? parseDecimal(root.dataset.maximumYield) : null;
        const input = root.querySelector('[data-yield-input]');
        const error = root.querySelector('[data-yield-error]');
        const rows = [...root.querySelectorAll('[data-ingredient]')];
        let selected = base;

        const showError = message => {
            if (input) input.setAttribute('aria-invalid', message ? 'true' : 'false');
            error.textContent = message;
            error.hidden = !message;
        };
        const setYield = (value, normalizeInput = true) => {
            if (!validYield(value, minimum, maximum)) {
                showError(french ? 'Saisissez un rendement positif respectant les limites affichées.' : 'Enter a positive yield within the displayed limits.');
                return;
            }
            selected = value;
            if (normalizeInput) input.value = decimalText(value, locale);
            root.querySelector('.selected-yield strong').textContent = decimalText(value, locale);
            for (const row of rows) {
                if (row.dataset.kind === 'Text' || !row.dataset.lower) continue;
                const scale = amount => root.dataset.scalable === 'true' && row.dataset.rule === 'Proportional' ?
                    scaleQuantity(amount, value, base) : amount;
                let text = displayNumber(scale(parseDecimal(row.dataset.lower)), locale);
                if (row.dataset.kind === 'Range' && row.dataset.upper) text += '–' + displayNumber(scale(parseDecimal(row.dataset.upper)), locale);
                row.querySelector('.quantity').textContent = text + (row.dataset.unit ? ' ' + row.dataset.unit : '');
            }
            showError('');
        };

        root.addEventListener('input', event => {
            if (event.target !== input) return;
            const value = parseDecimal(input.value, locale);
            if (value === null) showError(french ? 'Saisissez un nombre de portions valide.' : 'Enter a valid number of servings.');
            else setYield(value, false);
        }, { signal: controller.signal });
        root.addEventListener('change', event => {
            if (event.target.matches('input[type=checkbox]')) event.target.closest('[data-ingredient]').classList.toggle('checked', event.target.checked);
        }, { signal: controller.signal });
        root.addEventListener('click', event => {
            const action = event.target.closest('[data-portion-action]')?.dataset.portionAction;
            if (action === 'increase') setYield(addDecimal(selected, parseDecimal('1')));
            if (action === 'decrease') setYield(addDecimal(selected, parseDecimal('-1')));
            if (action === 'reset') setYield(base);
            if (action === 'clear') for (const row of rows) {
                row.querySelector('input[type=checkbox]').checked = false;
                row.classList.remove('checked');
            }
        }, { signal: controller.signal });

        root.querySelectorAll('fieldset[disabled], button[disabled], input[disabled]').forEach(element => element.disabled = false);
        root.querySelectorAll('[data-portion-status]').forEach(element => {
            const hidden = element.dataset.portionStatus !== 'ready';
            element.classList.toggle('status-hidden', hidden);
            element.setAttribute('aria-hidden', hidden ? 'true' : 'false');
        });
        root.dataset.portionReady = 'true';
        performance.mark('madness-kitchen:ingredients-ready');
    }
}

if (typeof document !== 'undefined') {
    initializePortions();
    document.addEventListener('madness-kitchen:page-updated', initializePortions);
}
