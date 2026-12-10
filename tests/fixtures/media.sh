#!/usr/bin/env bash
# Usage: tests/fixtures/media.sh DIR. Test movies covering resolutions, audio
# layouts and languages, each with a poster.
set -euo pipefail

media=$1/movies

# A global LD_LIBRARY_PATH (alsa-lib from the host profile) breaks the flake ffmpeg.
# A fixture never takes more than a few seconds: a stuck encode fails instead of hanging.
# -nostdin: under timeout ffmpeg runs in a background process group, and reading the
# terminal would stop it (SIGTTIN/SIGTTOU) until the timeout kills it.
ff() { timeout 120 env -u LD_LIBRARY_PATH ffmpeg -nostdin -loglevel error -y "$@"; }

movie() { # $1 title, $2 resolution, $3 audio layout, $4 audio language, [$5 version suffix], [$6 audio title], [$7 seconds]
    local dir="$media/$1 (2024)"
    mkdir -p "$dir"
    [[ -f "$dir/$1 (2024)${5:-}.mkv" ]] || ff \
        -f lavfi -i "testsrc=duration=${7:-2}:size=$2:rate=24" \
        -f lavfi -i "anullsrc=channel_layout=$3:sample_rate=48000" -t "${7:-2}" \
        -c:v libx264 -pix_fmt yuv420p -c:a aac -metadata:s:a:0 "language=$4" -metadata:s:a:0 "title=${6:-}" \
        "$dir/$1 (2024)${5:-}.mkv"
    [[ -f "$dir/poster.jpg" ]] || ff -f lavfi -i "testsrc2=size=1000x1500" -frames:v 1 "$dir/poster.jpg"
    printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>%s</title>\n  <year>2024</year>\n</movie>\n' \
        "$1" >"$dir/$([[ -n ${5:-} ]] && echo movie || echo "$1 (2024)").nfo"
}

movie "JT 4K" 3840x2160 5.1 eng
# Ratings as a metadata provider would store them (#11).
printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>JT 4K</title>\n  <year>2024</year>\n  <rating>7.8</rating>\n  <criticrating>92</criticrating>\n</movie>\n' \
    >"$media/JT 4K (2024)/JT 4K (2024).nfo"
# Backdrop and clear logo (#16). Like a real clear logo, the logo is transparent around its band.
dir="$media/JT 4K (2024)"
[[ -f "$dir/backdrop.jpg" ]] || ff -f lavfi -i "testsrc2=size=1920x1080" -frames:v 1 "$dir/backdrop.jpg"
# geq sets the four channels; drawbox would leave the band transparent. Quoted for the commas.
band="'255*between(X,200,599)*between(Y,100,199)'"
[[ -f "$dir/logo.png" ]] || ff -f lavfi -i "color=c=black:size=800x300" \
    -vf "format=rgba,geq=r=$band:g=0:b=0:a=$band" -frames:v 1 "$dir/logo.png"
movie "JT 1080p" 1920x1080 stereo fra
movie "JT 1080p 4-3" 1440x1080 stereo eng
movie "JT 720p" 1280x720 7.1 deu
movie "JT SD" 720x576 mono jpn
# Two versions of one movie: Jellyfin groups "<folder> - <suffix>" files in the same folder.
movie "JT Multi" 1920x1080 stereo fra " - 1080p"
movie "JT Multi" 3840x2160 5.1 eng " - 4K"
# French variants are told apart by the audio track title, the language is "fre" for both.
movie "JT VFQ" 1920x1080 stereo fre "" VFQ
movie "JT VFF" 1920x1080 stereo fre "" VFF
# Long enough for the video length badge, which skips runtimes under a minute.
movie "JT Long" 320x240 stereo eng "" "" 120
# #10: three audio tracks, the default one is not the first (ffmpeg flags the first by default).
dir="$media/JT Default (2024)"
mkdir -p "$dir"
[[ -f "$dir/JT Default (2024).mkv" ]] || ff -f lavfi -i "testsrc=duration=2:size=1920x1080:rate=24" \
    -f lavfi -i "anullsrc=channel_layout=stereo:sample_rate=48000" -t 2 \
    -map 0:v -map 1:a -map 1:a -map 1:a -c:v libx264 -pix_fmt yuv420p -c:a aac \
    -metadata:s:a:0 language=deu -metadata:s:a:1 language=jpn -metadata:s:a:2 language=eng \
    -disposition:a:0 0 -disposition:a:1 default -disposition:a:2 0 \
    "$dir/JT Default (2024).mkv"
[[ -f "$dir/poster.jpg" ]] || ff -f lavfi -i "testsrc2=size=1000x1500" -frames:v 1 "$dir/poster.jpg"
printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>JT Default</title>\n  <year>2024</year>\n</movie>\n' \
    >"$dir/JT Default (2024).nfo"
# #53: the stereo track is the default on purpose, the file also has a 5.1 track.
dir="$media/JT Best Audio (2024)"
mkdir -p "$dir"
[[ -f "$dir/JT Best Audio (2024).mkv" ]] || ff -f lavfi -i "testsrc=duration=2:size=1920x1080:rate=24" \
    -f lavfi -i "anullsrc=channel_layout=stereo:sample_rate=48000" \
    -f lavfi -i "anullsrc=channel_layout=5.1:sample_rate=48000" -t 2 \
    -map 0:v -map 1:a -map 2:a -c:v libx264 -pix_fmt yuv420p -c:a aac \
    -metadata:s:a:0 language=eng -metadata:s:a:1 language=eng \
    -disposition:a:0 default -disposition:a:1 0 \
    "$dir/JT Best Audio (2024).mkv"
[[ -f "$dir/poster.jpg" ]] || ff -f lavfi -i "testsrc2=size=1000x1500" -frames:v 1 "$dir/poster.jpg"
printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>JT Best Audio</title>\n  <year>2024</year>\n</movie>\n' \
    >"$dir/JT Best Audio (2024).nfo"
# Two badges in the HDR panel: HDR10 from the HEVC color metadata, 3D from the file name.
dir="$media/JT HDR 3D (2024)"
mkdir -p "$dir"
[[ -f "$dir/JT HDR 3D (2024).3D.HSBS.mkv" ]] || ff -f lavfi -i "testsrc=duration=2:size=1920x1080:rate=24" \
    -f lavfi -i "anullsrc=channel_layout=stereo:sample_rate=48000" -t 2 \
    -c:v libx265 -pix_fmt yuv420p10le -x265-params log-level=error:colorprim=bt2020:transfer=smpte2084:colormatrix=bt2020nc \
    -c:a aac -metadata:s:a:0 language=eng "$dir/JT HDR 3D (2024).3D.HSBS.mkv"
[[ -f "$dir/poster.jpg" ]] || ff -f lavfi -i "testsrc2=size=1000x1500" -frames:v 1 "$dir/poster.jpg"
printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>JT HDR 3D</title>\n  <year>2024</year>\n</movie>\n' \
    >"$dir/movie.nfo"
# #6/#7: English audio, English and French subtitles.
dir="$media/JT Subs (2024)"
mkdir -p "$dir"
if [[ ! -f "$dir/JT Subs (2024).mkv" ]]; then
    srt=$(mktemp)
    printf '1\n00:00:00,000 --> 00:00:01,000\nHello\n' >"$srt"
    ff -f lavfi -i "testsrc=duration=2:size=1920x1080:rate=24" \
        -f lavfi -i "anullsrc=channel_layout=stereo:sample_rate=48000" -f srt -i "$srt" \
        -map 0:v -map 1:a -map 2 -map 2 -t 2 -c:v libx264 -pix_fmt yuv420p -c:a aac -c:s srt \
        -metadata:s:a:0 language=eng \
        -metadata:s:s:0 language=eng -metadata:s:s:1 language=fra \
        "$dir/JT Subs (2024).mkv"
    rm -f "$srt"
fi
[[ -f "$dir/poster.jpg" ]] || ff -f lavfi -i "testsrc2=size=1000x1500" -frames:v 1 "$dir/poster.jpg"
printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>JT Subs</title>\n  <year>2024</year>\n</movie>\n' \
    >"$dir/JT Subs (2024).nfo"
# Dolby Vision profile 8.1: dovi_tool generates the metadata (RPU) and interleaves it
# into an HDR10 HEVC stream, mkvmerge muxes it with the audio.
dir="$media/JT DV (2024)"
mkdir -p "$dir"
if [[ ! -f "$dir/JT DV (2024).mkv" ]]; then
    tmp=$(mktemp -d)
    printf '{"cm_version": "V40", "profile": "8.1", "length": 48, "level6": {"max_display_mastering_luminance": 1000, "min_display_mastering_luminance": 1, "max_content_light_level": 1000, "max_frame_average_light_level": 400}}\n' >"$tmp/rpu.json"
    dovi_tool generate -j "$tmp/rpu.json" -o "$tmp/rpu.bin" >/dev/null
    # repeat-headers: dovi_tool needs the parameter sets before every frame.
    ff -f lavfi -i "testsrc=duration=2:size=1920x1080:rate=24" -c:v libx265 -pix_fmt yuv420p10le \
        -x265-params log-level=error:colorprim=bt2020:transfer=smpte2084:colormatrix=bt2020nc:repeat-headers=1 \
        -f hevc "$tmp/base.hevc"
    dovi_tool inject-rpu -i "$tmp/base.hevc" --rpu-in "$tmp/rpu.bin" -o "$tmp/dv.hevc" >/dev/null
    ff -f lavfi -i "anullsrc=channel_layout=stereo:sample_rate=48000" -t 2 -c:a aac "$tmp/audio.mka"
    mkvmerge -q -o "$dir/JT DV (2024).mkv" "$tmp/dv.hevc" --language 0:eng "$tmp/audio.mka"
    rm -rf "$tmp"
fi
[[ -f "$dir/poster.jpg" ]] || ff -f lavfi -i "testsrc2=size=1000x1500" -frames:v 1 "$dir/poster.jpg"
printf '<?xml version="1.0" encoding="utf-8" standalone="yes"?>\n<movie>\n  <title>JT DV</title>\n  <year>2024</year>\n</movie>\n' \
    >"$dir/JT DV (2024).nfo"
# Episodes take the thumbnail settings; the local "<file>-thumb.jpg" is their primary image.
dir="$1/shows/JT Show/Season 01"
mkdir -p "$dir"
[[ -f "$dir/JT Show S01E01.mkv" ]] || ff -f lavfi -i "testsrc=duration=2:size=1920x1080:rate=24" \
    -f lavfi -i "anullsrc=channel_layout=stereo:sample_rate=48000" -t 2 \
    -c:v libx264 -pix_fmt yuv420p -c:a aac -metadata:s:a:0 language=eng "$dir/JT Show S01E01.mkv"
[[ -f "$dir/JT Show S01E01-thumb.jpg" ]] || ff -f lavfi -i "testsrc2=size=1920x1080" -frames:v 1 "$dir/JT Show S01E01-thumb.jpg"
