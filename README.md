<p align="center"><img src="assets/app-256.png" width="96" alt="Ayah Wall icon"></p>

<h1 align="center">Ayah Wall</h1>

<p align="center">Quran verses on your Windows wallpaper. Pick the verses you love, and see a different one each time you sign in.</p>

<p align="center"><img src="assets/screenshots/wallpaper-simple.jpg" alt="A verse with its translation on the Windows 11 wallpaper"></p>

## Features

- **A library of about 150 verses**, grouped by theme: hope, Allah, dua, mercy, trust, gratitude, worship, character, the Hereafter, the Quran, and short surahs. Tick the ones you want.
- **Your own verses too.** Type `2:255`, or a range like `2:285-286`, and consecutive ayat show together.
- **Rotation.** A new verse each time you sign in, or every 30 minutes, hour, 3 hours or day. Shuffled or in order.
- **22 translations** in 17 languages, plus optional transliteration.
- **Fonts and sizes.** Separate fonts and sizes for the Arabic and the translation, with line spacing and colours. One click adds free Quran fonts: Amiri, Amiri Quran, Scheherazade New, Noto Naskh Arabic and Reem Kufi.
- **Placement and style.** A 3×3 position grid, width and margin, and a frosted card, a solid card or just the text.
- **Your wallpaper stays yours.** The verse is drawn on top of your current wallpaper or any image you pick, and you can restore the original at any time.
- **Light.** With "each time I sign in" it sets the verse and closes, so nothing stays running.

## Looks

**Frosted card or just the text,** anywhere on the screen.

| Frosted card | Text only, bottom |
|---|---|
| <img src="assets/screenshots/wallpaper-frosted.jpg" alt="Frosted card on the right"> | <img src="assets/screenshots/wallpaper-bottom.jpg" alt="Text only at the bottom"> |

**Everything in one window,** with a live preview.

| Pick verses | Fonts, sizes, translations |
|---|---|
| <img src="assets/screenshots/app-verses.jpg" alt="The verse library"> | <img src="assets/screenshots/app-text.jpg" alt="Text settings"> |

## Download

1. Go to **[Releases](../../releases/latest)** and download `AyahWall.exe`.
2. Run `AyahWall.exe`. Nothing to install.
3. The first time, Windows may show **"Windows protected your PC"** because the app isn't code-signed. Click **More info → Run anyway**.

Works on Windows 10 and 11. It uses .NET Framework 4.8, which comes with Windows. Verses are downloaded the first time they're shown, then saved for offline use.

## How to use

| To… | Do this |
|---|---|
| Choose verses | **Verses** tab: tick them in the library |
| Add your own | Type `2:255` or `2:285-286` and press **Add** |
| Preview a verse | Click its row |
| Show more of a passage | **+ before** / **+ after** |
| Put it on the desktop | **Set as wallpaper** |
| Show another verse now | **Next**, or tray menu → **Next verse** |
| Change how often it changes | **General** tab → **Change the verse** |
| Use a different background | **General** tab → **Choose image…** |
| Go back to your old wallpaper | **General** tab → **Restore original wallpaper** |

Your settings are saved in `%APPDATA%\ayah-wall\settings.json`.

## Build from source

No SDK needed. The build uses the C# compiler and WPF that come with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The exe lands in `dist\`.

To take screenshots without changing your wallpaper, run `dist\AyahWall.exe --snap <folder>`. It saves the app window and the rendered wallpaper there. Set `AYAHWALL_DIR` to a folder first to use separate settings.

## Credits

- Quran text and translations: [alquran.cloud](https://alquran.cloud) (Tanzil Quran text). Each translation remains under its publisher's terms.
- Optional fonts from Google Fonts, under the SIL Open Font License. They're downloaded only when you ask.

## License

[MIT](LICENSE). Quran text, translations and fonts keep their own terms.
