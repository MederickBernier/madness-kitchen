import assert from 'node:assert/strict';
import { parseDecimal, decimalText, validYield, scaleQuantity, displayNumber, addDecimal } from './portions.mjs';

let input = '';
for await (const chunk of process.stdin) input += chunk;
const vectors = JSON.parse(input);
for (const item of vectors.parsing) {
    const parsed = parseDecimal(item.input, item.locale);
    assert.equal(parsed !== null, item.valid, JSON.stringify(item));
    if (parsed) {
        assert.equal(decimalText(parsed, item.locale), item.value, JSON.stringify(item));
        assert.equal(validYield(parsed), item.yieldValid, JSON.stringify(item));
    }
}
for (const item of vectors.scaling) {
    const value = scaleQuantity(parseDecimal(item.amount), parseDecimal(item.selected), parseDecimal(item.baseYield));
    assert.equal(decimalText(value), item.value, JSON.stringify(item));
    assert.equal(displayNumber(value, 'en'), item.en, JSON.stringify(item));
    assert.equal(displayNumber(value, 'fr-CA'), item.fr, JSON.stringify(item));
}
for (const item of vectors.adding) {
    assert.equal(decimalText(addDecimal(parseDecimal(item.a), parseDecimal(item.b))), item.value, JSON.stringify(item));
}
assert.equal(validYield(parseDecimal('2'), parseDecimal('3'), parseDecimal('8')), false);
assert.equal(validYield(parseDecimal('8'), parseDecimal('3'), parseDecimal('8')), true);
assert.equal(validYield(parseDecimal('9'), parseDecimal('3'), parseDecimal('8')), false);
console.log(`Decimal parity: ${vectors.parsing.length} parsing, ${vectors.scaling.length} scaling, ${vectors.adding.length} addition vectors passed.`);
