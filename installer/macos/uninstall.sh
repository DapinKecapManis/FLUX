#!/bin/sh
set -eu

install_dir="$HOME/Applications/FLUX.app"
if [ -L "$install_dir" ] || [ ! -d "$install_dir" ]; then
    printf '%s\n' "No ordinary Flux app bundle was found at $install_dir."
    exit 1
fi
resolved_parent=$(CDPATH= cd -- "$HOME/Applications" && pwd -P)
resolved_app=$(CDPATH= cd -- "$install_dir" && pwd -P)
if [ "$resolved_app" != "$resolved_parent/FLUX.app" ]; then
    printf '%s\n' 'Refusing to remove an app outside the expected Applications directory.'
    exit 1
fi
bundle_id=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$install_dir/Contents/Info.plist")
if [ "$bundle_id" != 'com.flux.app' ]; then
    printf '%s\n' 'The bundle is not Flux.'
    exit 1
fi
"$install_dir/Contents/MacOS/FLUX" --uninstall-cleanup
if [ -L "$HOME/.local/bin/flux" ] && [ "$(readlink "$HOME/.local/bin/flux")" = "$install_dir/Contents/MacOS/FLUX" ]; then
    rm -- "$HOME/.local/bin/flux"
fi
rm -rf -- "$install_dir"
printf '%s\n' 'Flux was removed. Your settings and conversion results were kept.'
