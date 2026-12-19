# fireworks-tray

A Windows tray app and GNOME Shell extension for prepaid Fireworks AI accounts.
Runs alongside [claude-tray](https://github.com/awkto/claude-tray) and
[codex-tray](https://github.com/awkto/codex-tray).

**[Download the latest release](https://github.com/awkto/fireworks-tray/releases/latest)**

![Prepaid balance with unlimited monthly cap](docs/credit.png) ![Low monthly headroom](docs/monthly.png)

Click the burst icon to see prepaid credit and monthly spend together in the same popup.
Available dollars are the smaller of your credit and the unused portion of your monthly cap,
floored at zero. For example, with $80 credit and $95 spent against a $100 cap, you have
$5 available. A cap of $9,999,999 displays as **∞**. The calculation still uses the reported value.

The Windows icon changes colour and shows dollars on hover. GNOME puts the amount beside
the icon. Green means above your warning level, orange means low (default $25), red
means exhausted, and grey means unavailable. Both notify on entering low or exhausted
states, including at startup. Each checks every five minutes and offers manual refresh.
Billing can lag behind usage. Other service limits and automatic credit reloads can affect access.

## Percentage mode

In Settings, enable **Show % used in tray and alerts**, enter **Starting balance (USD)**
and save. The default reference is $250. With $25 available, the tray shows 90% used.
After a top-up, adjust the total yourself if your reference amount changes.
The setting is local and has no effect on Fireworks billing or auto-reload.

Usage starts at 0% when available funds meet or exceed the starting balance.
It rises as available dollars fall, including when the monthly cap limits spending.
The tray shows <1% for small positive usage and rounds to the nearest whole percent
up to 99%. Only zero available funds shows 100%.
Windows replaces the burst with the percentage. Both trays and their alerts hide
dollar values in this mode. Click to see the full dollar breakdown.
The low balance warning is still set in dollars.

## Windows

Run the x64 setup EXE for a per-user install with optional startup at login, or extract
the portable x64 or ARM64 ZIP and run `fireworks-tray.exe`. Builds are unsigned.
Click the tray icon, choose **Settings**, paste a Fireworks API key and save.
Clear the key and save to disconnect. Windows encrypts the settings with user-scoped DPAPI
in `%LOCALAPPDATA%\fireworks-tray\settings.dat`.

## GNOME Shell 45–50

On Debian or Ubuntu install the downloaded package with
`sudo apt install ./fireworks-tray_*_all.deb`. Alternatively, install the per-user ZIP
with `gnome-extensions install --force fireworks-tray@awkto.github.io.shell-extension.zip`.
The ZIP requires libsoup 3 and libsecret with their GObject introspection bindings.
Use one installation method. Log out and back in, then run

```sh
gnome-extensions enable fireworks-tray@awkto.github.io
gnome-extensions prefs fireworks-tray@awkto.github.io
```

Paste the key and click **Save**. The extension uses the desktop Secret Service
(GNOME Keyring). Choose **Forget key** before uninstalling to discard the saved key.

## Data and access

This is an unofficial community project. The clients make read-only requests directly
to api.fireworks.ai. Use a key with access to account billing and quotas. If the key can
see several accounts, enter the account ID without the `accounts/` prefix in Settings.
Otherwise the client discovers the account with `GET /v1/accounts`.

* `GET /v1/accounts/{id}/balance` supplies USD units and nanos. This endpoint is used by
  Fireworks tooling and may change.
* `GET /v1/accounts/{id}/quotas/monthly-spend-usd` supplies current usage and cap.

See [Fireworks account quotas](https://docs.fireworks.ai/guides/quotas_usage/account-quotas)
and [Billing](https://fireworks.ai/billing). Postpaid accounts may report no prepaid credit.

## Build and test

Use .NET 8 for Windows. On Linux use GJS with libsoup 3 and libsecret, GLib schema
tools, Python 3 and dpkg-deb.

```sh
dotnet build src/FireworksTray -c Release
dotnet run --project tests
gjs -m tests/test.js
bash tools/pack-gnome.sh
bash tools/pack-deb.sh 1.0.0
```

Both test programs accept an optional `--live` flag and read the key from standard input
in that mode. CI uses synthetic data only. The Windows smoke harness captures sample
popups in the windows-ui artifact. Version tags build the installer, portable apps,
extension, Debian package and checksums.
