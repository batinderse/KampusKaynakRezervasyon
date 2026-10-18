#!/usr/bin/env sh
set -eu

script_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
root_dir="$script_dir/../.."

echo "[ZORLU TEST] Test calistiriliyor..."
"$root_dir/calistir.sh" "$script_dir/baslangic.json" "$script_dir/komutlar.jsonl" > "$script_dir/sonuclar_uretilen.jsonl"

if cmp -s "$script_dir/sonuclar_uretilen.jsonl" "$script_dir/sonuclar.jsonl"; then
    echo "[BASARILI] 52 komutun tamami beklenen sonuclarla BIREBIR eslesti!"
    rm -f "$script_dir/sonuclar_uretilen.jsonl"
else
    echo "[HATA] Uretilen sonuclar beklenen sonuclarla eslesmedi!"
    diff -u "$script_dir/sonuclar.jsonl" "$script_dir/sonuclar_uretilen.jsonl" || true
    rm -f "$script_dir/sonuclar_uretilen.jsonl"
    exit 1
fi
