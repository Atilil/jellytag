# JellyTag

JellyTag draws quality badges (resolution, HDR, codec, audio, languages…) on the
images Jellyfin serves.
This glossary fixes the words used for its settings, in the code, the
configuration page and the docs.

## Language

### Profiles and libraries

**Profile**:
A named set of badge settings, used by the libraries assigned to it. Shown as
"Badge profile".
_Avoid_: Preset (reserved for a pre-filled profile), settings group, device
profile

**Default profile**:
The profile that always exists and cannot be deleted; it is used by every
library without an assignment.
_Avoid_: Global settings

**Library assignment**:
The choice, for one Jellyfin library, of the profile it uses, or of no badges at
all.

**Excluded library**:
A library assigned to no badges. An item that belongs to any excluded library
gets no badges, whatever its other libraries.
_Avoid_: None profile, disabled library

### Images and placement

**Image type**:
One kind of Jellyfin image that can carry badges: poster, thumb, backdrop or
logo. The poster is Jellyfin's Primary image; an episode's Primary image counts
as a thumb.
_Avoid_: Thumbnail

**Same as**:
An image type that draws the badges of another image type of the same profile,
live, instead of its own. It has no badges while that image type is disabled.
_Avoid_: Copy

**Size reduction**:
How much smaller the badges are on an image type set to Same as, compared with
the image type it follows.

**Position**:
One of the nine places of an image where badges can be drawn (top left, top
center, middle right…).
_Avoid_: Corner

**Zone**:
The panels drawn at one position of an image type, with their direction, margins
and panel gap.
_Avoid_: Corner, group, badge group

**Direction**:
How a zone lays out its content: horizontal (badges side by side, lines stacked)
or vertical (badges one under the other, lines side by side).
_Avoid_: Arrangement, layout, rows/columns

**Line**:
A run of panels inside a zone, along its direction: a row when horizontal, a
column when vertical.
_Avoid_: Row, column

**Margin**:
The distance between a zone and the edges of the image: a side margin and a
top/bottom margin.
_Avoid_: Padding, offset

### Panels

**Category**:
What a panel describes: resolution, HDR, codec, audio, language, subtitle, video
length, rating or library.
_Avoid_: Panel type, badge type

**Panel**:
The badges of one category on one image type, with their size, style and show
mode. An image type has at most one panel per category.
_Avoid_: Badge group, group

**Show mode**:
Which of a panel's matching badges are drawn: the highest one, all of them, or
(audio only) the one of the default track.

**Highest**:
The show mode that draws only the best badge among every track and version of
the item; for library badges, the first matching library of the library list.

**Badge gap**:
The space between two badges of the same panel.

**Panel gap**:
The space between two panels of a line, and between two lines, of a zone.
_Avoid_: Group gap

### Badges

**Badge**:
One mark drawn on an image: a resolution, an HDR format, a codec, an audio
format, a flag, a rating, a library name…
_Avoid_: Tag, label, badge type

**Badge key**:
The stable name of a badge (`4k`, `atmos`, `h264`), used to attach custom badges
and color overrides to it.
_Avoid_: Badge id, badge type

**Fixed badge**:
A badge whose key is known before any item is read: resolution, HDR, codec,
audio, Dolby Vision profile, rating, video length. Language, subtitle and
library badges are computed per item instead.
_Avoid_: Static badge, built-in badge

**Badge catalogue**:
The single description of every fixed badge on the server: its category, badge
option, rank, default text and image.
_Avoid_: Badge list, badge registry

**Badge option**:
What the user ticks in a panel to show some badges. A badge option covers one
badge key, or several (Channel layout covers 7.1, 5.1 and stereo; Dolby Vision
profile covers one badge key per profile).
_Avoid_: Checkbox, badge type

**Style**:
Whether a panel draws image badges (pictures) or text badges (text on a colored
background).

**Color override**:
Colors of one text badge that replace the colors of its panel.
_Avoid_: Badge type override

**Custom badge**:
An image or a text supplied by the user that replaces a default badge, in every
profile.
_Avoid_: Upload, override, custom text

**Badge pack**:
A set of badge images chosen for the whole server. A custom badge wins over the
pack, and a badge missing from the pack comes from the default pack.
_Avoid_: Theme, preset, skin

**Library badge**:
A badge of the library category, showing the name of a library the item belongs
to. Unrelated to library assignments.
