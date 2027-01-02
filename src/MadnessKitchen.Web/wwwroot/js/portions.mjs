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

const recipes = new WeakMap();

export function initializePortions() {
    for (const recipe of document.querySelectorAll('[data-recipe-widget]')) {
        const roots = [...recipe.querySelectorAll('[data-portion-widget]')];
        const previous = recipes.get(recipe);
        if (previous && previous.roots.length === roots.length && roots.every((root, index) => root === previous.roots[index] && root.dataset.portionReady === 'true')) continue;
        previous?.controller.abort();
        const controller = new AbortController();
        const signal = controller.signal;
        const widgets = [];
        const checked = new Map();
        let selected;
        const syncChecks = () => {
            for (const widget of widgets) for (const row of widget.rows) {
                const value = checked.get(row.dataset.ingredient) === true;
                row.querySelector('input[type=checkbox]').checked = value;
                row.classList.toggle('checked', value);
            }
        };
        for (const root of roots) {
            const locale = root.lang;
            const french = locale === 'fr-CA';
            const base = parseDecimal(root.dataset.baseYield);
            const minimum = root.dataset.minimumYield ? parseDecimal(root.dataset.minimumYield) : null;
            const maximum = root.dataset.maximumYield ? parseDecimal(root.dataset.maximumYield) : null;
            const input = root.querySelector('[data-yield-input]');
            const error = root.querySelector('[data-yield-error]');
            const rows = [...root.querySelectorAll('[data-ingredient]')];
            selected ??= base;
            const showError = message => {
                input?.setAttribute('aria-invalid', message ? 'true' : 'false');
                error.textContent = message;
                error.hidden = !message;
            };
            const render = (value, normalizeInput = true) => {
                if (input && normalizeInput) input.value = decimalText(value, locale);
                root.querySelector('.selected-yield strong').textContent = decimalText(value, locale);
                for (const row of rows) {
                    if (row.dataset.kind === 'Text' || !row.dataset.lower) continue;
                    const scale = amount => root.dataset.scalable === 'true' && row.dataset.rule === 'Proportional' ? scaleQuantity(amount, value, base) : amount;
                    let text = displayNumber(scale(parseDecimal(row.dataset.lower)), locale);
                    if (row.dataset.kind === 'Range' && row.dataset.upper) text += '–' + displayNumber(scale(parseDecimal(row.dataset.upper)), locale);
                    row.querySelector('.quantity').textContent = text + (row.dataset.unit ? ' ' + row.dataset.unit : '');
                }
                showError('');
            };
            const setYield = (value, normalizeInput = true) => {
                if (!validYield(value, minimum, maximum)) {
                    showError(french ? 'Saisissez un rendement positif respectant les limites affichées.' : 'Enter a positive yield within the displayed limits.');
                    return;
                }
                selected = value;
                for (const widget of widgets) widget.render(value, widget.root !== root || normalizeInput);
            };
            widgets.push({ root, rows, render });
            root.addEventListener('input', event => {
                if (event.target !== input) return;
                const value = parseDecimal(input.value, locale);
                if (value === null) showError(french ? 'Saisissez un nombre de portions valide.' : 'Enter a valid number of servings.');
                else setYield(value, false);
            }, { signal });
            root.addEventListener('change', event => {
                if (!event.target.matches('input[type=checkbox]')) return;
                checked.set(event.target.closest('[data-ingredient]').dataset.ingredient, event.target.checked);
                syncChecks();
            }, { signal });
            root.addEventListener('click', event => {
                const action = event.target.closest('[data-portion-action]')?.dataset.portionAction;
                if (action === 'increase') setYield(addDecimal(selected, parseDecimal('1')));
                if (action === 'decrease') setYield(addDecimal(selected, parseDecimal('-1')));
                if (action === 'reset') setYield(base);
                if (action === 'clear') { checked.clear(); syncChecks(); }
            }, { signal });
            root.querySelectorAll('fieldset[disabled], button[disabled], input[disabled]').forEach(element => element.disabled = false);
            root.querySelectorAll('[data-portion-status]').forEach(element => {
                const hidden = element.dataset.portionStatus !== 'ready';
                element.classList.toggle('status-hidden', hidden);
                element.setAttribute('aria-hidden', hidden ? 'true' : 'false');
            });
            root.dataset.portionReady = 'true';
        }
        const links = [...recipe.querySelectorAll('[data-method-link]')];
        const panels = [...recipe.querySelectorAll('[data-method-panel]')];
        recipe.addEventListener('click', event => {
            const link = event.target.closest('[data-method-link]');
            if (!link || !links.includes(link) || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            const panel = panels.find(p => p.dataset.methodPanel === link.dataset.methodLink);
            if (!panel) return;
            event.preventDefault();
            // Move the unique jump target before revealing the selected method.
            for (const widget of widgets) widget.root.id = 'ingredients-' + (widget.root.closest('[data-method-panel]')?.dataset.methodPanel ?? 'original');
            panel.querySelector('[data-portion-widget]').id = 'ingredients';
            for (const item of panels) item.hidden = item !== panel;
            const unavailable = recipe.querySelector('[data-method-unavailable]');
            if (unavailable) unavailable.hidden = true;
            for (const item of links) {
                if (item === link) item.setAttribute('aria-current', 'true');
                else item.removeAttribute('aria-current');
            }
            // No navigation, server request, or added history entry. Ordinary links remain the fallback.
            const url = new URL(link.href);
            history.replaceState(history.state, '', url);
            for (const item of document.querySelectorAll('[data-method-language], [data-method-jump]')) {
                const target = new URL(item.href);
                target.searchParams.set('method', link.dataset.methodLink);
                item.href = target.href;
            }
            const source = recipe.querySelector('[data-method-source]');
            if (source) source.textContent = 'Madness Kitchen · ' + url.href;
            const announcement = recipe.querySelector('[data-method-announcement]');
            announcement.textContent = announcement.dataset.prefix + link.dataset.methodName;
        }, { signal });
        recipes.set(recipe, { controller, roots });
        performance.mark('madness-kitchen:ingredients-ready');
    }
}

if (typeof document !== 'undefined') {
    initializePortions();
    document.addEventListener('madness-kitchen:page-updated', initializePortions);
}
