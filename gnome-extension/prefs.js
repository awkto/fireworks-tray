import Gtk from 'gi://Gtk?version=4.0';
import Adw from 'gi://Adw';
import Secret from 'gi://Secret?version=1';
import {ExtensionPreferences} from 'resource:///org/gnome/Shell/Extensions/js/extensions/prefs.js';
import {schema, attrs} from './client.js';

export default class Preferences extends ExtensionPreferences {
    fillPreferencesWindow(window) {
        const settings = this.getSettings();
        const page = new Adw.PreferencesPage();
        window.add(page);
        const group = new Adw.PreferencesGroup({title: 'Fireworks AI',
            description: 'Leave the key blank to keep the saved key. Account ID is optional for a single account.'});
        page.add(group);
        const key = new Adw.PasswordEntryRow({title: 'New API key'});
        const account = new Adw.EntryRow({title: 'Account ID', text: settings.get_string('account')});
        const warning = new Adw.SpinRow({title: 'Low balance warning (USD)',
            adjustment: new Gtk.Adjustment({lower: 0, upper: 1000000, step_increment: 1,
                value: settings.get_int('warning')})});
        group.add(key);
        group.add(account);
        group.add(warning);
        const percent = new Adw.SwitchRow({title: 'Show percentage in tray and alerts',
            active: settings.get_boolean('percent')});
        const total = new Adw.SpinRow({title: 'Total for 100% (USD)', digits: 2,
            sensitive: percent.active, adjustment: new Gtk.Adjustment({
                lower: 0.01, upper: 10000000, step_increment: 1, value: settings.get_double('total')})});
        percent.connect('notify::active', () => { total.sensitive = percent.active; });
        group.add(percent);
        group.add(total);
        const buttons = new Adw.ActionRow({title: 'GNOME Keyring'});
        group.add(buttons);
        const save = new Gtk.Button({label: 'Save', valign: Gtk.Align.CENTER});
        const forget = new Gtk.Button({label: 'Forget key', valign: Gtk.Align.CENTER});
        buttons.add_suffix(forget);
        buttons.add_suffix(save);
        function update(clear) {
            buttons.sensitive = false;
            function finish(_, result) {
                try {
                    if (clear)
                        Secret.password_clear_finish(result);
                    else if (result && !Secret.password_store_finish(result))
                        throw Error();
                    settings.set_string('account', account.text.trim());
                    settings.set_int('warning', Math.round(warning.value));
                    settings.set_double('total', total.value);
                    settings.set_boolean('percent', percent.active);
                    settings.set_int('revision', settings.get_int('revision') + 1);
                    key.text = '';
                    buttons.title = clear ? 'Key removed' : 'Saved';
                } catch {
                    buttons.title = 'Check keyring access';
                } finally {
                    buttons.sensitive = true;
                }
            }
            if (clear)
                Secret.password_clear(schema, attrs, null, finish);
            else if (key.text.trim())
                Secret.password_store(schema, attrs, Secret.COLLECTION_DEFAULT,
                    'Fireworks Tray', key.text.trim(), null, finish);
            else
                finish();
        }
        save.connect('clicked', () => update(false));
        forget.connect('clicked', () => update(true));
    }
}
