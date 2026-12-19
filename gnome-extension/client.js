import Secret from 'gi://Secret?version=1';
import Soup from 'gi://Soup?version=3.0';

export const schema = new Secret.Schema('io.github.awkto.FireworksTray',
    Secret.SchemaFlags.NONE, {service: Secret.SchemaAttributeType.STRING});
export const attrs = {service: 'fireworks-tray'};

export function lookup() {
    return new Promise((resolve, reject) => {
        Secret.password_lookup(schema, attrs, null, (_, result) => {
            try { resolve(Secret.password_lookup_finish(result)); }
            catch (e) { reject(e); }
        });
    });
}

export const usd = n => n.toLocaleString('en-US', {style: 'currency', currency: 'USD'});

export function usedPercentage(left, total) {
    if (!(total > 0)) return '—';
    if (left <= 0) return '100%';
    if (left >= total) return '0%';
    const ratio = (total - left) * 100 / total;
    if (ratio + 1e-10 < 1) return '<1%';
    return Math.min(99, Math.round(ratio + 1e-10)) + '%';
}

export function budget(money, quota, warning) {
    const fields = [money.units, money.nanos, quota.usage, quota.value];
    if (money.currencyCode !== 'USD' || fields.some(n =>
        !['number', 'string'].includes(typeof n) || !String(n).trim() || !Number.isFinite(Number(n))))
        throw Error('Invalid billing response');
    const [units, nanos, spent, cap] = fields.map(Number);
    const credit = units + nanos / 1e9;
    const left = Math.max(0, Math.min(credit, cap - spent));
    return {credit, spent, capText: cap === 9999999 ? '∞' : usd(cap),
        left, level: left === 0 ? 2 : left <= warning ? 1 : 0};
}

export async function read(session, key, account, warning) {
    async function get(path) {
        const msg = Soup.Message.new('GET', 'https://api.fireworks.ai/v1/' + path);
        msg.add_flags(Soup.MessageFlags.NO_REDIRECT);
        msg.request_headers.append('Authorization', 'Bearer ' + key);
        const bytes = await new Promise((resolve, reject) => {
            session.send_and_read_async(msg, 0, null, (source, result) => {
                try { resolve(source.send_and_read_finish(result)); }
                catch (e) { reject(e); }
            });
        });
        if (msg.status_code !== 200)
            throw Error('HTTP ' + msg.status_code);
        return JSON.parse(new TextDecoder().decode(bytes.get_data()));
    }
    if (!account) {
        const {accounts} = await get('accounts');
        if (accounts.length !== 1)
            throw Error('Enter account ID in Preferences');
        account = accounts[0].name.split('/').pop();
    }
    if (!/^[a-zA-Z0-9_-]+$/.test(account))
        throw Error('Invalid account ID');
    const path = 'accounts/' + account + '/';
    const {money} = await get(path + 'balance');
    const quota = await get(path + 'quotas/monthly-spend-usd');
    return {account, ...budget(money, quota, warning)};
}
