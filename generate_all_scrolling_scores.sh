#!/bin/zsh

set -e

# each entry is a song followed by any S3mToMidi options for it
songs=(
    'songs/v-blast.s3m'
    'songs/v-bogey.s3m --minimum-volume 32 --exclude-channel 4 --exclude-channel 5'
    'songs/v-drac.s3m'
)

for song in $songs; do
    echo $song
    # (z) splits the entry into words like the shell would
    ./generate_scrolling_score.sh ${(z)song}
done