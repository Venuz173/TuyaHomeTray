# Tuya Home Tray

A small Windows tray app to control your Tuya Smart / Smart Life devices from your PC,
built on the **official Tuya Cloud API**.

> Inspired by [mgkha/Win-TuyaSmart](https://github.com/mgkha/Win-TuyaSmart), whose login
> endpoint no longer works for most accounts. This is a new implementation written from scratch.
>
> Not affiliated with or endorsed by Tuya.

## Status

Early development (v0.4). Working on:

- [x] Connect to Tuya Cloud API (auto token refresh, no more "logged out")
- [x] List devices, turn them ON/OFF
- [x] Start with Windows (starts quietly in the tray)
- [x] Readable device types and app logo
- [x] Tick several devices to turn them ON/OFF or hide them at once
- [x] Hide unused devices from the list (View > Show hidden devices to bring them back)
- [x] Menu bar with About and Check for updates
- [ ] Global hotkeys
- [ ] Camera live view
- [ ] Brightness, curtains and scenes
- [ ] Local (LAN) control

## Requirements

- Windows 10/11
- .NET 10 Desktop Runtime
- A free Tuya IoT Platform developer account

## Setup

1. Sign up at <https://iot.tuya.com> and create a **Cloud Project**
   (Industry: Smart Home, Development Method: Smart Home).
2. In the project, open **Devices → Link App Account** and scan the QR code
   with the Tuya Smart / Smart Life app (from the **Me** tab).
3. Run Tuya Home Tray once. It creates
   `%APPDATA%\TuyaHomeTray\config.json`. Fill in:
   - `Endpoint`: the API endpoint of your project's data center
     (for example `https://openapi.tuyaus.com`, `https://openapi.tuyaeu.com`)
   - `AccessId` and `AccessSecret`: from the project **Overview** page
4. Start the app again.

Your secret stays on your PC. `config.json` is outside the repository and listed in `.gitignore`.

## Build

Open `TuyaHomeTray.sln` in Visual Studio 2022 or newer, then build and run.

## License

MIT
