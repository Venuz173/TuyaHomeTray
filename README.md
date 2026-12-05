<p align="center">
  <img src="docs/banner.png" alt="Tuya Home Tray: control your Tuya Smart and Smart Life devices from the Windows tray" width="100%">
</p>

<p align="center">
  <b>Control your Tuya Smart / Smart Life devices from the Windows tray.</b><br>
  Lights, sockets and switches, one click away. Built on the official Tuya Cloud API.
</p>

<p align="center">
  <a href="https://github.com/Venuz173/TuyaHomeTray/releases/latest"><img src="https://img.shields.io/github/v/release/Venuz173/TuyaHomeTray?color=f97316&label=release" alt="Latest release"></a>
  <a href="https://github.com/Venuz173/TuyaHomeTray/releases"><img src="https://img.shields.io/github/downloads/Venuz173/TuyaHomeTray/total?color=ea580c&label=downloads" alt="Downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Venuz173/TuyaHomeTray?color=fb923c" alt="MIT license"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/Tuya-Cloud%20API-FF6A13" alt="Tuya Cloud API">
</p>

<p align="center">
  <a href="https://github.com/Venuz173/TuyaHomeTray/releases/latest">
    <img src="https://img.shields.io/badge/Download-Latest%20version-f97316?style=for-the-badge&logo=github&logoColor=white" alt="Download the latest version">
  </a>
</p>

<p align="center"><sub>⚠️ Community project. Not affiliated with or endorsed by Tuya.</sub></p>

---

## ✨ Features

| | Feature | What it does |
|:-:|---|---|
| 🏠 | **Tray app** | Lives next to the clock. Closing the window keeps it running in the tray. |
| 💡 | **One-click ON / OFF** | Double-click a device to switch it on or off. |
| ✅ | **Bulk control** | Tick several devices and turn them all ON or OFF at once. |
| 🙈 | **Hide devices** | Keep the list clean. Hidden devices stay in your Tuya account. |
| 🚀 | **Start with Windows** | Starts quietly in the tray and waits for the internet if needed. |
| 🔄 | **Never logged out** | The access token renews itself in the background. |
| 🏷️ | **Readable device types** | Shows "Socket", "Light", "Camera" instead of Tuya codes. |
| 🔔 | **Update check** | *Help > Check for updates* tells you when a new version is out. |

## 📥 Download

Get the latest version from the **[Releases page](https://github.com/Venuz173/TuyaHomeTray/releases/latest)**:

| File | Size | Needs |
|---|---|---|
| `TuyaHomeTray-x.y.z-win-x64.zip` | larger | Nothing, works on any Windows 10/11 PC |
| `TuyaHomeTray-x.y.z-win-x64-small.zip` | small | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |

> [!TIP]
> Unzip `TuyaHomeTray.exe` to a folder it can stay in, for example `%LOCALAPPDATA%\Programs\TuyaHomeTray`,
> before you turn on **Start with Windows**.

> [!NOTE]
> Windows SmartScreen may warn about an unknown publisher because the app is not code-signed yet.
> Choose **More info > Run anyway**.

## 🛠️ Setup

You need a free Tuya developer account once, so the app can talk to your devices through the official API.

1. **Create a cloud project.** Sign up at [iot.tuya.com](https://iot.tuya.com), then go to
   *Cloud > Development > Create Cloud Project* (Industry: **Smart Home**, Development Method: **Smart Home**).
2. **Pick the right data center.** It must match your app account, or linking fails.
   See Tuya's [account data center list](https://developer.tuya.com/en/docs/iot/oem-app-data-center-distributed?id=Kafi0ku9l07qb).
3. **Link your app account.** In the project open *Devices > Link App Account > Add App Account*
   and scan the QR code from the **Me** tab of the Tuya Smart or Smart Life app.
4. **Turn on IoT Core.** Subscribe to the free *IoT Core* trial and make sure it is listed in the project's *Service API* tab.
5. **Allow control.** In *Devices*, set the permission of the devices you want to switch to **Controllable**.
6. **Add your keys.** Start Tuya Home Tray. It opens `%APPDATA%\TuyaHomeTray\config.json`. Fill it in and restart the app:

```json
{
  "Endpoint": "https://openapi.tuyaus.com",
  "AccessId": "your Access ID from the project Overview",
  "AccessSecret": "your Access Secret from the project Overview",
  "Uid": ""
}
```

<details>
<summary><b>Which endpoint do I use?</b></summary>

Use the endpoint of your project's data center:

| Data center | Endpoint |
|---|---|
| Western America | `https://openapi.tuyaus.com` |
| Central Europe | `https://openapi.tuyaeu.com` |
| India | `https://openapi.tuyain.com` |
| China | `https://openapi.tuyacn.com` |

For other data centers, check the endpoint shown in Tuya's API documentation for your region.
</details>

<details>
<summary><b>Troubleshooting</b></summary>

| Message in the status bar | What to do |
|---|---|
| *Signature invalid* | Check `AccessId` / `AccessSecret`, and that your PC clock is correct. |
| *IoT Core is not active* | Subscribe to the free IoT Core trial and authorize it in *Service API*. |
| *Permission denied* | Check the endpoint (data center) and set the device permission to **Controllable**. |
| *No devices found* | Make sure your app account is linked to the cloud project. |
</details>

🔒 Your secret stays on your PC. `config.json` is stored outside the project folder and is never uploaded.

## 🗺️ Roadmap

- [x] Device list with ON / OFF, bulk control and hidden devices
- [x] Start with Windows, app logo, About and update check
- [ ] Global hotkeys (for example <kbd>Ctrl</kbd>+<kbd>Alt</kbd>+<kbd>1</kbd> for a lamp)
- [ ] Camera live view
- [ ] Brightness, curtains and scenes
- [ ] Local (LAN) control without the cloud

Have an idea or found a bug? [Open an issue](https://github.com/Venuz173/TuyaHomeTray/issues).

## 🧑‍💻 Build from source

1. Install [Visual Studio 2022 or newer](https://visualstudio.microsoft.com/) with the **.NET desktop development** workload.
2. Open `TuyaHomeTray.sln`, choose **Release**, then **Build > Build Solution** and run.

Releases are built automatically by GitHub Actions when a new release is published.

## 🙏 Acknowledgements

Inspired by [mgkha/Win-TuyaSmart](https://github.com/mgkha/Win-TuyaSmart), whose login method no longer works
for most accounts. Tuya Home Tray is a new implementation written from scratch.

## 📄 License

[MIT](LICENSE) © Venuz173
