# JellyTag

<p align="center">
  <img src="Jellytag/Jellyfin.Plugin.JellyTag/JellyTag.png"
       alt="JellyTag logo" />
</p>

<!--toc:start-->

- [Compatibility](#compatibility)
- [Features](#features)
- [Screenshots](#screenshots)
- [Installation](#installation)
- [Configuration](#configuration)
- [Custom badges](#custom-badges)
- [How it works](#how-it-works)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)

<!--toc:end-->

Jellyfin plugin that overlays quality badges (resolution, HDR, codec, audio,
language) on your media images: posters, thumbs, backdrops and logos. Badges
are rendered server-side, so they appear on **all Jellyfin clients** without
any client configuration.

## Compatibility

| JellyTag | Jellyfin                             |
| -------- | ------------------------------------ |
| 4.x, 3.x | 12.x (built and tested against 12.4) |
| 2.x      | 10.11 (not maintained)               |

## Features

- **Multi-category badges**: resolution, HDR and Dolby Vision, video codec,
  audio, language flags and subtitles.
- **All clients**: badges are drawn on the server, not in the client.
- **Optional video length badge** (e.g. `1h 52m`) on movies and episodes,
  disabled by default.
- **Optional rating badges**: the community (TMDB or IMDb) and critic (Rotten
  Tomatoes) ratings already stored by Jellyfin, disabled by default.
- **Badge profiles**: named sets of badge settings, assigned per library;
  a library can also be left without badges.
- **Per image type**: poster, thumb, backdrop and logo each have their own
  settings, or follow another image type with a size reduction.
- **Nine positions**: each position holds a zone of panels (one panel per
  category), laid out horizontally or vertically, line by line.
- **Per panel**: size, style, colors and show mode ("highest only", "all", or
  the default audio track).
- **SVG or text badges**, with customizable colors, opacity and corner radius.
- **Custom badges**: replace any default badge with your own SVG, PNG or JPEG.
- **Live preview** in the configuration page.
- **Library badges**, **configuration export/import**, **disk cache**.

## Screenshots

![Library view with badges](Jellytag/Jellyfin.Plugin.JellyTag/screenshots/library.png)
![Zoomed poster](Jellytag/Jellyfin.Plugin.JellyTag/screenshots/big.png)
![Configuration page](Jellytag/Jellyfin.Plugin.JellyTag/screenshots/config.png)

## Installation

1. In the Jellyfin dashboard, add this plugin repository:
   `https://raw.githubusercontent.com/Atilil/jellyfin-plugins/main/manifest.json`
2. Install **JellyTag** from the plugin catalog, then restart Jellyfin.

## Configuration

The settings are on the plugin page in the Jellyfin dashboard:

- **Enable JellyTag**: the switch at the top of the page.
- **Badge profiles**: the Default profile always exists and is used by every
  library without an assignment; add, rename or delete other profiles.
- **Libraries**: the badge profile of each library, or no badges. An item in
  several libraries uses the first of them in the list; an item in any
  library without badges gets none.
- **Image types** (poster, thumb, backdrop, logo): badges on or off, own
  settings or the same as another image type with a size reduction. Episode
  images use the thumb settings and can be left without badges.
- **Zones**: the panels at one of the nine positions of the image, with their
  direction (horizontal or vertical), side and top/bottom margins and the gap
  between panels. Panels are added to a zone and moved between lines and zones
  with the arrows or by drag and drop.
- **Panels** (resolution, HDR, codec, audio, language, subtitles, video length,
  rating, library): badges to show, image or text style, size, gap between
  badges, show mode, text colors and per-badge color overrides.
- **Performance**: output format (JPEG or WebP), quality, cache duration.

## Custom badges

Any default badge can be replaced by your own image, or by your own text for
text-style badges:

- in the **Custom badges** part of each panel's settings in the configuration
  page;
- or through the API: `POST /JellyTag/CustomBadge/{badgeKey}` to upload,
  `DELETE` on the same path to revert to the default.

Custom badges are stored in Jellyfin's data folder (`<data>/jellytag`) and
survive plugin updates. Rendered images are cached in Jellyfin's cache folder
(`<cache>/jellytag`).

## How it works

JellyTag intercepts Jellyfin image requests, reads the media quality from the
item metadata, draws the badges onto the image (SkiaSharp, with the libraries
bundled in Jellyfin) and caches the result on disk.

## Troubleshooting

- **Badges not appearing**: check that JellyTag is enabled, that the library
  is not set to "No badges", that the image type has badges on (and, for
  episodes, the badge profile too) and has panels, then clear the browser cache
  and the plugin image cache.
- **Clearing the cache**: "Clear cache" button in the configuration page.
- **Performance**: increase the cache duration, lower the JPEG quality, remove
  the panels you do not need.

## Credits

Some language flags come from
[flag-icons](https://github.com/lipis/flag-icons) (MIT), see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

---

_This plugin is developed with AI assistance (Claude)._

### Parental rating badges

JellyTag can display parental content classifications directly on media posters.

Supported classifications include:

- Movies: G, PG, PG-13, R, NC-17, NR, and Unrated
- Television: TV-Y, TV-Y7, TV-G, TV-PG, TV-14, and TV-MA

Ratings are read from Jellyfin's existing `OfficialRating` metadata.

To enable parental-rating badges:

1. Open **Dashboard ? Plugins ? JellyTag**.
2. Select the desired badge profile.
3. Open the **Poster** image settings.
4. Add the **Parental rating** panel to your preferred position.
5. Save the configuration.

The badges can be positioned independently of resolution badges. For example, parental ratings can appear in the upper-right corner while resolution badges appear in the lower-left.

Items without a supported parental classification do not receive a parental-rating badge.
