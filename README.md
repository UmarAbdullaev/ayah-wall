# Ayah Wall

Puts Quran verses on your Windows wallpaper. The verse sits in a frosted card on top of your current wallpaper, and the card style, position, fonts and sizes are all adjustable.

![Ayah Wall: a verse on the Windows 11 wallpaper](assets/screenshots/wallpaper-simple.jpg)

| Frosted card | Text only, bottom |
|---|---|
| ![Frosted card](assets/screenshots/wallpaper-frosted.jpg) | ![Text only at the bottom](assets/screenshots/wallpaper-bottom.jpg) |

| Pick verses | Fonts, sizes, translations |
|---|---|
| ![Verse library](assets/screenshots/app-verses.jpg) | ![Text settings](assets/screenshots/app-text.jpg) |

## Download

Get `AyahWall.exe` from the [latest release](https://github.com/UmarAbdullaev/ayah-wall/releases/latest). It's one file with nothing to install, and it runs on Windows 10 and 11.

The exe isn't code-signed, so the first time you run it Windows may show "Windows protected your PC". Click **More info → Run anyway**.

## Build


```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This produces `dist\AyahWall.exe`. It uses the C# compiler that ships with Windows (.NET Framework 4.8), so there is nothing to install.

## Use

- **Verses tab:** tick verses from the built-in library (about 150, grouped by theme) or add your own (`2:255`, `2:285-286`, or `112` for a whole short surah). Click a row to preview it. Ticked verses form the rotation pool.
- **+ before / + after:** extend the current verse by one ayah (up to 15 ayat).
- **Text tab:** Arabic script style, Arabic font, translation (22 options), transliteration, text font, sizes, line spacing and colours. *Get Quran fonts* downloads Amiri, Amiri Quran, Scheherazade New, Noto Naskh and Reem Kufi into the app's own folder.
- **Layout tab:** 3×3 position grid, card width, edge margin, card style (frosted, solid, or text only) and tint.
- **General tab:** how often the verse changes (each sign-in, or every 30 min, 1 h, 3 h or day), shuffle or in-order, start with Windows, background image, and restoring your original wallpaper.

With **Each time I sign in**, the app starts at login, sets the next verse and exits. Timed rotation keeps it running in the tray.

Data (settings, cache, fonts, rendered wallpaper) lives in `%APPDATA%\ayah-wall`. Verse text comes from api.alquran.cloud and is cached for offline use.

## Credits

- Quran text and translations: [alquran.cloud](https://alquran.cloud) (Tanzil Quran text). Each translation remains under its publisher's terms.
- Optional fonts (Amiri, Scheherazade New, Noto Naskh Arabic, Reem Kufi) come from Google Fonts under the SIL Open Font License and are downloaded on request.

## License

[MIT](LICENSE). The code is free to use, change and share. Quran text, translations and fonts keep their own terms (see Credits).
