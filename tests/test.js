import Soup from 'gi://Soup?version=3.0';
import Gio from 'gi://Gio';
import {read, budget, usd, usedPercentage} from '../gnome-extension/client.js';
for (const [units, usage, value, left, level, cap] of [
    [60, 75, 100, 25, 1, '$100.00'], [5, 101, 100, 0, 2, '$100.00'],
    [55, 20, 9999999, 55, 0, '∞'], [0, 20, 100, 0, 2, '$100.00'],
]) {
    const b = budget({units: String(units), nanos: 0, currencyCode: 'USD'}, {usage, value}, 25);
    if (b.left !== left || b.level !== level || b.capText !== cap)
        throw Error('Budget mismatch');
}
for (const [left, total, expected] of [
    [0,250,'100%'],
    [0.01,250,'99%'],
    [25,250,'90%'],
    [125,250,'50%'],
    [246.33,250,'1%'],
    [249.99,250,'<1%'],
    [250,250,'0%'],
    [400,250,'0%'],
    [90,120,'25%'],
    [7,0,'—']])
    if (usedPercentage(left, total) !== expected) throw Error('Percentage mismatch');
if (ARGV.includes('--live')) {
    const input = Gio.File.new_for_path('/dev/stdin').load_contents(null)[1];
    const b = await read(new Soup.Session({timeout: 15}), new TextDecoder().decode(input).trim(), '', 25);
    print(usd(b.left), usd(b.spent), b.capText);
}
print('Passed');
