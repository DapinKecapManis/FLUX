#!/bin/sh
set -eu

data_dir=${XDG_DATA_HOME:-"$HOME/.local/share"}
# A relative XDG_DATA_HOME is invalid (XDG spec); Flux ignores it too (#2125).
case $data_dir in /*) ;; *) data_dir="$HOME/.local/share" ;; esac
install_dir="$data_dir/flux/application"
desktop_file="$data_dir/applications/com.flux.app.desktop"
gnome_extension_id="flux-donut@example.invalid"
gnome_extension_dir="$data_dir/gnome-shell/extensions/$gnome_extension_id"
python3 - "$data_dir" "$install_dir" <<'PY'
import pathlib
import sys

root, target = map(pathlib.Path, sys.argv[1:])
expected = root.resolve() / 'flux' / 'application'
if target.is_symlink() or target.resolve() != expected:
    raise SystemExit('Refusing to remove an installation outside its expected directory.')
if (target / '.flux-package').read_text(encoding='utf-8').strip() != 'com.flux.app':
    raise SystemExit('The directory is not an installation created by Flux.')
PY
"$install_dir/FLUX" --uninstall-cleanup
if [ -f "$gnome_extension_dir/.flux-package" ] && [ "$(cat "$gnome_extension_dir/.flux-package")" = 'com.flux.app' ]; then
    if command -v gnome-extensions >/dev/null 2>&1; then
        gnome-extensions disable "$gnome_extension_id" >/dev/null 2>&1 || true
    fi
    rm -rf -- "$gnome_extension_dir"
fi
if [ -L "$HOME/.local/bin/flux" ] && [ "$(readlink "$HOME/.local/bin/flux")" = "$install_dir/FLUX" ]; then
    rm -- "$HOME/.local/bin/flux"
fi
if [ -f "$desktop_file" ] && grep -q '^X-Flux-Managed=true$' "$desktop_file"; then
    rm -- "$desktop_file"
fi
rm -rf -- "$install_dir"
printf '%s\n' 'Flux was removed. Your settings and conversion results were kept.'
