#!/usr/bin/env bash

# Builds the release packages.
# Usage: ./build.sh [version] [targets...]
# - version: the version of the bot, a leading "v" is ignored. Prompts for it if omitted.
# - targets: any of the architectures below or "cogs". Builds everything if omitted.

# Abort on failure
set -e

# Paths are relative to this script
cd "$(dirname "${BASH_SOURCE[0]}")"

### Functions ###

# Announces something on the terminal
# Usage: announce 'message'
announce()
{
    printf '\n.::%s::.\n' "$*"
}

# Prompts the user to type something
# Usage: get_input 'Input message'
get_input()
{
    read -rp "$*" version
    echo "$version"
}

# Builds the bot
# Usage: build_akko $location $architecture
build_akko()
{
    if [[ ! -d $1 ]]; then
        printf 'Could not find the bot at "%s"\n' "$1" >&2
        exit 3
    fi

    dotnet publish --self-contained --nologo -c Release "$1" -r "$2" -p:PublishSingleFile=true
}

# Builds a cog
# Usage: build_cog $location
build_cog()
{
    if [[ ! -d $1 ]]; then
        printf 'Could not find the cog at "%s"\n' "$1" >&2
        exit 3
    fi

    printf '\n> Building cog "%s"\n' "$(basename "$1")"
    dotnet publish --nologo -c Release "$1"
}

# Cleans up a publish folder
# Usage: cleanup_publish $publish_dir
cleanup_publish()
{
    if [[ ! -d $1 ]]; then
        printf 'Could not find the publish folder at "%s"\n' "$1" >&2
        exit 3
    fi

    # Write the final binary to the publish root folder
    mv -f "$1"/publish/* "$1"

    # Delete all compilation files except the binary we
    # just moved and the Data folder
    find "$1" -mindepth 1 -maxdepth 1 ! -name 'AkkoBot' ! -name 'AkkoBot.exe' ! -name 'Data' -exec rm -rf {} +
}

# Creates the publish zip packs
# Usage: create_pack $bot_version $publish_path $publish_name $pack_tag
# Remarks: $pack_tag is optional
create_pack()
{
    if [[ ! -d "$2/$3" ]]; then
        printf 'Could not find the publish folder at "%s"\n' "$2/$3" >&2
        exit 3
    fi

    # If function has 3 or less parameters or pack_tag is unset/empty
    # set local -r variable to $3, else set to $4
    local -r pack_name=$( (( $# <= 3 )) || [[ -z $4 ]] && echo "$3" || echo "$4" )

    # Create the .zip file
    # We need to juggle with pushd because zip likes to add junk
    # directories to the resulting file
    pushd "$2/$3" > /dev/null # Silence the printing of the directory stack

    if [[ $(command -v zip) ]]; then
        zip -rq9 "../AkkoBot_$1_$pack_name.zip" ./*
    else
        7z a -tzip -mx9 "../AkkoBot_$1_$pack_name.zip" ./* > /dev/null  # Windows runners don't have zip
    fi

    popd > /dev/null
}


### Main ###

# Variables
BOT_VER=${1:-$(get_input 'Type the version of the bot (eg. 0.3.5-beta): ')}
declare -r BOT_VER=${BOT_VER#v}
declare -r AKKO_DIR='./AkkoBot'
declare -r PUBLISH_DIR="${AKKO_DIR}/bin/Release/net11.0"
declare -r COG_DIRS=('./AkkoCog.AntiPhishing' './AkkoCog.DangerousCommands')
declare -r ARCHS=('win-x64' 'linux-x64' 'linux-arm64' 'osx-x64' 'osx-arm64')
TARGETS=("${@:2}")

if [[ -z $BOT_VER ]]; then
    printf 'The version of the bot cannot be empty\n' >&2
    exit 1
fi

# Build everything by default
if (( ${#TARGETS[@]} == 0 )); then
    TARGETS=("${ARCHS[@]}" 'cogs')
fi

for target in "${TARGETS[@]}"; do
    if [[ " ${ARCHS[*]} cogs " != *" $target "* ]]; then
        printf 'Unknown target "%s"\n' "$target" >&2
        exit 1
    fi
done

# Clean up the publish folder
announce 'Cleaning up the publish folder'

if [[ -d $PUBLISH_DIR ]]; then
    if [[ $(command -v tree) ]]; then
        printf 'Removed %s.\n' "$(tree -a "$PUBLISH_DIR" | tail -n 1)"
    fi

    rm -rf "$PUBLISH_DIR"
fi

# Build and package each target
for target in "${TARGETS[@]}"; do
    if [[ $target == 'cogs' ]]; then
        announce 'Building Cogs'

        for cog_dir in "${COG_DIRS[@]}"; do
            build_cog "$cog_dir"
        done

        echo 'To install the cogs, just drop the "Cogs" directory inside the "Data" directory.' > "$PUBLISH_DIR/Data/readme.txt"
        create_pack "$BOT_VER" "$PUBLISH_DIR" 'Data' 'cogs'
    else
        announce "Building Akko for $target"

        build_akko "$AKKO_DIR" "$target"
        cleanup_publish "$PUBLISH_DIR/$target"
        create_pack "$BOT_VER" "$PUBLISH_DIR" "$target"
    fi

    echo "- Packaged $target"
done

# End
printf '\nPackages published successfully at:\n%s\n' "$PUBLISH_DIR"
