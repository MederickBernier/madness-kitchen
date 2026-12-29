export function afterWebStarted(blazor) {
    blazor.addEventListener('enhancedload', () => document.dispatchEvent(new Event('madness-kitchen:page-updated')));
}
