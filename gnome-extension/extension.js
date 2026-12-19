import Gio from 'gi://Gio';
import GLib from 'gi://GLib';
import Soup from 'gi://Soup?version=3.0';
import Clutter from 'gi://Clutter';
import St from 'gi://St';
import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import * as PanelMenu from 'resource:///org/gnome/shell/ui/panelMenu.js';
import * as PopupMenu from 'resource:///org/gnome/shell/ui/popupMenu.js';
import {read, lookup, usd, usedPercentage} from './client.js';

export default class Fireworks extends Extension {
    enable() {
        this.settings = this.getSettings();
        this.button = new PanelMenu.Button(0.5, 'Fireworks AI');
        const box = new St.BoxLayout();
        box.add_child(new St.Icon({gicon: Gio.icon_new_for_string(this.path + '/icons/burst.svg'),
            style_class: 'system-status-icon'}));
        this.label = new St.Label({y_align: Clutter.ActorAlign.CENTER});
        box.add_child(this.label);
        this.button.add_child(box);
        const menu = this.button.menu;
        function row(text = '', style_class = '') {
            const item = new PopupMenu.PopupBaseMenuItem({reactive: false, can_focus: false});
            const label = new St.Label({text, style_class});
            item.add_child(label);
            menu.addMenuItem(item);
            return label;
        }
        row('FIREWORKS AI    /    AVAILABLE', 'fw-footer');
        this.amount = row();
        this.credit = row();
        this.month = row();
        this.status = row('', 'fw-footer');
        menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        menu.addAction('Refresh now', () => this.poll());
        menu.addAction('Billing', () => Gio.AppInfo.launch_default_for_uri('https://fireworks.ai/billing', null));
        menu.addAction('Settings…', () => this.openPreferences());
        Main.panel.addToStatusArea(this.uuid, this.button);
        this.signal = this.settings.connect('changed::revision', () => this.restart());
        this.timer = GLib.timeout_add_seconds(GLib.PRIORITY_DEFAULT, 300, () => {
            this.poll();
            return GLib.SOURCE_CONTINUE;
        });
        this.restart();
    }

    restart() {
        this.session?.abort();
        this.session = new Soup.Session({timeout: 15});
        this.busy = false;
        this.level = 0;
        this.unavailable('Refreshing…');
        this.poll();
    }

    unavailable(reason) {
        this.label.style_class = 'fw-amount fw-muted';
        this.amount.style_class = 'fw-hero fw-muted';
        this.label.text = this.amount.text = '—';
        this.credit.text = this.month.text = '';
        this.status.text = reason;
    }

    async poll() {
        if (this.busy) return;
        const session = this.session;
        this.busy = true;
        this.status.text = 'Refreshing…';
        try {
            const key = await lookup();
            if (session !== this.session) return;
            if (!key) return this.unavailable('Add an API key in Settings');
            const b = await read(session, key, this.settings.get_string('account'),
                this.settings.get_int('warning'));
            if (session !== this.session) return;
            const color = ['fw-ok', 'fw-low', 'fw-empty'][b.level];
            this.label.style_class = 'fw-amount ' + color;
            this.amount.style_class = 'fw-hero ' + color;
            this.amount.text = usd(b.left);
            const percent = this.settings.get_boolean('percent');
            this.label.text = percent
                ? usedPercentage(b.left, this.settings.get_double('total')) : this.amount.text;
            this.credit.text = 'Credit     ' + usd(b.credit);
            this.month.text = 'Month    ' + usd(b.spent) + ' / ' + b.capText;
            this.status.text = b.account + '   •   Updated ' + new Date().toLocaleTimeString();
            if (b.level > this.level)
                Main.notify('Fireworks AI', this.label.text + (percent ? ' used' : ' remaining'));
            this.level = b.level;
        } catch (e) {
            if (session === this.session)
                this.unavailable(/^(HTTP \d{3}|Enter account ID in Preferences|Invalid account ID)$/.test(e.message)
                    ? e.message : 'Billing unavailable • Check keyring and network');
        } finally {
            if (session === this.session) this.busy = false;
        }
    }

    disable() {
        GLib.Source.remove(this.timer);
        this.settings.disconnect(this.signal);
        this.session.abort();
        this.button.destroy();
        this.session = this.settings = this.button = null;
        this.label = this.amount = this.credit = this.month = this.status = null;
    }
}
