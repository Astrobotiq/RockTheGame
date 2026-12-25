#!/usr/bin/env bash
# Kullanım (repo kökünden): bash tools/oda-kurucu/calistir.sh kur|olc <kimlik> [ustune]   (ustune: var olan yeni prefab'ı yeniden kurar)
# eval_file: govde Windows komut satiri sinirini (32K) asiyor.
set -e
tmp="$(mktemp --suffix=.cs)"; trap 'rm -f "$tmp"' EXIT
sed "s/__NN__/$2/g;s/__ARG__/$3/g" "$(dirname "$0")/$1.cs" > "$tmp"
unity command eval_file --file "$(cygpath -m "$tmp")" | sed 's/{"code".*//;s/\\r\\n/\n/g;s/\\n/\n/g'
